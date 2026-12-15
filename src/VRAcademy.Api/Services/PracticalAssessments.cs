using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Models;
using VRAcademy.Api.Persistence;

namespace VRAcademy.Api.Services;

public sealed record AssignPractical(Guid EnrollmentId, DateTimeOffset DigitalPassedAt, Guid AssessorId,
    string? Location, string? FormVersion, string?[]? Criteria, Guid? PreviousId);
public sealed record CompletePractical(bool?[]? Checks, string? Notes);
public sealed record PracticalAssigned(Guid Id);

public sealed class PracticalAssessments(ITrainingRepository repository, IAuthService auth, TrainingDbContext? db = null)
{
    private readonly Dictionary<Guid, PracticalAssessment> _memory = [];

    private IQueryable<PracticalAssessment> Rows(Guid company)
    {
        if (db != null) return db.PracticalAssessments.AsNoTracking().Where(a => a.CompanyId == company);
        lock (_memory) return _memory.Values.Where(a => a.CompanyId == company).ToArray().AsQueryable();
    }

    internal IEnumerable<PracticalAssessment> ForCompany(Guid company) => Rows(company).AsEnumerable();

    public IEnumerable<UserProfileResponse> Candidates(Worker worker) =>
        auth.GetUsersForCompany(worker.CompanyId).Where(u => u.CompanyId == worker.CompanyId &&
            !string.Equals(u.Email.Trim(), worker.Email.Trim(), StringComparison.OrdinalIgnoreCase));

    public static IEnumerable<Enrollment> Latest(IEnumerable<Enrollment> enrollments) =>
        enrollments.GroupBy(e => e.CourseId).Select(g => g.OrderByDescending(e => e.EnrolledAt).ThenBy(e => e.Id).First());

    private static bool Current(PracticalAssessment a, IEnumerable<Enrollment> latest) =>
        latest.Any(e => e.Id == a.EnrollmentId && e.ExamId == a.ExamId &&
            e.Status == EnrollmentStatus.Passed && e.CompletedAt == a.DigitalPassedAt);

    private static object View(PracticalAssessment a, Guid viewer, bool current) => new
    {
        a.Id, a.CourseId, a.WorkerId, a.EnrollmentId, a.DigitalPassedAt, a.Sequence, a.AssignedAt,
        a.AssessorName, a.Location, a.FormVersion, a.ClosedAt, a.Passed, a.Notes,
        Current = current, CanAssess = current && a.AssessorId == viewer && a.ClosedAt == null,
        Criteria = JsonSerializer.Deserialize<string[]>(a.CriteriaJson),
        Checks = a.ChecksJson == null ? null : JsonSerializer.Deserialize<bool[]>(a.ChecksJson)
    };

    public object[] History(UserProfileResponse actor, Guid workerId, Enrollment[] latest) =>
        Rows(actor.CompanyId).Where(a => a.WorkerId == workerId).AsEnumerable()
            .OrderByDescending(a => a.AssignedAt).ThenByDescending(a => a.Sequence)
            .Select(a => View(a, actor.Id, Current(a, latest))).ToArray();

    public IEnumerable<object> Tasks(UserProfileResponse actor, Guid? workerId)
    {
        var pending = Rows(actor.CompanyId).Where(a => a.AssessorId == actor.Id && a.ClosedAt == null);
        if (workerId.HasValue) pending = pending.Where(a => a.WorkerId == workerId.Value);
        foreach (var group in pending.ToList().GroupBy(a => a.WorkerId))
        {
            var worker = repository.GetWorker(actor.CompanyId, group.Key);
            if (worker == null || string.Equals(actor.Email.Trim(), worker.Email.Trim(), StringComparison.OrdinalIgnoreCase)) continue;
            var latest = Latest(repository.GetEnrollments(actor.CompanyId, worker.Id)).ToArray();
            foreach (var row in group.Where(a => Current(a, latest)))
                yield return new { worker.FirstName, worker.LastName, worker.Id, row.CourseId,
                    Assessment = workerId.HasValue ? View(row, actor.Id, true) : null };
        }
    }

