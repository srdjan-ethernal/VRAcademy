using System.Data;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Persistence;

namespace VRAcademy.Api.Services;

public sealed record CourseRule(Guid CourseId, int Days, bool Practical);
public sealed record SaveJobRole(Guid? Id, Guid? Revision, string? Name, CourseRule?[]? Requirements);
public sealed record PositionChange(Guid WorkerId, Guid? Revision);
public sealed record SetPositions(Guid? RoleId, string? Location, PositionChange?[]? Workers);
public sealed record TrainingChoice(Guid WorkerId, Guid CourseId, DateTimeOffset DueAt);
public sealed record AssignMissing(TrainingChoice?[]? Items, int TotalCents, string Currency);

public sealed class JobRoles(ITrainingRepository repository, PracticalAssessments practical,
    IOptions<BillingOptions> billing, TrainingDbContext? db = null)
{
    private readonly Dictionary<Guid, JobRole> _roles = [];
    private readonly Dictionary<Guid, WorkerPosition> _positions = [];

    internal JobRole[] Roles(Guid company)
    {
        if (db != null) return db.JobRoles.AsNoTracking().Where(x => x.CompanyId == company).ToArray();
        lock (_roles) return _roles.Values.Where(x => x.CompanyId == company).ToArray();
    }

    internal Dictionary<Guid, WorkerPosition> Positions(Guid company)
    {
        if (db != null) return db.WorkerPositions.AsNoTracking().Where(x => x.CompanyId == company).ToDictionary(x => x.WorkerId);
        lock (_roles) return _positions.Values.Where(x => x.CompanyId == company).ToDictionary(x => x.WorkerId);
    }

    private static TrainingRequirement[] Rules(JobRole role) =>
        JsonSerializer.Deserialize<TrainingRequirement[]>(role.RequirementsJson)!;

    public CompetencyReport Report(Guid company)
    {
        lock (_roles)
        {
            var roles = Roles(company).OrderBy(r => r.Name)
                .Select(r => new RolePolicy(r.Id, r.Name, r.Revision, Rules(r))).ToDictionary(r => r.Id);
            var positions = Positions(company);
            var workers = repository.GetWorkers(company);
            var enrollments = repository.GetEnrollments(company).ToLookup(e => (e.WorkerId, e.CourseId));
            var certificates = repository.GetCertificates(company).ToLookup(c => (c.WorkerId, c.CourseId));
            var checks = practical.ForCompany(company).ToLookup(a => a.EnrollmentId);
            var now = DateTimeOffset.UtcNow;
            var rows = workers.OrderBy(w => w.LastName).ThenBy(w => w.FirstName).Select(w =>
            {
                var position = positions.GetValueOrDefault(w.Id);
                var role = roles.GetValueOrDefault(position?.JobRoleId ?? Guid.Empty);
                var cells = role?.Requirements.Select(rule => CompetencyReport.Evaluate(rule, position!.AssignedAt,
                    enrollments[(w.Id, rule.CourseId)], certificates[(w.Id, rule.CourseId)], checks, now)).ToArray();
                var passes = role?.Requirements.SelectMany(rule => enrollments[(w.Id, rule.CourseId)])
                    .Where(e => e.Status == EnrollmentStatus.Passed && e.CompletedAt >= now.AddMonths(-6))
                    .Select(e => e.CompletedAt!.Value.ToUniversalTime()).ToArray();
                return new WorkerCompetencies(w.Id, w.FirstName, w.LastName, w.Department, role?.Id,
                    position?.Location ?? "", position?.Revision, cells ?? [], passes ?? []);
            }).ToArray();
            var currency = billing.Value.Currency?.Trim().ToUpperInvariant();
            return new(roles.Values.ToArray(), rows, now, Enrollment.StandardPriceCents,
                string.IsNullOrEmpty(currency) ? "EUR" : currency);
        }
    }

    public IResult Save(Guid company, SaveJobRole request)
    {
        lock (_roles)
        {
            var roles = Roles(company);
            var old = roles.SingleOrDefault(r => r.Id == request.Id);
            if (request.Id != null && old == null) return Results.NotFound();
            if (old?.Revision != request.Revision) return Results.Conflict();
            var name = request.Name?.Trim();
            var courses = repository.GetCourses().Where(c => c.IsAvailable).Select(c => c.Id).ToHashSet();
            if (string.IsNullOrEmpty(name) || name.Length > 100 || request.Requirements is not { Length: > 0 } ||
                request.Requirements.Any(r => r == null || r.Days is < 1 or > 365 || !courses.Remove(r.CourseId)))
                return Results.BadRequest();
            var key = name.ToUpperInvariant();
            if (roles.Any(r => r.Id != request.Id && r.NormalizedName == key))
                return Results.Conflict(new { code = "duplicate" });
            var prior = old == null ? [] : Rules(old);
            var now = DateTimeOffset.UtcNow;
            var rules = request.Requirements.OfType<CourseRule>().Select(r => new TrainingRequirement(
                r.CourseId, r.Days, r.Practical, prior.FirstOrDefault(x => x.CourseId == r.CourseId &&
                    (!r.Practical || x.Practical))?.AddedAt ?? now));
            var role = new JobRole(old?.Id ?? Guid.NewGuid(), company, name, key, JsonSerializer.Serialize(rules), Guid.NewGuid());
            if (db == null) _roles[role.Id] = role;
            else if (old == null) db.JobRoles.Add(role);
            else db.Attach(old).CurrentValues.SetValues(role);
            return Persist(role.Id);
        }
    }

    public IResult Remove(Guid company, Guid id, Guid revision)
    {
        lock (_roles)
        {
            var role = Roles(company).SingleOrDefault(r => r.Id == id);
            if (role == null) return Results.NotFound();
            if (role.Revision != revision || Positions(company).Values.Any(p => p.JobRoleId == id))
                return Results.Conflict();
            if (db == null) _roles.Remove(id);
            else db.JobRoles.Remove(role);
            return Persist(id);
        }
    }

    public IResult Place(Guid company, SetPositions request)
    {
        lock (_roles)
        {
            if (request.Workers is not { Length: > 0 } || request.Location?.Length > 100) return Results.BadRequest();
            if (request.RoleId != null && !Roles(company).Any(r => r.Id == request.RoleId)) return Results.NotFound();
            var existing = Positions(company);
            var ids = repository.GetWorkers(company).Select(w => w.Id).ToHashSet();
            var changes = new List<WorkerPosition>();
            var now = DateTimeOffset.UtcNow;
            foreach (var change in request.Workers)
            {
                if (change == null || !ids.Remove(change.WorkerId)) return Results.NotFound();
                var old = existing.GetValueOrDefault(change.WorkerId);
                if (old?.Revision != change.Revision) return Results.Conflict();
                changes.Add(new(change.WorkerId, company, request.RoleId,
                    request.Location?.Trim() ?? old?.Location ?? "",
                    old != null && old.JobRoleId == request.RoleId ? old.AssignedAt : now, Guid.NewGuid()));
            }
            foreach (var position in changes)
            {
                if (db == null) _positions[position.WorkerId] = position;
                else if (existing.TryGetValue(position.WorkerId, out var old)) db.Attach(old).CurrentValues.SetValues(position);
                else db.WorkerPositions.Add(position);
            }
            return Persist(request.RoleId);
        }
    }

    private IResult Persist(Guid? roleId)
    {
        try { db?.SaveChanges(); }
        catch (DbUpdateConcurrencyException) { return Results.Conflict(); }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 or 547 })
        { return Results.Conflict(); }
        return Results.Ok(new { roleId });
    }

    public IResult Assign(Guid company, AssignMissing input)
    {
        if (input.Items is not { Length: > 0 and <= 500 } || input.Items.Any(x => x == null))
            return Results.BadRequest();
        if (db == null)
        {
            lock (_roles) return Apply(company, input);
        }
        return db.Database.CreateExecutionStrategy().Execute(() =>
        {
            using var tx = db.Database.BeginTransaction(IsolationLevel.Serializable);
            var result = Apply(company, input);
            if (result is IStatusCodeHttpResult { StatusCode: 200 }) tx.Commit();
            return result;
        });
    }

    private IResult Apply(Guid company, AssignMissing input)
    {
        // Recheck the entire selection and its price before creating any billable enrollment.
        var report = Report(company);
        var missing = report.Workers.SelectMany(w => w.Cells.Where(c => c.CanAssign).Select(c => (w.Id, c.CourseId)))
            .ToHashSet();
        var choices = input.Items!.OfType<TrainingChoice>().ToArray();
        if (input.TotalCents != choices.Length * report.PriceCents || input.Currency != report.Currency ||
            choices.Any(x => !missing.Remove((x.WorkerId, x.CourseId)))) return Results.Conflict();
        if (choices.Any(x => x.DueAt <= report.CheckedAt || x.DueAt > report.CheckedAt.AddDays(367))) return Results.BadRequest();
        foreach (var choice in choices)
        {
            if (!repository.CreateEnrollment(company, new(choice.WorkerId, choice.CourseId, choice.DueAt)).IsSuccess)
                return Results.Conflict();
        }
        return Results.Ok(new { count = choices.Length });
    }
}
