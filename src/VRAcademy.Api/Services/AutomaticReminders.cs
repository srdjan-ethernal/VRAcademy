using Microsoft.EntityFrameworkCore;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Persistence;
using VRAcademy.Api.Persistence.Entities;

namespace VRAcademy.Api.Services;

public sealed class AutomaticReminders(TrainingDbContext db, IEmailNotificationService email,
    IConfiguration config, ILogger<AutomaticReminders> logger)
{
    public async Task RunAsync(DateTimeOffset now, CancellationToken token)
    {
        if (!SmtpEmailNotificationService.IsConfigured(config)) return;
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var companies = await db.Companies.AsNoTracking()
            .Where(c => c.TrainingRemindersEnabled || c.CertificateRemindersEnabled ||
                db.TrainingCampaigns.Any(t => t.CompanyId == c.Id && t.Notify && t.DueAt >= now)).ToListAsync(token);
        foreach (var company in companies)
        {
            await SendCompanyAsync(company, today, token);
        }
        var cutoff = today.AddDays(-90);
        await db.ReminderDeliveries.Where(d => d.SendDate < cutoff).ExecuteDeleteAsync(token);
    }

    private async Task SendCompanyAsync(CompanyEntity company, DateOnly today, CancellationToken token)
    {
        var copy = ReminderText.Languages.GetValueOrDefault(company.ReminderLanguage, ReminderText.Languages["en"]);
        var lines = new Dictionary<Guid, List<string>>();
        void Add(Guid worker, string line)
        {
            if (!lines.TryGetValue(worker, out var items)) lines.Add(worker, items = []);
            items.Add(line);
        }

        var start = new DateTimeOffset(today.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc));
        // Include campaign invitations at the next daily dispatch. Consolidate later
        // notices with normal reminders so each worker receives at most one email per day.
        var dispatch = start.AddHours(8);
        var previous = dispatch.AddDays(-1);
        var campaignRows = await (from entry in db.CampaignEnrollments.AsNoTracking()
            join campaign in db.TrainingCampaigns on entry.CampaignId equals campaign.Id
            join enrollment in db.Enrollments on entry.EnrollmentId equals enrollment.Id
            where campaign.CompanyId == company.Id && campaign.Notify && campaign.DueAt >= dispatch &&
                campaign.CreatedAt <= dispatch && enrollment.Worker!.CompanyId == company.Id &&
                enrollment.Status != EnrollmentStatus.Passed
            select new { campaign.Name, campaign.CreatedAt, campaign.DueAt, enrollment.WorkerId,
                enrollment.Id, enrollment.Course!.Code, enrollment.Course.NameSr, enrollment.Course.NameEn }).ToListAsync(token);
        var notified = new HashSet<Guid>();
        foreach (var row in campaignRows)
        {
            if (row.CreatedAt <= previous && (row.DueAt.UtcDateTime.Date - start.UtcDateTime).Days is not (0 or 1 or 7))
                continue;
            var title = ReminderText.CourseTitle(company.ReminderLanguage, row.Code, row.NameSr, row.NameEn);
            Add(row.WorkerId, $"{row.Name} | {copy.Due} {row.DueAt.UtcDateTime:yyyy-MM-dd}: {title}");
            notified.Add(row.Id);
        }
        if (company.TrainingRemindersEnabled)
        {
            var dueEnd = start.AddDays(8);
            var weekAgo = start.AddDays(-7);
            var nextDay = weekAgo.AddDays(1);
            var open = await db.Enrollments.AsNoTracking()
                .Where(e => e.Worker!.CompanyId == company.Id && e.Status != EnrollmentStatus.Passed &&
                    ((e.DueAt >= start && e.DueAt < dueEnd) ||
                     (e.DueAt == null && e.EnrolledAt >= weekAgo && e.EnrolledAt < nextDay)) &&
                    !db.Enrollments.Any(newer => newer.WorkerId == e.WorkerId && newer.CourseId == e.CourseId &&
                        newer.EnrolledAt > e.EnrolledAt))
                .Select(e => new { e.Id, e.WorkerId, e.DueAt, e.Course!.Code, e.Course.NameSr, e.Course.NameEn })
                .ToListAsync(token);
            foreach (var item in open)
            {
                if (notified.Contains(item.Id) || !UnityCourses.IsReleased(item.Code)) continue;
                var title = ReminderText.CourseTitle(company.ReminderLanguage, item.Code, item.NameSr, item.NameEn);
                if (item.DueAt is not { } due) Add(item.WorkerId, $"{copy.Open}: {title}");
                else if ((due.UtcDateTime.Date - start.UtcDateTime).Days is 0 or 1 or 7)
                    Add(item.WorkerId, $"{copy.Due} {due.UtcDateTime:yyyy-MM-dd}: {title}");
            }
        }
        if (company.CertificateRemindersEnabled)
        {
            var end = start.AddDays(31);
            var expiring = await db.Certificates.AsNoTracking()
                .Where(c => c.Worker!.CompanyId == company.Id && c.Status == CertificateStatus.Active &&
                    c.ValidUntil >= start && c.ValidUntil < end &&
                    !db.Certificates.Any(newer => newer.WorkerId == c.WorkerId && newer.CourseId == c.CourseId &&
                        newer.Status == CertificateStatus.Active && newer.ValidUntil > c.ValidUntil))
                .Select(c => new { c.WorkerId, c.ValidUntil, c.Course!.Code, c.Course.NameSr, c.Course.NameEn })
                .ToListAsync(token);
            foreach (var item in expiring)
            {
                var expiry = item.ValidUntil.UtcDateTime;
                if ((expiry.Date - start.UtcDateTime).Days is 1 or 7 or 30)
                    Add(item.WorkerId, $"{copy.Expiry} {expiry:yyyy-MM-dd}: {ReminderText.CourseTitle(company.ReminderLanguage, item.Code, item.NameSr, item.NameEn)}");
            }
        }
        if (lines.Count == 0) return;

        var ids = lines.Keys.ToArray();
        var workers = await db.Workers.AsNoTracking().Where(w => w.CompanyId == company.Id && ids.Contains(w.Id) &&
            db.Users.Any(u => u.CompanyId == w.CompanyId && u.Email == w.Email.Trim().ToLower() &&
                u.Role == UserRole.User && u.InvitationExpiresAt == null) &&
            !db.Workers.Any(other => other.CompanyId == w.CompanyId && other.Id != w.Id &&
                other.Email.Trim().ToLower() == w.Email.Trim().ToLower()) &&
            !db.ReminderDeliveries.Any(d => d.WorkerId == w.Id && d.SendDate == today))
            .ToListAsync(token);
        var link = config["Reminders:PortalUrl"] ?? "https://vracademy.io/worker.html";
        foreach (var worker in workers)
        {
            token.ThrowIfCancellationRequested();
            if (!SmtpEmailNotificationService.IsSingleAddress(worker.Email)) continue;
            var body = $"{company.Name}\n\n{string.Join("\n", lines[worker.Id])}\n\n{copy.Portal}: {link}";
            await SendOnceAsync(worker, today, $"VR Academy | {copy.Subject}", body, token);
        }
    }

    private async Task SendOnceAsync(WorkerEntity worker, DateOnly today, string subject, string message, CancellationToken token)
    {
        // Claim before SMTP. A restart or lost SMTP acknowledgement must not send a second copy.
        var delivery = new ReminderDeliveryEntity { WorkerId = worker.Id, SendDate = today };
        db.ReminderDeliveries.Add(delivery);
        try { await db.SaveChangesAsync(token); }
        catch (DbUpdateException)
        {
            db.Entry(delivery).State = EntityState.Detached;
            if (await db.ReminderDeliveries.AnyAsync(d => d.WorkerId == worker.Id && d.SendDate == today, token)) return;
            throw;
        }
        try
        {
            var result = email.SendReminder(EfTrainingRepository.ToDomain(worker), subject, message);
            delivery.SentAt = result.Value?.SentAt;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning("Reminder email failed for worker {WorkerId}: {Reason}", worker.Id, ex.GetType().Name);
        }
        delivery.Status = delivery.SentAt.HasValue ? "Sent" : "Failed";
        await db.SaveChangesAsync(token);
        db.Entry(delivery).State = EntityState.Detached;
    }
}
