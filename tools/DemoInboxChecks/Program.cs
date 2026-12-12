using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Persistence;
using VRAcademy.Api.Persistence.Entities;
using VRAcademy.Api.Services;

// Both modes run from the repository root and never connect to the production database.
bool preview = args.SequenceEqual(new[] { "--preview" });
var privateDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VRAcademy", "DemoInboxPreview");
var dbPath = preview ? Path.Combine(privateDir, "requests.db") : Path.Combine(Path.GetTempPath(), $"vr-demo-{Guid.NewGuid():N}.db");
var roles = new[] { UserRole.SystemAdministrator, UserRole.CompanyAdministrator, UserRole.User };
Environment.SetEnvironmentVariable("Database__Provider", "InMemory");
Environment.SetEnvironmentVariable("ASPNETCORE_ENVIRONMENT", "Development");
const string previewAdmin = "admin@preview.invalid";
WebApplicationFactory<TrainingDbContext> Host() => new WebApplicationFactory<TrainingDbContext>()
    .WithWebHostBuilder(b => b.UseContentRoot(Path.GetFullPath("src/VRAcademy.Api")).ConfigureServices(s =>
    {
        s.AddDbContext<TrainingDbContext>(o => o.UseSqlite($"Data Source={dbPath};Pooling=False")
            .ReplaceService<IModelCustomizer, TestDates>());
        s.AddScoped<IAuthService, EfAuthService>();
    }));
