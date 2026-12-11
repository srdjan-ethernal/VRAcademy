using System.ComponentModel.DataAnnotations;
using VRAcademy.Api.Persistence.Entities;
using VRAcademy.Api.Services;

namespace VRAcademy.Api.Models;

public sealed record CreateDemoRequest(string? FirstName, string? LastName, string? Email, string? Industry, string? Company)
{
    public DemoRequestEntity? ToEntity()
    {
        var email = Email?.Trim();
        static bool Valid(string? value, int max) => !string.IsNullOrWhiteSpace(value)
            && value.Trim().Length <= max && !value.Any(char.IsControl);
        if (!Valid(FirstName, 100) || !Valid(LastName, 100) || !Valid(Industry, 150)
            || !Valid(Company, 200) || !Valid(email, 254) || !new EmailAddressAttribute().IsValid(email)
            || string.Equals(email, TesterAccess.PanelMarker, StringComparison.OrdinalIgnoreCase))
            return null;
        return new DemoRequestEntity { Id = Guid.NewGuid(), FirstName = FirstName!.Trim(), LastName = LastName!.Trim(),
            Email = email!, Industry = Industry!.Trim(), Company = Company!.Trim(), CreatedAtUtc = DateTimeOffset.UtcNow };
    }
}
