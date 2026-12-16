using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Models;
using VRAcademy.Api.Persistence;
using VRAcademy.Api.Persistence.Entities;
using VRAcademy.Api.Services;

static class AutomaticReminderChecks
{
    private static void Check(bool condition, string detail)
    {
        if (!condition) throw new InvalidOperationException(detail);
    }

    public static async Task Run(HttpClient client, IServiceProvider services, IConfiguration settings)
    {
        const string url = "/api/notifications/settings";
        var both = new ReminderSettingsRequest(true, true, "sr");
        client.DefaultRequestHeaders.Authorization = new("Bearer", "User");
        Check((await client.GetAsync(url)).StatusCode == HttpStatusCode.Forbidden, "worker read denied");
        Check((await client.PutAsJsonAsync(url, both)).StatusCode == HttpStatusCode.Forbidden, "worker update denied");
        client.DefaultRequestHeaders.Authorization = new("Bearer", "CompanyAdministrator");
        settings["Email:Enabled"] = "false";
        Check((await client.PutAsJsonAsync(url, both)).StatusCode == HttpStatusCode.ServiceUnavailable, "disabled SMTP blocks activation");
        settings["Email:Enabled"] = "true";
        settings["Email:Host"] = "smtp.example.invalid";
        settings["Email:FromAddress"] = "office@example.invalid";
        settings["Reminders:PortalUrl"] = "https://preview.example/worker.html";
        var initial = await client.GetFromJsonAsync<ReminderSettingsRequest>(url);
        Check(initial is { Training:false, Certificates:false }, "opt-in required");
        Check((await client.PutAsJsonAsync(url, both with { Language = "xx" })).StatusCode == HttpStatusCode.BadRequest, "language validation");
        (await client.PutAsJsonAsync(url, both)).EnsureSuccessStatusCode();
        Check(await client.GetFromJsonAsync<ReminderSettingsRequest>(url) == both, "settings persist");

        var clock = new DateTimeOffset(DateTime.UtcNow.Date.AddHours(8));
        var fake = new Mailbox();
        async Task Dispatch(DateTimeOffset at)
        {
            using var run = services.CreateScope();
            var job = new AutomaticReminders(run.ServiceProvider.GetRequiredService<TrainingDbContext>(),
                fake, settings, NullLogger<AutomaticReminders>.Instance);
            await job.RunAsync(at, CancellationToken.None);
        }
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrainingDbContext>();
        var company = await db.Companies.SingleAsync(c => c.Name == "Ethernal");
        Check(!db.Companies.Any(c => c.Id != company.Id && (c.TrainingRemindersEnabled || c.CertificateRemindersEnabled)),
            "settings scoped to current tenant");
        var worker = new WorkerEntity { Id = Guid.NewGuid(), CompanyId = company.Id, EmployeeNumber = "R1", Email = "user@example.invalid" };
        db.Workers.Add(worker);
        var courses = await db.Courses.ToDictionaryAsync(c => c.Code);
        void Assign(string code, EnrollmentStatus status, int? deadline, int age = 7, Guid? workerId = null)
        {
            db.Enrollments.Add(new EnrollmentEntity {
                Id = Guid.NewGuid(), ExamId = Guid.NewGuid().ToString("N"), WorkerId = workerId ?? worker.Id,
                CourseId = courses[code].Id, Status = status, EnrolledAt = clock.AddDays(-age),
                DueAt = deadline.HasValue ? clock.AddDays(deadline.Value).AddHours(10) : null
            });
        }
        void Certificate(string code, int days, CertificateStatus status = CertificateStatus.Active)
        {
            db.Certificates.Add(new CertificateEntity { Id = Guid.NewGuid(), CertificateNumber = Guid.NewGuid().ToString("N"),
                CourseId = courses[code].Id, WorkerId = worker.Id, Status = status, IssuedAt = clock.AddDays(-300), ValidUntil = clock.AddDays(days) });
        }
        Assign("first-aid", EnrollmentStatus.Enrolled, 7);
        Assign("fire-protection", EnrollmentStatus.InProgress, null);
        Assign("working-at-heights", EnrollmentStatus.Failed, 0);
        Assign("chemical-waste", EnrollmentStatus.Enrolled, 1);
        Assign("forklift-safety", EnrollmentStatus.Failed, 1, 14);
        Assign("forklift-safety", EnrollmentStatus.Passed, 1);
        Assign("gas-leak-response", EnrollmentStatus.Enrolled, 4);
        Certificate("working-at-heights", 30);
        Certificate("first-aid", 7, CertificateStatus.Revoked);
        Certificate("fire-protection", 1);
        Certificate("fire-protection", 300);
        var inactive = await db.Workers.SingleAsync(w => w.Email == "another@example.invalid");
        Assign("first-aid", EnrollmentStatus.Enrolled, 1, workerId: inactive.Id);
        var other = await db.Workers.SingleAsync(w => w.Email == "signup@example.invalid");
        Assign("first-aid", EnrollmentStatus.Enrolled, 1, workerId: other.Id);
        var duplicate = new WorkerEntity { Id = Guid.NewGuid(), CompanyId = company.Id, EmployeeNumber = "R2", Email = "USER@example.invalid" };
        db.Workers.Add(duplicate);
        await db.SaveChangesAsync();
        await Dispatch(clock);
        Check(fake.Items.Count == 0, "skip ambiguous worker addresses");
        db.Workers.Remove(duplicate);
        await db.SaveChangesAsync();
        await Dispatch(clock);
        await Dispatch(clock);
        Check(fake.Items.Count == 1 && fake.Items[0].Email == worker.Email, "one digest after restart, correct tenant and active user");
        var message = fake.Items[0].Body;
        Check(message.Contains("Nezavršena obuka") && message.Contains("Sertifikat ističe") && message.Contains("https://preview.example/worker.html")
            && message.Split("Rok za polaganje").Length == 3 && message.Split("Sertifikat ističe").Length == 2,
            "dates, renewal, passed, revoked and unreleased exclusions");
        var report = await client.GetFromJsonAsync<JsonElement>(url);
        Check(report.GetProperty("sent").GetInt32() == 1, "today report");
        (await client.PutAsJsonAsync(url, both with { Training = false })).EnsureSuccessStatusCode();
        await Dispatch(clock.AddDays(6));
        Check(fake.Items.Count == 1, "training toggle off");
        (await client.PutAsJsonAsync(url, both with { Certificates = false })).EnsureSuccessStatusCode();
        fake.Fail = true;
        await Dispatch(clock.AddDays(7));
        await Dispatch(clock.AddDays(7));
        Check(fake.Items.Count == 2 && db.ReminderDeliveries.Count(r => r.Status == "Failed") == 1, "no duplicate on SMTP failure");
        var campaign = new TrainingCampaign(Guid.NewGuid(), company.Id, Guid.NewGuid(), "Shift A",
            clock.AddDays(8).AddMinutes(-30), clock.AddDays(18), true, "EUR", 0);
        db.TrainingCampaigns.Add(campaign);
        var course = courses["first-aid"].Id;
        var training = db.Enrollments.Single(e => e.WorkerId == worker.Id && e.CourseId == course);
        db.CampaignEnrollments.Add(new CampaignEnrollment(campaign.Id, training.Id, false));
        await db.SaveChangesAsync();
        fake.Fail = false;
        await Dispatch(clock.AddDays(8));
        await Dispatch(clock.AddDays(8));
        await Dispatch(clock.AddDays(9));
        await Dispatch(clock.AddDays(11));
        Check(fake.Items.Count == 4 && fake.Items[2].Body.Contains("Shift A") && fake.Items[3].Body.Contains("Shift A"),
            "one invitation at next dispatch and seven-day reminder");
        training.Status = EnrollmentStatus.Passed;
        await db.SaveChangesAsync();
        await Dispatch(clock.AddDays(17));
        Check(fake.Items.Count == 4, "completed campaign training gets no reminders");
        Console.WriteLine("PASS: automatic reminders, tenant roles, grouping, schedule, restart, disabled settings and SMTP failure.");
    }

    private sealed class Mailbox : IEmailNotificationService
    {
        public bool Fail { get; set; }
        public List<(string Email, string Body)> Items { get; } = [];
        public Result<ReminderResponse> SendReminder(Worker worker, string subject, string message)
        {
            Items.Add((worker.Email, message));
            if (Fail) throw new System.Net.Mail.SmtpException();
            return Result<ReminderResponse>.Success(new(worker.Id, worker.Email, DateTimeOffset.UtcNow));
        }
    }
}
