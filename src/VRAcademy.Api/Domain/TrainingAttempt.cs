namespace VRAcademy.Api.Domain;

public sealed record TrainingAttempt(
    Guid EnrollmentId, string ExamId, DateTimeOffset? StartedAt, DateTimeOffset? CompletedAt,
    string Status, int? Score, int? DurationMinutes)
{
    public static TrainingAttempt Start(Guid enrollmentId, string examId) =>
        new(enrollmentId, examId, DateTimeOffset.UtcNow, null, "InProgress", null, null);

    public TrainingAttempt Finish(Enrollment result) => this with
    {
        Status = result.Status.ToString(), Score = result.Score, DurationMinutes = result.DurationMinutes,
        CompletedAt = result.CompletedAt
    };
}