    public IResult Assign(UserProfileResponse actor, Guid workerId, AssignPractical input)
    {
        var worker = repository.GetWorker(actor.CompanyId, workerId);
        if (worker == null) return Results.NotFound();
        var assessor = Candidates(worker).SingleOrDefault(u => u.Id == input.AssessorId);
        if (assessor == null || string.IsNullOrWhiteSpace(input.Location) || input.Location.Length > 160 ||
            string.IsNullOrWhiteSpace(input.FormVersion) || input.FormVersion.Length > 60 ||
            input.Criteria is not { Length: >= 1 and <= 20 } ||
            input.Criteria.Any(c => string.IsNullOrWhiteSpace(c) || c.Length > 300)) return Results.BadRequest();

        var enrollment = Latest(repository.GetEnrollments(actor.CompanyId, workerId))
            .SingleOrDefault(e => e.Id == input.EnrollmentId);
        if (enrollment?.Status != EnrollmentStatus.Passed || enrollment.CompletedAt != input.DigitalPassedAt)
            return Results.Conflict();

        var last = Rows(actor.CompanyId).Where(a => a.EnrollmentId == enrollment.Id && a.ExamId == enrollment.ExamId)
            .OrderByDescending(a => a.Sequence).FirstOrDefault();
        if (last?.Id != input.PreviousId || last is { ClosedAt: null }) return Results.Conflict();
        var row = new PracticalAssessment(Guid.NewGuid(), actor.CompanyId, workerId, enrollment.CourseId,
            enrollment.Id, enrollment.ExamId, input.DigitalPassedAt, (last?.Sequence ?? 0) + 1,
            actor.Id, DateTimeOffset.UtcNow, assessor.Id, $"{assessor.FirstName} {assessor.LastName}",
            input.Location.Trim(), input.FormVersion.Trim(), JsonSerializer.Serialize(input.Criteria.Select(c => c!.Trim())));
        if (db == null)
        {
            lock (_memory)
            {
                if (_memory.Values.Any(a => a.EnrollmentId == row.EnrollmentId && a.ExamId == row.ExamId &&
                    a.Sequence == row.Sequence)) return Results.Conflict();
                _memory.Add(row.Id, row);
            }
        }
        else
        {
            db.PracticalAssessments.Add(row);
            try { db.SaveChanges(); }
            catch (DbUpdateException) when (Rows(actor.CompanyId).Any(a => a.EnrollmentId == row.EnrollmentId &&
                a.ExamId == row.ExamId && a.Sequence == row.Sequence)) { return Results.Conflict(); }
        }
        return Results.Ok(new PracticalAssigned(row.Id));
    }

    // Only an administrator can cancel. Cancellation is a permanent entry, not a deletion.
    public IResult Close(UserProfileResponse actor, Guid id, CompletePractical? input)
    {
        if (input == null && actor.Role is not (UserRole.CompanyAdministrator or UserRole.SystemAdministrator))
            return Results.StatusCode(403);
        var row = Rows(actor.CompanyId).SingleOrDefault(a => a.Id == id);
        if (row == null || (input != null && row.AssessorId != actor.Id)) return Results.NotFound();
        if (row.ClosedAt != null || !Current(row, Latest(repository.GetEnrollments(actor.CompanyId, row.WorkerId))))
            return Results.Conflict();
        var closed = row with { ClosedAt = DateTimeOffset.UtcNow, ClosedBy = actor.Id };
        if (input != null)
        {
            var worker = repository.GetWorker(actor.CompanyId, row.WorkerId);
            if (worker == null || string.Equals(worker.Email.Trim(), actor.Email.Trim(), StringComparison.OrdinalIgnoreCase))
                return Results.NotFound();
            if (input.Checks == null || input.Checks.Length != JsonSerializer.Deserialize<string[]>(row.CriteriaJson)!.Length ||
                input.Checks.Any(c => c == null) || input.Notes?.Length > 1500) return Results.BadRequest();
            var passed = input.Checks.All(c => c == true);
            if (!passed && string.IsNullOrWhiteSpace(input.Notes)) return Results.BadRequest();
            closed = closed with { Passed = passed, ChecksJson = JsonSerializer.Serialize(input.Checks), Notes = input.Notes?.Trim() };
        }
        if (db == null)
        {
            lock (_memory)
            {
                if (_memory[id].ClosedAt != null) return Results.Conflict();
                _memory[id] = closed;
            }
        }
        else
        {
            var entry = db.Attach(row);
            entry.CurrentValues.SetValues(closed);
            try { db.SaveChanges(); }
            catch (DbUpdateConcurrencyException) { return Results.Conflict(); }
        }
        return Results.NoContent();
    }
}
