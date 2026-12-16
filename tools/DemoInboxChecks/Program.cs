using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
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
        s.RemoveAll<IAuthService>();
        s.RemoveAll<ITrainingRepository>();
        s.RemoveAll<IBillingService>();
        s.RemoveAll<AdminJournal>();
        s.RemoveAll<PracticalAssessments>();
        s.RemoveAll<JobRoles>();
        s.RemoveAll<TrainingCampaigns>();
        s.AddScoped<PracticalAssessments>();
        s.AddScoped<JobRoles>();
        s.AddScoped<TrainingCampaigns>();
        s.AddScoped<IBillingService, InMemoryBillingService>();
        s.AddScoped<IAuthService, EfAuthService>();
        s.AddScoped<ITrainingRepository, EfTrainingRepository>();
        s.AddScoped<AdminJournal>();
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
                User = new UserEntity { Id = Guid.NewGuid(), Company = company, Email = $"{role.ToString().ToLowerInvariant()}@example.invalid", Role = role } });
        await db.SaveChangesAsync();
        Check((await client.PostAsJsonAsync("/api/auth/register", account)).StatusCode == HttpStatusCode.Forbidden, "entry required");
        (await client.PostAsJsonAsync("/api/auth/panel", new { email = "tester@test.com" })).EnsureSuccessStatusCode();
        var unknown = await client.PostAsJsonAsync("/api/auth/register", account with { companyName = "Missing Company" });
        Check(unknown.StatusCode == HttpStatusCode.UnprocessableEntity
            && (await unknown.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("code").GetString() == "company_not_found", "unknown company handoff");
        Check(!db.Users.Any(u => u.Email == account.email) && !db.Workers.Any(w => w.Email == account.email)
            && !db.Companies.Any(c => c.Name == "Missing Company") && !db.DemoRequests.Any(), "no side effects for unknown company");
        Check((await client.PostAsJsonAsync("/api/auth/register", account)).StatusCode == HttpStatusCode.Forbidden, "uninvited registration denied");
        var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
        var invitation = auth.InviteCompanyUser(northWorks.Id, new(account.email, account.firstName, account.lastName, null, null, null), "http://localhost").Value!;
        var signup = new { account.email, account.firstName, account.lastName, account.companyName, account.password, invitationCode = invitation.TemporaryPassword };
        Check(!(await client.PostAsJsonAsync("/api/auth/login", account with { password = signup.invitationCode })).IsSuccessStatusCode, "temporary code is not a password");
        Check((await client.PostAsJsonAsync("/api/auth/register", signup with { invitationCode = "invalid" })).StatusCode == HttpStatusCode.Forbidden, "incorrect code");
        Check((await client.PostAsJsonAsync("/api/auth/register", signup with { password = signup.invitationCode })).StatusCode == HttpStatusCode.Forbidden, "new password required");
        Check((await client.PostAsJsonAsync("/api/auth/register", signup)).StatusCode == HttpStatusCode.Created, "invited registration");
        Check((await client.PostAsJsonAsync("/api/auth/register", signup)).StatusCode == HttpStatusCode.Forbidden, "code used once");
        Check(db.Workers.Single(w => w.Email == account.email).CompanyId == northWorks.Id &&
            db.Users.Single(u => u.Email == account.email).CompanyId == northWorks.Id, "selected tenant owns worker and user");
        var external = new VRAcademy.Api.Models.ExternalLoginRequest("google@example.invalid", "Google", "Worker", true, northWorks.Id);
        Check(!auth.LoginWithExternalProvider(external).IsSuccess, "uninvited Google registration denied");
        auth.InviteCompanyUser(northWorks.Id, new(external.Email, "Google", "Worker", null, null, null), "http://localhost");
        Check(auth.LoginWithExternalProvider(external).Value?.User.CompanyId == northWorks.Id, "external signup uses selected tenant");
        Check(auth.LoginWithExternalProvider(external with { RegistrationCompanyId = company.Id }).Value?.User.CompanyId == northWorks.Id, "existing external user stays in original tenant");
        client.DefaultRequestHeaders.Authorization = new("Bearer", roles[1].ToString());
        var protectedReset = await client.PostAsJsonAsync("/api/users/reset-password",
            new { email = "systemadministrator@example.invalid", newPassword = Guid.NewGuid().ToString("N") });
        Check(protectedReset.StatusCode == HttpStatusCode.BadRequest, "company admin cannot reset a system administrator");
        var invite = await client.PostAsJsonAsync("/api/invitations", new { email = "another@example.invalid", firstName = "Other", lastName = "Worker" });
        invite.EnsureSuccessStatusCode();
        var temporary = (await invite.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("temporaryPassword").GetString()!;
        var journal = scope.ServiceProvider.GetRequiredService<AdminJournal>();
        journal.Append(new(Guid.NewGuid(), northWorks.Id, Guid.NewGuid(), "admin@north.invalid", "assigned", null, DateTimeOffset.UtcNow));
        var log = await client.GetFromJsonAsync<JsonElement>("/api/admin/activities");
        Check(log.GetProperty("items").GetArrayLength() == 1 && log.GetProperty("items")[0].GetProperty("action").GetString() == "invited"
            && !log.ToString().Contains(temporary), "tenant activity only, no secrets");
        client.DefaultRequestHeaders.Authorization = null;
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
    var resultUrl = "/api/exams/unknown/result";
    var grade = new { status = "passed", score = 92, durationMinutes = 10 };
    var settings = restarted.Services.GetRequiredService<IConfiguration>();
    settings["ExamResults:Key"] = null;
    Check((await reader.PostAsJsonAsync(resultUrl, grade)).StatusCode == HttpStatusCode.ServiceUnavailable, "external results disabled by default");
    settings["ExamResults:Key"] = Guid.NewGuid().ToString("N");
    Check((await reader.PostAsJsonAsync(resultUrl, grade)).StatusCode == HttpStatusCode.Unauthorized, "external results require a valid server key");
    Check((await reader.PostAsJsonAsync($"/api/worker-portal/enrollments/{Guid.NewGuid()}/complete", grade)).StatusCode == HttpStatusCode.NotFound,
        "legacy worker score submission removed");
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
    Check((await reader.GetFromJsonAsync<JsonElement>("/api/admin/activities")).GetProperty("items").GetArrayLength() == 2, "system history across companies after restart");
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
    reader.DefaultRequestHeaders.Authorization = new("Bearer", roles[2].ToString());
    Check((await reader.GetAsync("/api/admin/activities")).StatusCode == HttpStatusCode.Forbidden, "no worker access to journal");
    await AutomaticReminderChecks.Run(reader, restarted.Services, settings);
    Console.WriteLine("PASS: invitation activation, login across restart, tenant activity and demo access, persistence and paging.");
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
        model.Entity<AdminActivity>().Property(a => a.OccurredAt).HasConversion<long>();
        model.Entity<EnrollmentEntity>().Property(e => e.EnrolledAt).HasConversion<long>();
        model.Entity<EnrollmentEntity>().Property(e => e.DueAt).HasConversion<long>();
        model.Entity<CertificateEntity>().Property(c => c.ValidUntil).HasConversion<long>();
        model.Entity<TrainingCampaign>().Property(c => c.DueAt).HasConversion<long>();
        model.Entity<TrainingCampaign>().Property(c => c.CreatedAt).HasConversion<long>();
    }
}