void Check(bool ok, string name) { if (!ok) throw new InvalidOperationException(name); }
if (preview)
{
    Directory.CreateDirectory(privateDir);
    var web = Path.Combine(privateDir, "public");
    Directory.CreateDirectory(Path.Combine(web, "assets"));
    foreach (var file in new[] { "login.html", "worker.html", "system-admin.html", "system-demo-requests.html" })
        File.WriteAllText(Path.Combine(web,file), File.ReadAllText(file).Replace("</head>",
            "<script>window.SAFETY_SIM_API_BASE_URL=location.origin;</script></head>"));
    foreach (var file in new[] { "styles.css", "script.js", "global-languages.js", "assets/vr-academy-icon.svg" })
        File.Copy(file, Path.Combine(web,file), true);
    var credentials = Path.Combine(privateDir, "admin-login.txt");
    if (!File.Exists(credentials))
        File.WriteAllLines(credentials, [previewAdmin, Convert.ToHexString(System.Security.Cryptography.RandomNumberGenerator.GetBytes(24))]);
    using var previewHost = Host().WithWebHostBuilder(b => b.UseWebRoot(web));
    var port = int.TryParse(Environment.GetEnvironmentVariable("VRACADEMY_PREVIEW_PORT"), out var configured) ? configured : 0;
    previewHost.UseKestrel(k => k.Listen(System.Net.IPAddress.Loopback, port));
    using var client = previewHost.CreateClient();
    using (var scope = previewHost.Services.CreateScope())
    {
        var db = scope.ServiceProvider.GetRequiredService<TrainingDbContext>();
        db.Database.EnsureCreated();
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string,string?>
        {
            ["DemoAccount:Email"] = previewAdmin, ["DemoAccount:Password"] = File.ReadAllLines(credentials)[1],
            ["DemoAccount:FirstName"] = "Local", ["DemoAccount:LastName"] = "Admin"
        }).Build();
        if (!db.Users.Any(u => u.Email == previewAdmin)) DemoAccountSeeder.EnsureDemoAccount(db, config);
    }
    Console.WriteLine($"Local inbox: {new Uri(client.BaseAddress!, "/login.html")} | Credentials: {credentials}");
    await Task.Delay(Timeout.Infinite);
    return;
}
try
{
    var account = new { email = "signup@example.invalid", password = Guid.NewGuid().ToString("N"), firstName = "New", lastName = "Worker", companyName = "  nOrTh wOrKs  " };
    Environment.SetEnvironmentVariable("Features__RequestDemo", "true");
    using (var host = Host())
    using (var client = host.CreateClient())
    {
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TrainingDbContext>();
        db.Database.EnsureCreated();
        var company = new CompanyEntity { Id = Guid.NewGuid(), Name = "Ethernal" };
        var northWorks = new CompanyEntity { Id = Guid.NewGuid(), Name = "North Works" };
        db.Companies.Add(northWorks);
        foreach (var role in roles)
            db.AuthSessions.Add(new AuthSessionEntity { AccessToken = role.ToString(), ExpiresAt = DateTimeOffset.UtcNow.AddHours(1),
                User = new UserEntity { Id = Guid.NewGuid(), Company = company, Email = $"{role}@example.invalid", Role = role } });
        await db.SaveChangesAsync();
        Check((await client.PostAsJsonAsync("/api/auth/register", account)).StatusCode == HttpStatusCode.Forbidden, "entry required");
        (await client.PostAsJsonAsync("/api/auth/panel", new { email = "tester@test.com" })).EnsureSuccessStatusCode();
        var unknown = await client.PostAsJsonAsync("/api/auth/register", account with { companyName = "Missing Company" });
        Check(unknown.StatusCode == HttpStatusCode.UnprocessableEntity
            && (await unknown.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString() == "company_not_found", "unknown company handoff");
        Check(!db.Users.Any(u => u.Email == account.email) && !db.Workers.Any(w => w.Email == account.email)
            && !db.Companies.Any(c => c.Name == "Missing Company") && !db.DemoRequests.Any(), "no side effects for unknown company");
        Check((await client.PostAsJsonAsync("/api/auth/register", account)).StatusCode == HttpStatusCode.Created, "worker registration without invitation");
        Check(db.Workers.Single(w => w.Email == account.email).CompanyId == northWorks.Id &&
            db.Users.Single(u => u.Email == account.email).CompanyId == northWorks.Id, "selected tenant owns worker and user");
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var external = new VRAcademy.Api.Models.ExternalLoginRequest("google@example.invalid", "Google", "Worker", true, northWorks.Id);
        Check(auth.LoginWithExternalProvider(external).Value?.User.CompanyId == northWorks.Id, "external signup uses selected tenant");
        Check(auth.LoginWithExternalProvider(external with { RegistrationCompanyId = company.Id }).Value?.User.CompanyId == northWorks.Id, "existing external user stays in original tenant");
        for (var i = 1; i <= 26; i++)
        {
            var post = await client.PostAsJsonAsync("/api/demo-requests", new { firstName = $"Visitor {i}", lastName = "Test",
                email = $"v{i}@example.invalid", industry = "Energy", company = "Example" });
            Check(post.StatusCode == HttpStatusCode.NoContent, "intake");
        }
    }
    Environment.SetEnvironmentVariable("Features__RequestDemo", null);
    using var restarted = Host();
    using var reader = restarted.CreateClient();
    Check((await reader.PostAsJsonAsync("/api/auth/panel", new { email = "tester@test.com" })).StatusCode == HttpStatusCode.NotFound, "entry disabled by default");
    var demo = await reader.PostAsJsonAsync("/api/demo-requests", new { firstName = "Visitor 27", lastName = "New", email = "lead@example.invalid", industry = "Energy", company = "Missing Company" });
    Check(demo.StatusCode == HttpStatusCode.NoContent, "demo intake works with direct login");
    var login = await reader.PostAsJsonAsync("/api/auth/login", account);
    login.EnsureSuccessStatusCode();
    var profile = (await login.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("user");
    Check(profile.GetProperty("role").GetString() == "User" && profile.GetProperty("email").GetString() == account.email, "same stored user after restart");
    const string url = "/api/system/demo-requests";
    Check((await reader.GetAsync(url)).StatusCode == HttpStatusCode.Unauthorized, "anonymous denied");
    foreach (var role in roles.Skip(1)) {
        reader.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", role.ToString());
        Check((await reader.GetAsync(url)).StatusCode == HttpStatusCode.Forbidden, "non-system role denied");
    }
    reader.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", roles[0].ToString());
    var first = await reader.GetAsync(url);
    first.EnsureSuccessStatusCode();
    Check(first.Headers.CacheControl?.NoStore == true, "no caching of contacts");
    var a = await first.Content.ReadFromJsonAsync<JsonElement>();
    var b = await reader.GetFromJsonAsync<JsonElement>(url + "?page=2");
    Check(a.GetProperty("hasMore").GetBoolean() && !b.GetProperty("hasMore").GetBoolean(), "paging");
    var rows = a.GetProperty("items").EnumerateArray().Concat(b.GetProperty("items").EnumerateArray()).ToArray();
    Check(a.GetProperty("items").GetArrayLength() == 25 && rows.Length == 27, "all rows retained after restart");
    Check(rows.Select(r => r.GetProperty("firstName").GetString())
        .SequenceEqual(Enumerable.Range(1,27).Reverse().Select(i => $"Visitor {i}")), "newest first across pages");
    Check((await reader.GetAsync(url + "?page=0")).StatusCode == HttpStatusCode.BadRequest, "invalid page");
    Console.WriteLine("PASS: worker registration and login across restart, persisted demo requests, newest first, pagination and all three access levels.");
}
finally { File.Delete(dbPath); }

sealed class TestDates(ModelCustomizerDependencies dependencies) : ModelCustomizer(dependencies)
{
    public override void Customize(ModelBuilder model, DbContext db)
    {
        base.Customize(model, db);
        // SQLite cannot order DateTimeOffset columns directly. Production uses SQL Server.
        model.Entity<DemoRequestEntity>().Property(r => r.CreatedAtUtc).HasConversion<long>();
        model.Entity<AuthSessionEntity>().Property(s => s.ExpiresAt).HasConversion<long>();
    }
}
