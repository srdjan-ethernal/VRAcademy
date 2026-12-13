using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace VRAcademy.Api.Domain;

public sealed record TrainingAttempt(
    Guid EnrollmentId, string ExamId, DateTimeOffset? StartedAt, DateTimeOffset? CompletedAt,
    string Status, int? Score, int? DurationMinutes)
{
    [MaxLength(512), JsonIgnore]
    public string? AssessmentJson { get; init; }
    public DateTimeOffset? PracticeCompletedAt { get; init; }

    [NotMapped, JsonIgnore]
    public FieldAssessment? Assessment => AssessmentJson == null ? null :
        JsonSerializer.Deserialize<FieldAssessment>(AssessmentJson);

    // Null = pre-analytics or external result. An empty list means no mistakes.
    [NotMapped]
    public int[]? MissedTopics => Assessment is { Version: 1 } paper
        ? paper.Answers.Where(a => !a.Correct).Select(a => a.Topic).Order().ToArray()
        : null;

    public static TrainingAttempt Start(Guid enrollmentId, string examId) =>
        new(enrollmentId, examId, DateTimeOffset.UtcNow, null, "InProgress", null, null);

    public TrainingAttempt Finish(Enrollment result) => this with
    {
        Status = result.Status.ToString(), Score = result.Score, DurationMinutes = result.DurationMinutes,
        CompletedAt = result.CompletedAt
    };
}

public sealed record GradedAnswer(int Question, int Choice, int Topic, bool Correct);

public sealed record FieldAssessment(int Version, GradedAnswer[] Answers)
{
    [JsonIgnore]
    public int Score => Answers.Count(a => a.Correct) * 20;
    public string Serialize() => JsonSerializer.Serialize(this);
}
