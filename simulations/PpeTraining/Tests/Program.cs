static void Expect(bool condition, string reason)
{
    if (!condition) throw new InvalidOperationException(reason);
}

foreach (var step in PpeAttempt.Steps)
{
    Expect(step.Choices.Length == 3 && step.SerbianChoices.Length == 3 && step.Props.Length == 3,
        "Each station needs three matching props and labels.");
    Expect(step.CorrectMask > 0 && step.CorrectMask < (1 << step.Choices.Length)
        && PpeAttempt.CountSelections(step.CorrectMask) == step.PickCount, "Each station needs a valid correct selection.");
    Expect(!string.IsNullOrWhiteSpace(step.Feedback) && !string.IsNullOrWhiteSpace(step.SerbianFeedback),
        "Feedback must be available in both languages.");
}

for (var intended = 0; intended <= PpeAttempt.Steps.Length; intended++)
{
    var attempt = new PpeAttempt();
    Expect(!attempt.Passed, "An unfinished attempt cannot pass.");
    for (var i = 0; i < PpeAttempt.Steps.Length; i++)
    {
        var step = attempt.Current;
        var answer = step.CorrectMask;
        var distractor = Enumerable.Range(1, (1 << step.Choices.Length) - 1)
            .First(mask => mask != answer && PpeAttempt.CountSelections(mask) == step.PickCount);
        Expect(!attempt.Advance(), "Cannot skip an unanswered station.");
        Expect(!attempt.Submit(-1) && !attempt.Submit(1 << step.Choices.Length), "Reject invalid choices.");
        Expect(!attempt.Submit(step.PickCount == 1 ? 3 : 1), "Reject a selection with the wrong number of items.");
        Expect(attempt.Submit(i < intended ? answer : distractor), "Accept first valid selection.");
        Expect(!attempt.Submit(answer), "Cannot alter a submitted answer.");
        Expect(attempt.Advance(), "Advance after answering.");
    }
    Expect(attempt.Finished && attempt.CorrectCount == intended && attempt.Score == intended * 20, "Score mismatch.");
    Expect(attempt.Passed == (intended >= 4), "The pass threshold must be 80 percent.");
    Expect(!attempt.Advance() && !attempt.Submit(0), "The result must stay final.");
}

Console.WriteLine("PPE lesson: all six possible scores, pass threshold, answer rules, and bilingual content passed.");
