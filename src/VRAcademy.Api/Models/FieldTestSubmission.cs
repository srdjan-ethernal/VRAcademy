using VRAcademy.Api.Domain;

namespace VRAcademy.Api.Models;

public sealed record FieldAnswer(int? Question, int? Choice);

public sealed record FieldTestSubmission(string ExamId, FieldAnswer?[]? Answers, int DurationMinutes)
{
    // Unity draws one question from each of five pairs. Choice is the stable
    // content index, not the randomized position of the button on screen.
    public FieldAssessment? Assess()
    {
        if (string.IsNullOrWhiteSpace(ExamId) || DurationMinutes is < 1 or > 1440 ||
            Answers is not { Length: 5 } ||
            Answers.Any(a => a?.Question is not (>= 0 and < 10) || a.Choice is not (>= 0 and < 3)) ||
            Answers.Select(a => a!.Question!.Value / 2).Distinct().Count() != 5)
            return null;

        return new FieldAssessment(1, Answers.Select(a =>
        {
            var question = a!.Question!.Value;
            var choice = a.Choice!.Value;
            return new GradedAnswer(question, choice, question / 2, choice == 0);
        }).ToArray());
    }
}
