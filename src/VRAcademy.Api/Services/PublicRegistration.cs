namespace VRAcademy.Api.Services;

internal static class PublicRegistration
{
    public const string CompanyNotFound = "company_not_found";
    public const string InvalidCompany = "Unesite naziv kompanije (do 200 znakova).";
    public static bool ValidName(string? name) =>
        !string.IsNullOrWhiteSpace(name) && name.Trim().Length <= 200 && !name.Any(char.IsControl);
    public const string WorkerAlreadyExists = "Registracija za ovu email adresu nije dostupna. Kontaktirajte administratora.";
}
