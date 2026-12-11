using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;

namespace VRAcademy.Api.Services;

// This cookie records the entry step only. Account credentials and roles are still checked normally.
public sealed class AuthPanelGate(IDataProtectionProvider provider, IWebHostEnvironment environment)
{
    private const string Cookie = "vr_academy_auth_panel";
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);
    private readonly ITimeLimitedDataProtector _protector = provider.CreateProtector("VR Academy.AuthPanel.v1").ToTimeLimitedDataProtector();

    public static bool IsMarker(string? email) =>
        string.Equals(email?.Trim(), "tester@test.com", StringComparison.OrdinalIgnoreCase);

    public void Open(HttpContext context)
    {
        context.Response.Headers.CacheControl = "no-store";
        context.Response.Cookies.Append(Cookie, _protector.Protect("open", Lifetime), new CookieOptions
        {
            Path = "/api/auth", HttpOnly = true, SameSite = SameSiteMode.Lax,
            Secure = context.Request.IsHttps || !environment.IsDevelopment(), MaxAge = Lifetime, IsEssential = true
        });
    }

    public bool IsOpen(HttpRequest request)
    {
        if (!request.Cookies.TryGetValue(Cookie, out var value)) return false;
        try { return _protector.Unprotect(value) == "open"; }
        catch (CryptographicException) { return false; }
    }
}
