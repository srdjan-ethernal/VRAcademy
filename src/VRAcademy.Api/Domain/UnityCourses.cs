namespace VRAcademy.Api.Domain;

public static class UnityCourses
{
    public const string ComingSoon = "Coming soon";
    public const string Heights = "working-at-heights";
    public const string HeightsTestRequired = "Complete the Working at Heights final assessment.";

    public static bool IsReleased(string? code) => code?.Trim().ToLowerInvariant() is
        "fire-protection" or "first-aid" or "radioactive-materials" or "personal-protective-equipment" or Heights;
}
