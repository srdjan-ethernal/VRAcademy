using VRAcademy.Heights;
using Stage = VRAcademy.Heights.HeightsAttempt.Stage;

static void Check(bool ok, string detail) { if (!ok) throw new InvalidOperationException(detail); }
var session = new HeightsAttempt();
session.BeginTest();
Check(session.Phase == Stage.Brief, "Cannot skip practice");
session.Start();
for (int i = 0; i < HeightsAttempt.Stations.Length; i++)
{
    session.Continue();
    Check(session.Step == i && session.Phase == Stage.Locate, "Must inspect the station");
    session.Inspect();
    Check(!session.Answer(8), "Invalid option");
    Check(!session.Answer(Array.IndexOf(session.Order, 2)), "Unsafe option cannot advance");
    Check(session.Answer(Array.IndexOf(session.Order, 0)), "Correct site action");
    if (i == 0 || i == 4)
    {
        session.Continue();
        Check(session.Phase == Stage.Record && !session.Record("NW-0000"), "Require actual asset ID");
        Check(session.Record(" "+session.Tag.ToLowerInvariant()+" "), "Record this station's ID");
    }
    Check(session.Phase == Stage.Debrief && !session.Answer(0), "No double grading");
    session.Continue();
}
int[] last = Array.Empty<int>();
for (int attempt = 1; attempt <= 32; attempt++)
{
    Check(session.Phase == Stage.Assessment && session.Attempts == attempt, "Assessment started");
    Check(session.Paper.Select(n => n / 2).Distinct().Count() == 5, "All topics represented");
    Check(last.Length == 0 || session.Paper.Except(last).Any(), "At least one different question on retry");
    last = session.Paper.ToArray();
    int correct = attempt % 6;
    for (int q=0;q<5;q++) Check(session.Answer(Array.IndexOf(session.Order, q<correct ? 0 : 1)), "Exam answer");
    Check(session.Phase == Stage.Result && session.Correct == correct, "Final score");
    Check(!session.Answer(0), "Score locked");
    session.BeginTest();
}
Console.WriteLine("Passed: required tasks and tags, blocked unsafe actions, graded answers and 32 varied attempts.");
