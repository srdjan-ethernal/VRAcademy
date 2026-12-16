using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Models;
using VRAcademy.Api.Persistence;

namespace VRAcademy.Api.Services;

public sealed record CampaignRequest(string? Name, DateTimeOffset DueAt, Guid[]? WorkerIds,
    Guid[]? CourseIds, bool Notify, Guid? Id = null, string? Preview = null);
public sealed record CampaignCreated(Guid Id);
public sealed record CampaignItem(Guid WorkerId, Guid CourseId, string Kind, Guid? EnrollmentId, DateTimeOffset? ExistingDueAt);

public sealed class TrainingCampaigns(ITrainingRepository repository, IOptions<BillingOptions> billing,
    IConfiguration config, TrainingDbContext? db = null)
{
    private readonly List<TrainingCampaign> _campaigns = [];
    private readonly List<CampaignEnrollment> _links = [];
    private bool MailEnabled => db != null && SmtpEmailNotificationService.IsConfigured(config);

    public IResult List(Guid company, JobRoles jobs, IAuthService auth)
    {
        var roles = jobs.Roles(company).ToDictionary(r => r.Id,r => r.Name);
        var positions = jobs.Positions(company);
        var active = auth.ActiveWorkerEmails(company);
        var workers = repository.GetWorkers(company).Select(w =>
        {
            var position = positions.GetValueOrDefault(w.Id);
            return new { w.Id, w.FirstName, w.LastName, w.Department, w.EmployeeNumber,
                Location = position?.Location ?? "", JobRole = roles.GetValueOrDefault(position?.JobRoleId ?? Guid.Empty, ""),
                HasAccount = active.Contains(w.Email.Trim()) };
        }).ToArray();
        lock (_campaigns)
        {
            var campaigns = db == null ? _campaigns.Where(c => c.CompanyId == company).ToList() :
                db.TrainingCampaigns.AsNoTracking().Where(c => c.CompanyId == company).ToList();
            var links = db == null ? _links.ToLookup(l => l.CampaignId) :
                (from link in db.CampaignEnrollments.AsNoTracking()
                 join campaign in db.TrainingCampaigns on link.CampaignId equals campaign.Id
                 where campaign.CompanyId == company select link).ToLookup(l => l.CampaignId);
            var enrollments = repository.GetEnrollments(company).ToDictionary(e => e.Id);
            var items = campaigns.OrderByDescending(c => c.CreatedAt).Select(c => new
            {
                c.Id, c.Name, c.DueAt, c.CreatedAt, c.Notify, c.Currency, c.CostCents,
                Entries = links[c.Id].Where(l => enrollments.ContainsKey(l.EnrollmentId)).Select(l =>
                {
                    var e = enrollments[l.EnrollmentId];
                    return new { e.WorkerId, e.CourseId, e.Status, e.CompletedAt, l.NewAssignment };
                }).ToArray()
            }).ToArray();
            return Results.Ok(new { Items = items, Workers = workers, MailEnabled, CheckedAt = DateTimeOffset.UtcNow });
        }
    }

    public IResult Preview(UserProfileResponse actor, CampaignRequest input) => Plan(actor, input, false);

    public IResult Launch(UserProfileResponse actor, CampaignRequest input) =>
        AdminBatch.Write(db, repository, () => Plan(actor, input, true));

    private IResult Plan(UserProfileResponse actor, CampaignRequest input, bool launch)
    {
        var company = actor.CompanyId;
        var now = DateTimeOffset.UtcNow;
        if (string.IsNullOrWhiteSpace(input.Name) || input.Name.Length > 120 || input.Name.Any(char.IsControl) ||
            input.WorkerIds is not { Length: > 0 and <= 1000 } || input.CourseIds is not { Length: > 0 and <= 50 } ||
            input.WorkerIds.Length * input.CourseIds.Length > 5000 || input.DueAt <= now ||
            input.DueAt > now.AddDays(367) || (input.Notify && !MailEnabled)) return Results.BadRequest();

        var workers = repository.GetWorkers(company).Select(w => w.Id).ToHashSet();
        var courses = repository.GetCourses().Where(c => c.IsAvailable).Select(c => c.Id).ToHashSet();
        if (input.WorkerIds.Any(id => !workers.Remove(id)) || input.CourseIds.Any(id => !courses.Remove(id)))
            return Results.BadRequest();

        var history = repository.GetEnrollments(company).ToLookup(e => (e.WorkerId, e.CourseId));
        var covered = repository.GetCertificates(company)
            .Where(c => c.Status == CertificateStatus.Active && c.ValidUntil >= input.DueAt)
            .Select(c => (c.WorkerId, c.CourseId)).ToHashSet();
        var items = new List<CampaignItem>();
        foreach (var workerId in input.WorkerIds.Order())
        foreach (var courseId in input.CourseIds.Order())
        {
            var pair = (workerId, courseId);
            var latest = history[pair].OrderByDescending(e => e.EnrolledAt).ThenBy(e => e.Id).FirstOrDefault();
            var existing = history[pair].FirstOrDefault(e => e.Status is EnrollmentStatus.Enrolled or EnrollmentStatus.InProgress)
                ?? (latest?.Status == EnrollmentStatus.Failed ? latest : null);
            var kind = covered.Contains(pair) ? "Covered" : existing == null ? "New" : "Existing";
            items.Add(new(workerId, courseId, kind, existing?.Id, existing?.DueAt));
        }

        var costCents = items.Count(i => i.Kind == "New") * Enrollment.StandardPriceCents;
        var currency = string.IsNullOrWhiteSpace(billing.Value.Currency) ? "EUR" : billing.Value.Currency.Trim().ToUpperInvariant();
        var id = launch ? input.Id.GetValueOrDefault() : Guid.NewGuid();
        var name = input.Name.Trim();
        var preview = AdminBatch.Fingerprint(new { company, actor.Id, Campaign = id, name, input.DueAt,
            input.Notify, costCents, currency, items });
        if (!launch) return Results.Ok(new { id, preview, costCents, currency, items });
        if (id == Guid.Empty || input.Preview != preview || items.All(i => i.Kind == "Covered")) return Results.Conflict();
        if (db != null ? db.TrainingCampaigns.Any(c => c.Id == id) : _campaigns.Any(c => c.Id == id))
            return Results.Conflict();

        var campaign = new TrainingCampaign(id, company, actor.Id, name, now, input.DueAt, input.Notify, currency, costCents);
        var links = new List<CampaignEnrollment>();
        foreach (var item in items.Where(i => i.Kind != "Covered"))
        {
            var enrollmentId = item.EnrollmentId;
            if (!enrollmentId.HasValue)
            {
                var request = new CreateEnrollmentRequest(item.WorkerId, item.CourseId, input.DueAt);
                if (db == null)
                {
                    var created = repository.CreateEnrollment(company, request);
                    if (!created.IsSuccess) return Results.Conflict();
                    enrollmentId = created.Value!.Id;
                }
                else
                {
                    var entity = EfTrainingRepository.NewEnrollment(request);
                    db.Enrollments.Add(entity);
                    enrollmentId = entity.Id;
                }
            }
            links.Add(new(id, enrollmentId.Value, item.Kind == "New"));
        }
        if (db == null)
        {
            lock (_campaigns)
            {
                _campaigns.Add(campaign);
                _links.AddRange(links);
            }
        }
        else
        {
            db.TrainingCampaigns.Add(campaign);
            db.CampaignEnrollments.AddRange(links);
        }
        return Results.Ok(new CampaignCreated(id));
    }
}
