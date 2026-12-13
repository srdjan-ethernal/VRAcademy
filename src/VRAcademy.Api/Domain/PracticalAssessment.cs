namespace VRAcademy.Api.Domain;

// Snapshot the approved checklist and the digital pass, including across exam resets.
public sealed record PracticalAssessment(
    Guid Id, Guid CompanyId, Guid WorkerId, Guid CourseId, Guid EnrollmentId,
    string ExamId, DateTimeOffset DigitalPassedAt, int Sequence,
    Guid AssignedBy, DateTimeOffset AssignedAt, Guid AssessorId, string AssessorName,
    string Location, string FormVersion, string CriteriaJson,
    DateTimeOffset? ClosedAt = null, Guid? ClosedBy = null,
    bool? Passed = null, string? ChecksJson = null, string? Notes = null);
