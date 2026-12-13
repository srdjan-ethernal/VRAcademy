using VRAcademy.Api.Domain;

namespace VRAcademy.Api.Models;

public sealed record EnrollmentTopicResult(Guid EnrollmentId, int[]? FirstMissed, int[]? LatestMissed)
{
    public static IReadOnlyCollection<EnrollmentTopicResult> Summarize(IEnumerable<TrainingAttempt> attempts)
    {
        // Include older graded attempts in the ordering, even if their answers are unavailable.
        return attempts.Where(a => a.Score != null && a.CompletedAt != null)
            .GroupBy(a => a.EnrollmentId)
            .Select(group =>
            {
                var ordered = group.OrderBy(a => a.CompletedAt).ThenBy(a => a.StartedAt).ToArray();
                return new EnrollmentTopicResult(group.Key, ordered[0].MissedTopics, ordered[^1].MissedTopics);
            }).ToArray();
    }
}
