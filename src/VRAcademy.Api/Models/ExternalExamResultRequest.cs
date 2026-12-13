namespace VRAcademy.Api.Models;

public sealed record ExternalExamResultRequest(
    string Status,
    int Score,
    int DurationMinutes)
{
    public bool MatchesScore(int passScore) => Status?.Trim().ToLowerInvariant() switch
    {
        "passed" or "pass" or "polozeno" or "prosao" => Score >= passScore,
        "failed" or "fail" or "pao" or "nije polozeno" => Score < passScore,
        _ => false
    };
}
