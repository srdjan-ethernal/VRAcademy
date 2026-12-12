namespace VRAcademy.Api.Domain;

public static class UnityCourses
{
    public const string ComingSoon = "Coming soon";
    public const string Heights = "working-at-heights";
    public const string FieldTestRequired = "Complete the assigned field course final assessment.";
    public static bool HasFieldTest(string? code) => code is Heights or "forklift-safety" or "confined-space-entry" or "gas-leak-response";
    public static string CertificatePrefix(string code) => code == Heights ? "WAH" : code.ToUpperInvariant();

    public static bool IsReleased(string? code) => code?.Trim().ToLowerInvariant() is
        "fire-protection" or "first-aid" or "radioactive-materials" or "personal-protective-equipment" || HasFieldTest(code?.Trim().ToLowerInvariant());
}
