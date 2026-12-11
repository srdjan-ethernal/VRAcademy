using System.Security.Cryptography;
using System.Text;

namespace VRAcademy.Api.Services;

public sealed class TesterAccess(IConfiguration configuration)
{
    public const string PanelMarker = "test@test.com";
    public const string Restricted = "Access is restricted to invited testers.";

    public bool Allows(string? email)
    {
        var address = email?.Trim();
        return !string.IsNullOrEmpty(address)
            && !string.Equals(address, PanelMarker, StringComparison.OrdinalIgnoreCase)
            && (configuration["TesterAccess:Emails"] ?? "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
                .Contains(address, StringComparer.OrdinalIgnoreCase);
    }

    public bool AcceptsInvitation(string? code)
    {
        var expected = configuration["TesterAccess:RegistrationCode"];
        return expected is { Length: >= 24 } && code is { Length: >= 24 and <= 512 }
            && CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(expected)),
                SHA256.HashData(Encoding.UTF8.GetBytes(code)));
    }
}
