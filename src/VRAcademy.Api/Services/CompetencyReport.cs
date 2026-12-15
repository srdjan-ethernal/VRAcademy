using VRAcademy.Api.Domain;

namespace VRAcademy.Api.Services;

public sealed record RolePolicy(Guid Id, string Name, Guid Revision, TrainingRequirement[] Requirements);
public sealed record Competency(Guid CourseId, string Digital, string? Practical, bool Ready,
    bool Overdue, bool Expiring, bool CanAssign, DateTimeOffset DueAt, DateTimeOffset? ValidUntil,
    DateTimeOffset? CompletedAt, string? Renewal);
public sealed record WorkerCompetencies(Guid Id, string FirstName, string LastName, string Department,
    Guid? RoleId, string Location, Guid? Revision, Competency[] Cells, DateTimeOffset[] Passes);
public sealed record CompetencyReport(RolePolicy[] Roles, WorkerCompetencies[] Workers,
    DateTimeOffset CheckedAt, int PriceCents, string Currency)
{
    public static Competency Evaluate(TrainingRequirement rule, DateTimeOffset assignedAt,
        IEnumerable<Enrollment> assignments, IEnumerable<Certificate> certificates,
        ILookup<Guid, PracticalAssessment> assessments, DateTimeOffset now)
    {
        var latest = assignments.OrderByDescending(e => e.EnrolledAt).ThenBy(e => e.Id).FirstOrDefault();
        var open = assignments.FirstOrDefault(e => e.Status is EnrollmentStatus.Enrolled or EnrollmentStatus.InProgress);
        var certificate = certificates.Where(c => c.Status == CertificateStatus.Active && c.ValidUntil > now)
            .MaxBy(c => c.ValidUntil);
        var previous = certificates.MaxBy(c => c.IssuedAt);
        var valid = certificate != null;
        var digital = valid ? "Valid" : open?.Status.ToString() ??
            (latest?.Status == EnrollmentStatus.Failed ? "Failed" :
                previous == null ? "Missing" : previous.Status == CertificateStatus.Revoked ? "Revoked" : "Expired");

        // A renewal in progress does not erase the prior certificate. Never transfer a
        // practical result to a new exam, even when a reset reused the enrollment ID.
        var qualified = assignments.FirstOrDefault(e => e.Id == certificate?.Id && e.Status == EnrollmentStatus.Passed);
        string? practical = null;
        if (rule.Practical && valid)
        {
            var check = qualified == null ? null : assessments[qualified.Id]
                .Where(a => a.ExamId == qualified.ExamId && a.DigitalPassedAt == qualified.CompletedAt &&
                    (a.ClosedAt == null || a.Passed != null))
                .MaxBy(a => a.Sequence);
            practical = check == null ? "Required" : check.Passed switch
            {
                true => "Passed", false => "Retry", null => "Pending"
            };
        }

        var start = assignedAt > rule.AddedAt ? assignedAt : rule.AddedAt;
        var deadline = start.AddDays(rule.Days);
        if (!valid && previous?.Status != CertificateStatus.Revoked && previous?.ValidUntil > start)
            deadline = previous.ValidUntil;
        if (!valid && (open ?? latest)?.DueAt is { } due && (open != null || latest?.Status == EnrollmentStatus.Failed))
            deadline = due;
        var ready = valid && (!rule.Practical || practical == "Passed");
        return new(rule.CourseId, digital, practical, ready, !ready && deadline < now,
            certificate?.ValidUntil <= now.AddDays(30), !valid && open == null && latest?.Status != EnrollmentStatus.Failed,
            deadline, certificate?.ValidUntil ?? previous?.ValidUntil, qualified?.CompletedAt,
            valid && latest?.Id != certificate?.Id ? latest?.Status.ToString() : null);
    }
}
