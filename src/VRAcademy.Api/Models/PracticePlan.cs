using VRAcademy.Api.Domain;

namespace VRAcademy.Api.Models;

public sealed record PracticeSubmission(string ExamId, FieldAnswer?[]? Answers);

public sealed record PracticePlan(Guid EnrollmentId, string ExamId, int[] Questions, DateTimeOffset? CompletedAt)
{
    public static PracticePlan? From(TrainingAttempt attempt)
    {
        if (attempt.Assessment is not { Version: 1 } assessment) return null;
        // Each topic has two consecutive variants; practice uses the other one.
        var questions = assessment.Answers.Where(a => !a.Correct)
            .OrderBy(a => a.Topic).Select(a => a.Question ^ 1).ToArray();
        return questions.Length == 0 ? null :
            new(attempt.EnrollmentId, attempt.ExamId, questions, attempt.PracticeCompletedAt);
    }

    public bool IsComplete(PracticeSubmission submission) =>
        ExamId == submission.ExamId && submission.Answers is { } answers &&
        answers.Length == Questions.Length &&
        Questions.All(question => answers.Any(a => a?.Question == question && a.Choice == 0));
}
