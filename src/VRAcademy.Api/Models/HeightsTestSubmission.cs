namespace VRAcademy.Api.Models;

public sealed record HeightsAnswer(int? Question, int? Choice);

public sealed record HeightsTestSubmission(string ExamId, HeightsAnswer?[]? Answers, int DurationMinutes)
{
    // Unity draws one question from each of five pairs. Choice is the stable
    // content index, not the randomized position of the button on screen.
    public int? Grade()
    {
        if (string.IsNullOrWhiteSpace(ExamId) || DurationMinutes is < 1 or > 1440 ||
            Answers is not { Length: 5 } ||
            Answers.Any(a => a?.Question is not (>= 0 and < 10) || a.Choice is not (>= 0 and < 3)) ||
            Answers.Select(a => a!.Question!.Value / 2).Distinct().Count() != 5)
            return null;

        return Answers.Count(a => a!.Choice == 0) * 20;
    }
}
