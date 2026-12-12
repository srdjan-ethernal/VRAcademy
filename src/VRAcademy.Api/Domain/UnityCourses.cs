namespace VRAcademy.Api.Domain;

public static class UnityCourses
{
    public const string ComingSoon = "Coming soon";

    public static bool IsReleased(string? code) => code?.Trim().ToLowerInvariant() is
        "fire-protection" or "first-aid" or "radioactive-materials" or "personal-protective-equipment";
}
