using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.RateLimiting;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Models;
using VRAcademy.Api.Persistence;
using VRAcademy.Api.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

var databaseProvider = builder.Configuration["Database:Provider"] ?? "SqlServer";
var autoCreateDatabase = builder.Configuration.GetValue<bool>("Database:EnsureCreated");
var applyDatabaseMigrations = builder.Configuration.GetValue("Database:ApplyMigrations", false);
var connectionStringCandidates = new[]
{
    new ConnectionStringCandidate("DATABASE_URL", builder.Configuration["DATABASE_URL"]),
    new ConnectionStringCandidate("NEON_DATABASE_URL", builder.Configuration["NEON_DATABASE_URL"]),
    new ConnectionStringCandidate("ConnectionStrings:TrainingDatabase", builder.Configuration.GetConnectionString("TrainingDatabase")),
    new ConnectionStringCandidate("ConnectionStrings__TrainingDatabase", builder.Configuration["ConnectionStrings__TrainingDatabase"])
};
var normalizedConnectionStringCandidates = connectionStringCandidates
    .Select(candidate => candidate with { Value = NormalizeConnectionString(candidate.Value, databaseProvider) })
    .ToArray();
var usableConnectionString = normalizedConnectionStringCandidates
    .FirstOrDefault(candidate => IsUsableConnectionString(candidate.Value, databaseProvider));
var fallbackConnectionString = normalizedConnectionStringCandidates
    .FirstOrDefault(candidate => !string.IsNullOrWhiteSpace(candidate.Value));
var configuredInMemoryServices = databaseProvider.Equals("InMemory", StringComparison.OrdinalIgnoreCase)
    || databaseProvider.Equals("Memory", StringComparison.OrdinalIgnoreCase);
var fallbackToInMemory = builder.Configuration.GetValue("Database:FallbackToInMemory", true);
var useInMemoryServices = configuredInMemoryServices || (fallbackToInMemory && usableConnectionString is null);
var selectedConnectionString = useInMemoryServices
    ? new ConnectionStringCandidate(configuredInMemoryServices ? "InMemory" : "InMemoryFallback", null)
    : IsPostgreSqlProvider(databaseProvider) ? usableConnectionString : usableConnectionString ?? fallbackConnectionString;
var invalidConnectionStringSources = normalizedConnectionStringCandidates
    .Where(candidate => !string.IsNullOrWhiteSpace(candidate.Value) && !IsUsableConnectionString(candidate.Value, databaseProvider))
    .Select(candidate => candidate.Source)
    .ToArray();
var rawConnectionString = useInMemoryServices
    ? fallbackConnectionString?.Value
    : selectedConnectionString?.Value;
var connectionStringSource = selectedConnectionString?.Source ?? "none";
var connectionString = selectedConnectionString?.Value;
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
    ?? Array.Empty<string>();
var allowAnyOrigin = builder.Configuration.GetValue<bool>("Cors:AllowAnyOrigin");
const string frontendCorsPolicy = "Frontend";
const string GoogleOAuthStateCookieName = "vr_academy_google_oauth_state";

if (useInMemoryServices && invalidConnectionStringSources.Length > 0)
{
    Console.WriteLine($"Database startup: using in-memory services because these connection string sources are invalid: {string.Join(", ", invalidConnectionStringSources)}");
}

if (!useInMemoryServices)
{
    builder.Services.AddDbContext<TrainingDbContext>(options =>
    {
        if (databaseProvider.Equals("PostgreSql", StringComparison.OrdinalIgnoreCase)
            || databaseProvider.Equals("Postgres", StringComparison.OrdinalIgnoreCase))
        {
            if (string.IsNullOrWhiteSpace(connectionString))
            {
                throw new InvalidOperationException("ConnectionStrings:TrainingDatabase is required when Database:Provider is PostgreSql.");
            }

            options.UseNpgsql(connectionString);
            return;
        }

        var sqlServerConnectionString = connectionString
            ?? "Server=(localdb)\\MSSQLLocalDB;Database=VRAcademyTraining;Trusted_Connection=True;MultipleActiveResultSets=true";
        if (!sqlServerConnectionString.Contains("Server=", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("SQL Server connection string must include a 'Server=' segment. Check ConnectionStrings__TrainingDatabase.");
        }

        options.UseSqlServer(sqlServerConnectionString, sqlOptions =>
        {
            sqlOptions.EnableRetryOnFailure(
                maxRetryCount: 5,
                maxRetryDelay: TimeSpan.FromSeconds(15),
                errorNumbersToAdd: null);
        });
    });
}
builder.Services.AddCors(options =>
{
    options.AddPolicy(frontendCorsPolicy, policy =>
    {
        if (allowAnyOrigin)
        {
            policy.AllowAnyOrigin();
        }
        else
        {
            policy.WithOrigins(allowedOrigins);
        }

        policy
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});
if (useInMemoryServices)
{
    builder.Services.AddSingleton<ITrainingRepository, InMemoryTrainingRepository>();
    builder.Services.AddSingleton<IAuthService, InMemoryAuthService>();
    builder.Services.AddSingleton<IBillingService, InMemoryBillingService>();
    builder.Services.AddSingleton(new AdminJournal());
    builder.Services.AddSingleton<PracticalAssessments>();
    builder.Services.AddSingleton<JobRoles>();
    builder.Services.AddSingleton<TrainingCampaigns>();
}
else
{
    builder.Services.AddScoped<ITrainingRepository, EfTrainingRepository>();
    builder.Services.AddScoped<IAuthService, EfAuthService>();
    builder.Services.AddScoped<IBillingService, EfBillingService>();
    builder.Services.AddScoped<AdminJournal>();
    builder.Services.AddScoped<PracticalAssessments>();
    builder.Services.AddScoped<JobRoles>();
    builder.Services.AddScoped<TrainingCampaigns>();
    builder.Services.AddScoped<AutomaticReminders>();
    builder.Services.AddHostedService<ReminderScheduler>();
}
builder.Services.AddScoped<WorkerImports>();
builder.Services.AddScoped<IEmailNotificationService, SmtpEmailNotificationService>();
builder.Services.Configure<StripePaymentOptions>(builder.Configuration.GetSection(StripePaymentOptions.SectionName));
builder.Services.Configure<BillingOptions>(builder.Configuration.GetSection(BillingOptions.SectionName));
builder.Services.AddHttpClient();
builder.Services.AddDataProtection();
builder.Services.AddSingleton<AuthPanelGate>();
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddFixedWindowLimiter("demo-intake", limits =>
    {
        limits.Window = TimeSpan.FromMinutes(1);
        limits.PermitLimit = 60;
    });
});
builder.Services.Configure<JsonOptions>(options =>
{
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter());
});

var app = builder.Build();

if (!useInMemoryServices && (autoCreateDatabase || applyDatabaseMigrations))
{
    using var scope = app.Services.CreateScope();
    Console.WriteLine($"Database startup: provider={databaseProvider}; source={connectionStringSource}; rawLength={rawConnectionString?.Length ?? 0}; normalizedLength={connectionString?.Length ?? 0}; startsWithServer={connectionString?.StartsWith("Server=", StringComparison.OrdinalIgnoreCase) ?? false}");
    try
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<TrainingDbContext>();
        if (applyDatabaseMigrations)
        {
            dbContext.Database.Migrate();
        }
        else
        {
            dbContext.Database.EnsureCreated();
        }

        EnsureCompatibilityColumns(dbContext, databaseProvider);
    }
    catch (Exception exception)
    {
        Console.WriteLine($"Database startup failed: {exception.GetType().Name}: {exception.Message}");
        throw;
    }
}

if (!useInMemoryServices)
{
    using var scope = app.Services.CreateScope();
    try
    {
        var dbContext = scope.ServiceProvider.GetRequiredService<TrainingDbContext>();
        DemoAccountSeeder.EnsureDemoAccount(dbContext, app.Configuration);
    }
    catch (Exception exception)
    {
        Console.WriteLine($"Demo account seed skipped: {exception.GetType().Name}: {exception.Message}");
    }
}

app.UseCors(frontendCorsPolicy);
app.UseRateLimiter();
app.UseDefaultFiles();
var staticFileContentTypeProvider = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
staticFileContentTypeProvider.Mappings[".br"] = "application/octet-stream";
staticFileContentTypeProvider.Mappings[".data"] = "application/octet-stream";
app.UseStaticFiles(new StaticFileOptions
{
    ContentTypeProvider = staticFileContentTypeProvider,
    OnPrepareResponse = context =>
    {
        var response = context.Context.Response;
        var fileName = context.File.Name;

        if (fileName.EndsWith(".br", StringComparison.OrdinalIgnoreCase))
        {
            response.Headers["Content-Encoding"] = "br";
            response.Headers["Vary"] = "Accept-Encoding";

            if (fileName.EndsWith(".wasm.br", StringComparison.OrdinalIgnoreCase))
            {
                response.ContentType = "application/wasm";
            }
            else if (fileName.EndsWith(".js.br", StringComparison.OrdinalIgnoreCase))
            {
                response.ContentType = "application/javascript";
            }
            else if (fileName.EndsWith(".data.br", StringComparison.OrdinalIgnoreCase))
            {
                response.ContentType = "application/octet-stream";
            }
        }

        var requestPath = context.Context.Request.Path.Value ?? string.Empty;
        if (context.Context.Request.Path.StartsWithSegments("/unity")
            && requestPath.Contains("/Build/", StringComparison.OrdinalIgnoreCase))
        {
            response.Headers["Cache-Control"] = "public,max-age=31536000,immutable";
        }
    }
});

app.MapGet("/", (IWebHostEnvironment environment) =>
{
    var indexPath = Path.Combine(environment.WebRootPath ?? environment.ContentRootPath, "index.html");
    return Results.File(indexPath, "text/html");
});

app.MapGet("/api", () => Results.Ok(new
{
    name = "VR Academy Training API",
    tenancy = "Company-scoped data is resolved from the Bearer token.",
    endpoints = new[]
    {
        "GET /api/health",
        "POST /api/auth/panel",
        "POST /api/auth/register",
        "POST /api/auth/login",
        "GET /api/auth/google/start",
        "GET /api/auth/google/callback",
        "GET /api/auth/me",
        "POST /api/auth/change-password",
        "POST /api/demo-requests",
        "GET /api/system/demo-requests",
        "GET /api/system/companies",
        "POST /api/system/companies",
        "GET /api/system/companies/{companyId}/users",
        "GET /api/system/companies/{companyId}/workers",
        "PATCH /api/system/companies/{companyId}/subscription",
        "DELETE /api/system/companies/{companyId}",
        "GET /api/users",
        "POST /api/users",
        "PATCH /api/users/{userId}/role",
        "PATCH /api/system/users/{userId}/role",
        "POST /api/users/reset-password",
        "POST /api/invitations",
        "GET /api/companies",
        "GET /api/dashboard/summary",
        "GET /api/scenarios",
        "GET /api/courses",
        "GET /api/workers",
        "POST /api/workers",
        "POST /api/enrollments",
        "GET /api/billing/summary",
        "POST /api/billing/checkout",
        "POST /api/billing/webhook",
        "GET /api/enrollments",
        "POST /api/enrollments/reset",
        "POST /api/enrollments/{enrollmentId}/complete",
        "GET /api/certificates",
        "GET /api/certificates/verify/{certificateNumber}",
        "GET /api/workers/{workerId}/certificates",
        "GET /api/certificates/{certificateId}",
        "POST /api/notifications/reminders",
        "GET /api/worker-portal/me",
        "GET /api/passports/{workerId}",
        "GET /api/competencies",
        "GET /api/workers/import/template",
        "POST /api/workers/import/preview",
        "POST /api/workers/import",
        "GET /api/campaigns",
        "POST /api/campaigns/preview",
        "POST /api/campaigns",
        "POST /api/job-roles",
        "DELETE /api/job-roles/{id}?revision={revision}",
        "PUT /api/worker-positions",
        "POST /api/competencies/assign",
        "POST /api/competencies/export",
        "POST /api/passports/{workerId}/practical",
        "GET /api/practical/tasks",
        "POST /api/practical/{id}/complete",
        "POST /api/practical/{id}/cancel",
        "POST /api/worker-portal/enrollments/{enrollmentId}/practice",
        "POST /api/worker-portal/enrollments/{enrollmentId}/start",
        "GET /api/enrollments/{enrollmentId}/attempts",
        "GET /api/enrollments/topic-results",
        "GET /api/admin/activities",
        "POST /api/worker-portal/enrollments/{enrollmentId}/heights-test",
        "POST /api/worker-portal/enrollments/{enrollmentId}/field-test/{courseCode}",
        "POST /api/exams/{examId}/result"
    }
}));

app.MapGet("/api/health", () => Results.Ok(new
{
    status = "ok",
    timestampUtc = DateTimeOffset.UtcNow
}));

app.MapGet("/api/diagnostics/database", (IServiceProvider serviceProvider) =>
{
    try
    {
        if (useInMemoryServices)
        {
            return Results.Ok(new
            {
                status = "ok",
                provider = databaseProvider,
                source = "InMemory",
                canConnect = true,
                pendingMigrations = 0
            });
        }

        using var diagnosticScope = serviceProvider.CreateScope();
        var dbContext = diagnosticScope.ServiceProvider.GetRequiredService<TrainingDbContext>();
        var canConnect = dbContext.Database.CanConnect();
        return Results.Ok(new
        {
            status = canConnect ? "ok" : "unavailable",
            provider = databaseProvider,
            source = connectionStringSource,
            canConnect,
            pendingMigrations = dbContext.Database.GetPendingMigrations().Count()
        });
    }
    catch (Exception exception)
    {
        return Results.Json(new
        {
            status = "error",
            provider = databaseProvider,
            source = connectionStringSource,
            errorType = exception.GetType().Name,
            message = exception.Message
        }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

var requestDemoEnabled = app.Configuration.GetValue("Features:RequestDemo", false);
app.MapGet("/api/public/features", (HttpContext context) =>
{
    context.Response.Headers.CacheControl = "no-store";
    return Results.Ok(new { requestDemo = requestDemoEnabled });
});

app.MapPost("/api/demo-requests", async (CreateDemoRequest request, HttpContext context, CancellationToken ct) =>
{
    var lead = request.ToEntity();
    if (lead is null) return Results.BadRequest(new ProblemResponse("Invalid demo request."));
    var db = context.RequestServices.GetService<TrainingDbContext>();
    if (db is null) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    db.DemoRequests.Add(lead);
    await db.SaveChangesAsync(ct);
    return Results.NoContent();
}).RequireRateLimiting("demo-intake")
  .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(8192));

app.MapPost("/api/auth/panel", (AuthPanelEntry entry, AuthPanelGate gate, HttpContext context) =>
{
    if (!requestDemoEnabled) return Results.NotFound();
    if (!AuthPanelGate.IsMarker(entry.Email)) return Results.BadRequest();
    gate.Open(context);
    return Results.NoContent();
});

var gatedAuth = app.MapGroup("/api/auth").AddEndpointFilter(async (invocation, next) =>
{
    var context = invocation.HttpContext;
    if (requestDemoEnabled && !context.RequestServices.GetRequiredService<AuthPanelGate>().IsOpen(context.Request))
        return Results.Json(new ProblemResponse("Open the sign-in panel from Request Demo."), statusCode: 403);
    return await next(invocation);
});

gatedAuth.MapPost("/register", (RegisterUserRequest request, IAuthService authService) =>
{
    var result = authService.Register(request);
    return result.Match(
        auth => Results.Created($"/api/users/{auth.User.Id}", auth),
        error => error == PublicRegistration.InvitationRequired
            ? Results.Json(new { code = error, message = "A valid company invitation is required." }, statusCode: 403)
            : error == PublicRegistration.CompanyNotFound
            ? Results.Json(new { code = error, message = "A registered company is required. You can request a demo on its behalf." }, statusCode: 422)
            : Results.BadRequest(new ProblemResponse(error)));
});

gatedAuth.MapPost("/login", (LoginRequest request, IAuthService authService) =>
{
    var result = authService.Login(request);
    return result.Match(
        auth => Results.Ok(auth),
        error => Results.BadRequest(new ProblemResponse(error)));
});

gatedAuth.MapGet("/google/start", (
    HttpRequest request,
    HttpResponse response,
    IConfiguration configuration,
    IAuthService authService,
    string? mode,
    string? companyName,
    string? returnUrl) =>
{
    var normalizedMode = string.Equals(mode, "register", StringComparison.OrdinalIgnoreCase) ? "register" : "login";
    Guid? registrationCompanyId = null;
    if (normalizedMode == "register")
    {
        if (!PublicRegistration.ValidName(companyName)) return RedirectToLoginWithError(PublicRegistration.InvalidCompany);
        registrationCompanyId = authService.FindRegistrationCompanyId(companyName!);
        if (registrationCompanyId is null)
            return Results.Redirect("/login.html?demo=company#company=" + Uri.EscapeDataString(companyName!.Trim()));
    }
    var googleClientId = GetGoogleClientId(configuration);
    if (string.IsNullOrWhiteSpace(googleClientId))
    {
        return RedirectToLoginWithError("Google login nije konfigurisan.");
    }

    var nonce = CreateBase64Url(RandomNumberGenerator.GetBytes(32));
    var state = EncodeGoogleOAuthState(new GoogleOAuthState(
        nonce,
        normalizedMode,
        NormalizeLocalReturnUrl(returnUrl),
        registrationCompanyId));
    response.Cookies.Append(GoogleOAuthStateCookieName, state, new CookieOptions
    {
        HttpOnly = true,
        IsEssential = true,
        SameSite = SameSiteMode.Lax,
        Secure = request.IsHttps,
        Expires = DateTimeOffset.UtcNow.AddMinutes(10)
    });

    var authorizationUrl = "https://accounts.google.com/o/oauth2/v2/auth" + BuildQueryString(new Dictionary<string, string?>
    {
        ["client_id"] = googleClientId,
        ["redirect_uri"] = GetGoogleCallbackUrl(request),
        ["response_type"] = "code",
        ["scope"] = "openid email profile",
        ["state"] = state,
        ["prompt"] = "select_account"
    });

    return Results.Redirect(authorizationUrl);
});

gatedAuth.MapGet("/google/callback", async (
    HttpRequest request,
    HttpResponse response,
    IConfiguration configuration,
    IHttpClientFactory httpClientFactory,
    IAuthService authService,
    string? code,
    string? state,
    string? error) =>
{
    if (!string.IsNullOrWhiteSpace(error))
    {
        return RedirectToLoginWithError($"Google prijava nije uspela: {error}");
    }

    if (string.IsNullOrWhiteSpace(code) || string.IsNullOrWhiteSpace(state))
    {
        return RedirectToLoginWithError("Google nije vratio kompletan odgovor.");
    }

    if (!TryDecodeGoogleOAuthState(state, out var oauthState) ||
        !request.Cookies.TryGetValue(GoogleOAuthStateCookieName, out var expectedState) ||
        !string.Equals(state, expectedState, StringComparison.Ordinal))
    {
        return RedirectToLoginWithError("Google prijava je istekla. Pokusajte ponovo.");
    }

    response.Cookies.Delete(GoogleOAuthStateCookieName);

    var googleClientId = GetGoogleClientId(configuration);
    var googleClientSecret = GetGoogleClientSecret(configuration);
    if (string.IsNullOrWhiteSpace(googleClientId) || string.IsNullOrWhiteSpace(googleClientSecret))
    {
        return RedirectToLoginWithError("Google login nije konfigurisan.");
    }

    var httpClient = httpClientFactory.CreateClient();
    var tokenResponse = await httpClient.PostAsync("https://oauth2.googleapis.com/token", new FormUrlEncodedContent(new Dictionary<string, string>
    {
        ["client_id"] = googleClientId,
        ["client_secret"] = googleClientSecret,
        ["code"] = code,
        ["grant_type"] = "authorization_code",
        ["redirect_uri"] = GetGoogleCallbackUrl(request)
    }));

    if (!tokenResponse.IsSuccessStatusCode)
    {
        return RedirectToLoginWithError("Google token nije dobijen.");
    }

    await using var tokenStream = await tokenResponse.Content.ReadAsStreamAsync();
    using var tokenJson = await JsonDocument.ParseAsync(tokenStream);
    var accessToken = GetJsonString(tokenJson.RootElement, "access_token");
    if (string.IsNullOrWhiteSpace(accessToken))
    {
        return RedirectToLoginWithError("Google nije vratio access token.");
    }

    using var userInfoRequest = new HttpRequestMessage(HttpMethod.Get, "https://openidconnect.googleapis.com/v1/userinfo");
    userInfoRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
    var userInfoResponse = await httpClient.SendAsync(userInfoRequest);
    if (!userInfoResponse.IsSuccessStatusCode)
    {
        return RedirectToLoginWithError("Google profil nije procitan.");
    }

    await using var userInfoStream = await userInfoResponse.Content.ReadAsStreamAsync();
    using var userInfoJson = await JsonDocument.ParseAsync(userInfoStream);
    var googleProfile = ReadGoogleProfile(userInfoJson.RootElement);
    if (googleProfile is null)
    {
        return RedirectToLoginWithError("Google nalog nije vratio validan email.");
    }

    var authResult = authService.LoginWithExternalProvider(new ExternalLoginRequest(
        googleProfile.Email,
        googleProfile.FirstName,
        googleProfile.LastName,
        AllowRegistration: oauthState.Mode == "register",
        RegistrationCompanyId: oauthState.RegistrationCompanyId));

    return authResult.Match(
        auth => Results.Content(BuildGoogleAuthSuccessHtml(auth), "text/html", Encoding.UTF8),
        authError => authError == PublicRegistration.CompanyNotFound
            ? Results.Redirect("/login.html?demo=company") : RedirectToLoginWithError(authError));
});

app.MapGet("/api/auth/me", (HttpRequest request, IAuthService authService) =>
{
    var token = GetBearerToken(request);
    if (string.IsNullOrWhiteSpace(token))
    {
        return Results.Unauthorized();
    }

    var result = authService.GetCurrentUser(token);
    return result.Match(
        user => Results.Ok(user),
        _ => Results.Unauthorized());
});

app.MapPost("/api/auth/change-password", (ChangePasswordRequest request, HttpRequest httpRequest, IAuthService authService) =>
{
    var token = GetBearerToken(httpRequest);
    if (string.IsNullOrWhiteSpace(token))
    {
        return Results.Unauthorized();
    }

    var result = authService.ChangePassword(token, request);
    return result.Match(
        auth => Results.Ok(auth),
        error => Results.BadRequest(new ProblemResponse(error)));
});

app.MapGet("/api/system/demo-requests", async (HttpContext context, IAuthService authService, int? page, CancellationToken ct) =>
{
    context.Response.Headers.CacheControl = "no-store";
    var current = ResolveCurrentUser(context.Request, authService);
    if (current.Value is null) return Results.Unauthorized();
    if (!IsSystemAdministrator(current.Value)) return Results.StatusCode(StatusCodes.Status403Forbidden);
    const int pageSize = 25;
    var number = page ?? 1;
    if (number < 1 || number > int.MaxValue / pageSize) return Results.BadRequest();
    var db = context.RequestServices.GetService<TrainingDbContext>();
    if (db is null) return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    var rows = await db.DemoRequests.AsNoTracking()
        .OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id)
        .Skip((number - 1) * pageSize).Take(pageSize + 1)
        .Select(r => new { r.CreatedAtUtc, r.FirstName, r.LastName, r.Email, r.Industry, r.Company })
        .ToListAsync(ct);
    return Results.Ok(new { items = rows.Take(pageSize), hasMore = rows.Count > pageSize });
});

RouteGroupBuilder AdminChanges(string? action) => app.MapGroup("").AddEndpointFilter(async (context, next) =>
{
    var http = context.HttpContext;
    var actor = ResolveCurrentUser(http.Request, http.RequestServices.GetRequiredService<IAuthService>()).Value;
    if (actor is null) return Results.Unauthorized();
    if (!IsCompanyAdministrator(actor)) return Results.StatusCode(403);
    http.Items[typeof(UserProfileResponse)] = actor;
    http.Response.Headers.CacheControl = "private, no-store";
    var result = await next(context);
    if (action != null && result is IStatusCodeHttpResult { StatusCode: >= 200 and < 300 })
    {
        var journal = http.RequestServices.GetRequiredService<AdminJournal>();
        journal.Append(AdminJournal.Entry(actor, action, (result as IValueHttpResult)?.Value, http.Request));
    }
    return result;
});

static Guid AdminCompany(HttpContext http) => ((UserProfileResponse)http.Items[typeof(UserProfileResponse)]!).CompanyId;

var adminQueries = AdminChanges(null);
adminQueries.MapGet("/api/workers/import/template", () => WorkerImports.Template());
adminQueries.MapPost("/api/workers/import/preview", (HttpContext http, WorkerImports imports) =>
    imports.Read(http.Request, AdminCompany(http), false));
AdminChanges("workersImported").MapPost("/api/workers/import", (HttpContext http, WorkerImports imports) =>
    imports.Read(http.Request, AdminCompany(http), true));
adminQueries.MapGet("/api/campaigns", (HttpContext http, TrainingCampaigns campaigns, IAuthService auth,
    ITrainingRepository repository, JobRoles jobs) =>
{
    var company = AdminCompany(http);
    EnsureWorkersForUserAccounts(company, auth, repository);
    return campaigns.List(company, jobs, auth);
});
adminQueries.MapPost("/api/campaigns/preview", (HttpContext http, CampaignRequest input, TrainingCampaigns campaigns) =>
    campaigns.Preview((UserProfileResponse)http.Items[typeof(UserProfileResponse)]!, input));
AdminChanges("campaignCreated").MapPost("/api/campaigns", (HttpContext http, CampaignRequest input, TrainingCampaigns campaigns) =>
    campaigns.Launch((UserProfileResponse)http.Items[typeof(UserProfileResponse)]!, input));

app.MapGet("/api/competencies", (HttpRequest request, IAuthService auth, ITrainingRepository repository, JobRoles roles) =>
{
    request.HttpContext.Response.Headers.CacheControl = "private, no-store";
    var actor = ResolveCurrentUser(request, auth).Value;
    if (actor == null) return Results.Unauthorized();
    if (!IsCompanyAdministrator(actor)) return Results.StatusCode(403);
    EnsureWorkersForUserAccounts(actor.CompanyId, auth, repository);
    return Results.Ok(roles.Report(actor.CompanyId));
});
app.MapPost("/api/competencies/export", (HttpRequest request, CompetencyExport input, IAuthService auth, JobRoles roles) =>
{
    request.HttpContext.Response.Headers.CacheControl = "private, no-store";
    var actor = ResolveCurrentUser(request, auth).Value;
    if (actor == null) return Results.Unauthorized();
    if (!IsCompanyAdministrator(actor)) return Results.StatusCode(403);
    return CompetencyWorkbook.Create(roles.Report(actor.CompanyId), input);
});
AdminChanges("jobRoleSaved").MapPost("/api/job-roles", (HttpContext http, SaveJobRole input, JobRoles roles) =>
    roles.Save(AdminCompany(http), input));
AdminChanges("jobRoleRemoved").MapDelete("/api/job-roles/{id:guid}", (HttpContext http, Guid id, Guid revision, JobRoles roles) =>
    roles.Remove(AdminCompany(http), id, revision));
AdminChanges("positionsUpdated").MapPut("/api/worker-positions", (HttpContext http, SetPositions input, JobRoles roles) =>
    roles.Place(AdminCompany(http), input));
AdminChanges("assigned").MapPost("/api/competencies/assign", (HttpContext http, AssignMissing input, JobRoles roles) =>
    roles.Assign(AdminCompany(http), input));

app.MapGet("/api/admin/activities", (HttpRequest request, IAuthService auth, AdminJournal journal, int? page) =>
{
    var actor = ResolveCurrentUser(request, auth).Value;
    if (actor is null) return Results.Unauthorized();
    if (!IsCompanyAdministrator(actor)) return Results.StatusCode(403);
    if (page is < 1 or > 100000) return Results.BadRequest();
    request.HttpContext.Response.Headers.CacheControl = "no-store";
    var items = journal.Page(IsSystemAdministrator(actor) ? null : actor.CompanyId, page ?? 1);
    return Results.Ok(new { items = items.Take(25), hasMore = items.Count > 25 });
});

app.MapGet("/api/enrollments/topic-results", (HttpRequest request, IAuthService auth, ITrainingRepository repository) =>
{
    var actor = ResolveCurrentUser(request, auth).Value;
    if (actor is null) return Results.Unauthorized();
    if (!IsCompanyAdministrator(actor)) return Results.StatusCode(403);
    request.HttpContext.Response.Headers.CacheControl = "no-store";
    return Results.Ok(repository.GetTopicResults(actor.CompanyId));
});

app.MapGet("/api/enrollments/{enrollmentId:guid}/attempts", (Guid enrollmentId, HttpRequest request, IAuthService auth, ITrainingRepository repository) =>
{
    var actor = ResolveCurrentUser(request, auth).Value;
    if (actor is null) return Results.Unauthorized();
    Guid? workerId = null;
    if (!IsCompanyAdministrator(actor))
    {
        workerId = repository.GetWorkerByEmail(actor.CompanyId, actor.Email)?.Id;
        if (!IsWorkerUser(actor) || workerId is null) return Results.StatusCode(403);
    }
    request.HttpContext.Response.Headers.CacheControl = "no-store";
    return Results.Ok(repository.GetAttempts(actor.CompanyId, enrollmentId, workerId));
});

app.MapGet("/api/system/companies", (HttpRequest request, IAuthService authService) =>
{
    var currentUser = ResolveCurrentUser(request, authService);
    return currentUser.Match(
        user => IsSystemAdministrator(user)
            ? Results.Ok(authService.GetCompanies())
            : Results.Forbid(),
        _ => Results.Unauthorized());
});

AdminChanges("companyCreated").MapPost("/api/system/companies", (CreateCompanyRequest request, HttpRequest httpRequest, IAuthService authService) =>
{
    var currentUser = ResolveCurrentUser(httpRequest, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsSystemAdministrator(user))
            {
                return Results.Forbid();
            }

            var result = authService.CreateCompany(request);
            return result.Match(
                company => Results.Created($"/api/system/companies/{company.Id}", company),
                error => Results.BadRequest(new ProblemResponse(error)));
        },
        _ => Results.Unauthorized());
});

app.MapGet("/api/system/companies/{companyId:guid}/users", (
    Guid companyId,
    HttpRequest httpRequest,
    IAuthService authService) =>
{
    var currentUser = ResolveCurrentUser(httpRequest, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsSystemAdministrator(user))
            {
                return Results.Forbid();
            }

            return authService.GetCompany(companyId).Match(
                _ => Results.Ok(authService.GetUsersForCompany(companyId)),
                error => Results.BadRequest(new ProblemResponse(error)));
        },
        _ => Results.Unauthorized());
});

app.MapGet("/api/system/companies/{companyId:guid}/workers", (
    Guid companyId,
    HttpRequest httpRequest,
    IAuthService authService,
    ITrainingRepository repository) =>
{
    var currentUser = ResolveCurrentUser(httpRequest, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsSystemAdministrator(user))
            {
                return Results.Forbid();
            }

            return authService.GetCompany(companyId).Match(
                _ =>
                {
                    EnsureWorkersForUserAccounts(companyId, authService, repository);
                    return Results.Ok(repository.GetWorkers(companyId));
                },
                error => Results.BadRequest(new ProblemResponse(error)));
        },
        _ => Results.Unauthorized());
});

AdminChanges("subscriptionChanged").MapPatch("/api/system/companies/{companyId:guid}/subscription", (
    Guid companyId,
    UpdateCompanySubscriptionRequest request,
    HttpRequest httpRequest,
    IAuthService authService) =>
{
    var currentUser = ResolveCurrentUser(httpRequest, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsSystemAdministrator(user))
            {
                return Results.Forbid();
            }

            var result = authService.UpdateCompanySubscription(companyId, request);
            return result.Match(
                company => Results.Ok(company),
                error => Results.BadRequest(new ProblemResponse(error)));
        },
        _ => Results.Unauthorized());
});

AdminChanges("companyDeleted").MapDelete("/api/system/companies/{companyId:guid}", (
    Guid companyId,
    HttpRequest httpRequest,
    IAuthService authService) =>
{
    var currentUser = ResolveCurrentUser(httpRequest, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsSystemAdministrator(user))
            {
                return Results.Forbid();
            }

            if (user.CompanyId == companyId)
            {
                return Results.BadRequest(new ProblemResponse("Ne mozete obrisati kompaniju u kojoj je vas administratorski nalog."));
            }

            var result = authService.DeleteCompany(companyId);
            return result.Match(
                _ => Results.NoContent(),
                error => Results.BadRequest(new ProblemResponse(error)));
        },
        _ => Results.Unauthorized());
});

app.MapGet("/api/users", (HttpRequest request, IAuthService authService) =>
{
    var currentUser = ResolveCurrentUser(request, authService);
    return currentUser.Match(
        user => IsCompanyAdministrator(user)
            ? Results.Ok(authService.GetUsersForCompany(user.CompanyId))
            : Results.Forbid(),
        _ => Results.Unauthorized());
});

AdminChanges("userCreated").MapPost("/api/users", (CreateCompanyUserRequest request, HttpRequest httpRequest, IAuthService authService) =>
{
    var currentUser = ResolveCurrentUser(httpRequest, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsCompanyAdministrator(user))
            {
                return Results.Forbid();
            }

            var result = authService.CreateCompanyUser(user.CompanyId, request);
            return result.Match(
                createdUser => Results.Created($"/api/users/{createdUser.Id}", createdUser),
                error => Results.BadRequest(new ProblemResponse(error)));
        },
        _ => Results.Unauthorized());
});

AdminChanges("roleChanged").MapPatch("/api/users/{userId:guid}/role", (
    Guid userId,
    UpdateUserRoleRequest request,
    HttpRequest httpRequest,
    IAuthService authService) =>
{
    var currentUser = ResolveCurrentUser(httpRequest, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsCompanyAdministrator(user))
            {
                return Results.Forbid();
            }

            if (user.Id == userId)
            {
                return Results.BadRequest(new ProblemResponse("Ne mozete promeniti sopstveni status."));
            }

            var result = authService.UpdateUserRole(user.CompanyId, userId, request);
            return result.Match(
                updatedUser => Results.Ok(updatedUser),
                error => Results.BadRequest(new ProblemResponse(error)));
        },
        _ => Results.Unauthorized());
});

AdminChanges("roleChanged").MapPatch("/api/system/users/{userId:guid}/role", (
    Guid userId,
    UpdateUserRoleRequest request,
    HttpRequest httpRequest,
    IAuthService authService) =>
{
    var currentUser = ResolveCurrentUser(httpRequest, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsSystemAdministrator(user))
            {
                return Results.Forbid();
            }

            if (user.Id == userId)
            {
                return Results.BadRequest(new ProblemResponse("Ne mozete promeniti sopstveni status."));
            }

            var result = authService.UpdateUserRole(null, userId, request);
            return result.Match(
                updatedUser => Results.Ok(updatedUser),
                error => Results.BadRequest(new ProblemResponse(error)));
        },
        _ => Results.Unauthorized());
});

AdminChanges("passwordReset").MapPost("/api/users/reset-password", (ResetPasswordRequest request, HttpRequest httpRequest, IAuthService authService) =>
{
    var currentUser = ResolveCurrentUser(httpRequest, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsCompanyAdministrator(user))
            {
                return Results.Forbid();
            }

            Guid? companyScope = IsSystemAdministrator(user) ? null : user.CompanyId;
            var result = authService.ResetPassword(companyScope, request);
            return result.Match(
                updatedUser => Results.Ok(updatedUser),
                error => Results.BadRequest(new ProblemResponse(error)));
        },
        _ => Results.Unauthorized());
});

AdminChanges("invited").MapPost("/api/invitations", (
    InviteUserRequest request,
    HttpRequest httpRequest,
    IAuthService authService,
    ITrainingRepository repository) =>
{
    var currentUser = ResolveCurrentUser(httpRequest, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsCompanyAdministrator(user))
            {
                return Results.Forbid();
            }

            if (repository.GetWorkerByEmail(user.CompanyId, request.Email) is null &&
                !string.IsNullOrWhiteSpace(request.EmployeeNumber))
            {
                var workerResult = repository.CreateWorker(user.CompanyId, new CreateWorkerRequest(
                    request.FirstName,
                    request.LastName,
                    request.Email,
                    request.EmployeeNumber,
                    string.IsNullOrWhiteSpace(request.Department) ? "-" : request.Department));

                if (!workerResult.IsSuccess)
                {
                    return Results.BadRequest(new ProblemResponse(workerResult.Error ?? "Radnik nije kreiran."));
                }
            }

            var result = authService.InviteCompanyUser(user.CompanyId, request, GetApplicationBaseUrl(httpRequest));
            return result.Match(
                invitation => Results.Created($"/api/users/{invitation.User.Id}", invitation),
                error => Results.BadRequest(new ProblemResponse(error)));
        },
        _ => Results.Unauthorized());
});

app.MapGet("/api/companies", (HttpRequest request, IAuthService authService) =>
{
    var currentUser = ResolveCurrentUser(request, authService);
    return currentUser.Match(
        user => IsCompanyAdministrator(user)
            ? authService.GetCompany(user.CompanyId).Match(
                company => Results.Ok(new[] { company }),
                error => Results.BadRequest(new ProblemResponse(error)))
            : Results.Forbid(),
        _ => Results.Unauthorized());
});

app.MapGet("/api/dashboard/summary", (HttpRequest request, IAuthService authService, ITrainingRepository repository) =>
{
    var currentUser = ResolveCurrentUser(request, authService);
    return currentUser.Match(
        user => IsCompanyAdministrator(user)
            ? Results.Ok(repository.GetDashboardSummary(user.CompanyId))
            : Results.Forbid(),
        _ => Results.Unauthorized());
});

app.MapGet("/api/scenarios", (ITrainingRepository repository) =>
{
    return Results.Ok(repository.GetScenarios());
});

app.MapGet("/api/courses", (ITrainingRepository repository) =>
{
    return Results.Ok(repository.GetCourses());
});

app.MapGet("/api/workers", (HttpRequest request, IAuthService authService, ITrainingRepository repository) =>
{
    var currentUser = ResolveCurrentUser(request, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsCompanyAdministrator(user))
            {
                return Results.Forbid();
            }

            EnsureWorkersForUserAccounts(user.CompanyId, authService, repository);
            return Results.Ok(repository.GetWorkers(user.CompanyId));
        },
        _ => Results.Unauthorized());
});

AdminChanges("workerCreated").MapPost("/api/workers", (CreateWorkerRequest request, HttpRequest httpRequest, IAuthService authService, ITrainingRepository repository) =>
{
    if (string.IsNullOrWhiteSpace(request.FirstName) || string.IsNullOrWhiteSpace(request.LastName))
    {
        return Results.BadRequest(new ProblemResponse("Ime i prezime radnika su obavezni."));
    }

    if (string.IsNullOrWhiteSpace(request.EmployeeNumber))
    {
        return Results.BadRequest(new ProblemResponse("Broj zaposlenog je obavezan."));
    }

    if (!string.IsNullOrWhiteSpace(request.Email) && !request.Email.Contains('@'))
    {
        return Results.BadRequest(new ProblemResponse("Email radnika nije ispravan."));
    }

    var currentUser = ResolveCurrentUser(httpRequest, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsCompanyAdministrator(user))
            {
                return Results.Forbid();
            }

            var result = repository.CreateWorker(user.CompanyId, request);
            return result.Match(
                worker => Results.Created($"/api/workers/{worker.Id}", worker),
                error => Results.BadRequest(new ProblemResponse(error)));
        },
        _ => Results.Unauthorized());
});

AdminChanges("assigned").MapPost("/api/enrollments", (CreateEnrollmentRequest request, HttpRequest httpRequest, IAuthService authService, ITrainingRepository repository) =>
{
    var currentUser = ResolveCurrentUser(httpRequest, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsCompanyAdministrator(user))
            {
                return Results.Forbid();
            }

            var result = repository.CreateEnrollment(user.CompanyId, request);
            return result.Match(
                enrollment => Results.Created($"/api/enrollments/{enrollment.Id}", enrollment),
                error => Results.BadRequest(new ProblemResponse(error)));
        },
        _ => Results.Unauthorized());
});

app.MapGet("/api/enrollments", (HttpRequest request, IAuthService authService, ITrainingRepository repository) =>
{
    var currentUser = ResolveCurrentUser(request, authService);
    return currentUser.Match(
        user => IsCompanyAdministrator(user)
            ? Results.Ok(repository.GetEnrollments(user.CompanyId))
            : Results.Forbid(),
        _ => Results.Unauthorized());
});

AdminChanges("assignmentsReset").MapPost("/api/enrollments/reset", (HttpRequest request, IAuthService authService, ITrainingRepository repository) =>
{
    var currentUser = ResolveCurrentUser(request, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsCompanyAdministrator(user))
            {
                return Results.Forbid();
            }

            return Results.Ok(repository.ResetEnrollments(user.CompanyId));
        },
        _ => Results.Unauthorized());
});

app.MapGet("/api/billing/summary", (
    HttpRequest request,
    IAuthService authService,
    IBillingService billingService) =>
{
    var currentUser = ResolveCurrentUser(request, authService);
    return currentUser.Match(
        user => IsCompanyAdministrator(user)
            ? Results.Ok(billingService.GetSummary(user.CompanyId))
            : Results.Forbid(),
        _ => Results.Unauthorized());
});

AdminChanges("checkout").MapPost("/api/billing/checkout", async (
    HttpRequest request,
    IAuthService authService,
    IBillingService billingService,
    CancellationToken cancellationToken) =>
{
    var currentUser = ResolveCurrentUser(request, authService);
    if (!currentUser.IsSuccess || currentUser.Value is null)
    {
        return Results.Unauthorized();
    }

    if (!IsCompanyAdministrator(currentUser.Value))
    {
        return Results.Forbid();
    }

    var result = await billingService.CreateCheckoutAsync(
        currentUser.Value.CompanyId,
        currentUser.Value.Email,
        GetApplicationBaseUrl(request),
        cancellationToken);
    return result.Match<IResult>(
        checkout => Results.Ok(checkout),
        error => Results.BadRequest(new ProblemResponse(error)));
});

app.MapPost("/api/billing/webhook", async (
    HttpRequest request,
    IBillingService billingService,
    CancellationToken cancellationToken) =>
{
    using var reader = new StreamReader(request.Body);
    var payload = await reader.ReadToEndAsync(cancellationToken);
    var signature = request.Headers["Stripe-Signature"].ToString();
    var result = await billingService.ProcessWebhookAsync(payload, signature, cancellationToken);
    return result.Match<IResult>(
        _ => Results.Ok(),
        error => Results.BadRequest(new ProblemResponse(error)));
});

AdminChanges("manualResult").MapPost("/api/enrollments/{enrollmentId:guid}/complete", (
    Guid enrollmentId,
    CompleteTrainingRequest request,
    HttpRequest httpRequest,
    IAuthService authService,
    ITrainingRepository repository) =>
{
    if (request.Score < 0 || request.Score > 100)
    {
        return Results.BadRequest(new ProblemResponse("Rezultat mora biti izmedju 0 i 100."));
    }

    var currentUser = ResolveCurrentUser(httpRequest, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsCompanyAdministrator(user))
            {
                return Results.Forbid();
            }

            var result = repository.CompleteEnrollment(user.CompanyId, enrollmentId, request);
            return result.Match(
                completion => Results.Ok(completion),
                error => Results.BadRequest(new ProblemResponse(error)));
        },
        _ => Results.Unauthorized());
});

app.MapGet("/api/certificates", (HttpRequest request, IAuthService authService, ITrainingRepository repository) =>
{
    var currentUser = ResolveCurrentUser(request, authService);
    return currentUser.Match(
        user => IsCompanyAdministrator(user)
            ? Results.Ok(repository.GetCertificates(user.CompanyId))
            : Results.Forbid(),
        _ => Results.Unauthorized());
});

app.MapGet("/api/certificates/verify/{certificateNumber}", (string certificateNumber, ITrainingRepository repository) =>
{
    var certificate = repository.VerifyCertificate(certificateNumber);
    return certificate is null ? Results.NotFound() : Results.Ok(certificate);
});

app.MapGet("/api/workers/{workerId:guid}/certificates", (Guid workerId, HttpRequest request, IAuthService authService, ITrainingRepository repository) =>
{
    var currentUser = ResolveCurrentUser(request, authService);
    return currentUser.Match(
        user => IsCompanyAdministrator(user)
            ? Results.Ok(repository.GetCertificatesForWorker(user.CompanyId, workerId))
            : Results.Forbid(),
        _ => Results.Unauthorized());
});

app.MapGet("/api/certificates/{certificateId:guid}", (Guid certificateId, HttpRequest request, IAuthService authService, ITrainingRepository repository) =>
{
    var currentUser = ResolveCurrentUser(request, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsCompanyAdministrator(user))
            {
                return Results.Forbid();
            }

            var certificate = repository.GetCertificate(user.CompanyId, certificateId);
            return certificate is null ? Results.NotFound() : Results.Ok(certificate);
        },
        _ => Results.Unauthorized());
});

app.MapGet("/api/notifications/settings", async (HttpContext http, IAuthService auth, IConfiguration config, CancellationToken token) =>
{
    var user = ResolveCurrentUser(http.Request, auth).Value;
    if (user is null) return Results.Unauthorized();
    if (!IsCompanyAdministrator(user)) return Results.StatusCode(403);
    http.Response.Headers.CacheControl = "no-store";
    var db = http.RequestServices.GetService<TrainingDbContext>();
    if (db is null) return Results.Ok(new { configured = false, training = false, certificates = false, language = "en" });
    var company = await db.Companies.AsNoTracking().SingleAsync(c => c.Id == user.CompanyId, token);
    var today = DateOnly.FromDateTime(DateTime.UtcNow);
    var deliveries = await (from d in db.ReminderDeliveries
                            join w in db.Workers on d.WorkerId equals w.Id
                            where w.CompanyId == user.CompanyId && d.SendDate == today
                            group d by d.Status into statuses
                            select new { Status = statuses.Key, Count = statuses.Count() })
        .ToDictionaryAsync(row => row.Status, row => row.Count, token);
    return Results.Ok(new
    {
        configured = SmtpEmailNotificationService.IsConfigured(config),
        training = company.TrainingRemindersEnabled,
        certificates = company.CertificateRemindersEnabled,
        language = company.ReminderLanguage,
        sent = deliveries.GetValueOrDefault("Sent"),
        failed = deliveries.GetValueOrDefault("Failed"),
        pending = deliveries.GetValueOrDefault("Sending")
    });
});

AdminChanges("reminderSettings").MapPut("/api/notifications/settings", async (
    ReminderSettingsRequest settings, HttpRequest request, IAuthService auth, IConfiguration config, CancellationToken token) =>
{
    var user = ResolveCurrentUser(request, auth).Value;
    if (user is null || !IsCompanyAdministrator(user)) return Results.StatusCode(403);
    if (settings.Language is null || !ReminderText.Languages.ContainsKey(settings.Language))
        return Results.BadRequest();
    var db = request.HttpContext.RequestServices.GetService<TrainingDbContext>();
    if (db is null || ((settings.Training || settings.Certificates) && !SmtpEmailNotificationService.IsConfigured(config)))
        return Results.StatusCode(503);
    var company = await db.Companies.SingleAsync(c => c.Id == user.CompanyId, token);
    company.TrainingRemindersEnabled = settings.Training;
    company.CertificateRemindersEnabled = settings.Certificates;
    company.ReminderLanguage = settings.Language;
    await db.SaveChangesAsync(token);
    return Results.Ok(settings);
});

AdminChanges("reminder").MapPost("/api/notifications/reminders", (
    SendReminderRequest request,
    HttpRequest httpRequest,
    IAuthService authService,
    ITrainingRepository repository,
    IEmailNotificationService emailService) =>
{
    if (string.IsNullOrWhiteSpace(request.Subject) || string.IsNullOrWhiteSpace(request.Message))
    {
        return Results.BadRequest(new ProblemResponse("Naslov i poruka su obavezni."));
    }

    var currentUser = ResolveCurrentUser(httpRequest, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsCompanyAdministrator(user))
            {
                return Results.Forbid();
            }

            var worker = repository.GetWorker(user.CompanyId, request.WorkerId);
            if (worker is null)
            {
                return Results.NotFound();
            }

            var result = emailService.SendReminder(worker, request.Subject, request.Message);
            return result.Match(
                reminder => Results.Ok(reminder),
                error => Results.BadRequest(new ProblemResponse(error)));
        },
        _ => Results.Unauthorized());
});

app.MapGet("/api/practical/tasks", (Guid? workerId, HttpRequest request, IAuthService auth, PracticalAssessments practical) =>
{
    request.HttpContext.Response.Headers.CacheControl = "private, no-store";
    var actor = ResolveCurrentUser(request, auth).Value;
    if (actor is null) return Results.Unauthorized();
    return Results.Ok(practical.Tasks(actor, workerId).ToArray());
});

AdminChanges("practicalAssigned").MapPost("/api/passports/{workerId:guid}/practical", (Guid workerId, AssignPractical input,
    HttpRequest request, IAuthService auth, PracticalAssessments practical) =>
{
    var actor = ResolveCurrentUser(request, auth).Value;
    if (actor is null) return Results.Unauthorized();
    return IsCompanyAdministrator(actor) ? practical.Assign(actor, workerId, input) : Results.StatusCode(403);
});

app.MapPost("/api/practical/{id:guid}/complete", (Guid id, CompletePractical input,
    HttpRequest request, IAuthService auth, PracticalAssessments practical) =>
{
    var actor = ResolveCurrentUser(request, auth).Value;
    if (actor is null) return Results.Unauthorized();
    return practical.Close(actor, id, input);
});

AdminChanges("practicalCancelled").MapPost("/api/practical/{id:guid}/cancel", (Guid id, HttpRequest request, IAuthService auth, PracticalAssessments practical) =>
{
    var actor = ResolveCurrentUser(request, auth).Value;
    if (actor is null) return Results.Unauthorized();
    return IsCompanyAdministrator(actor) ? practical.Close(actor, id, null) : Results.StatusCode(403);
});

app.MapGet("/api/passports/{workerId:guid}", (Guid workerId, HttpRequest request,
    IAuthService authService, ITrainingRepository repository, PracticalAssessments practical) =>
{
    request.HttpContext.Response.Headers.CacheControl = "private, no-store";
    var actor = ResolveCurrentUser(request, authService).Value;
    if (actor is null) return Results.Unauthorized();
    var worker = IsCompanyAdministrator(actor)
        ? repository.GetWorker(actor.CompanyId, workerId)
        : IsWorkerUser(actor) ? repository.GetWorkerByEmail(actor.CompanyId, actor.Email) : null;
    if (worker is null || worker.Id != workerId) return Results.NotFound();

    // The QR is a locator only. Every scan must pass the same access checks.
    var link = $"{GetApplicationBaseUrl(request)}/passport.html#{worker.Id:D}";
    var qr = QRCoder.PngByteQRCodeHelper.GetQRCode(link, QRCoder.QRCodeGenerator.ECCLevel.M, 8);
    var now = DateTimeOffset.UtcNow;
    var latest = PracticalAssessments.Latest(repository.GetEnrollments(actor.CompanyId, workerId))
        .OrderByDescending(e => e.EnrolledAt).ToArray();
    var assignments = latest.Select(e => new { e.Id, e.CourseId, e.Status, e.DueAt, e.CompletedAt });
    var certificates = repository.GetCertificatesForWorker(actor.CompanyId, workerId)
        .OrderByDescending(c => c.IssuedAt)
        .Select(c => new {
            c.CourseId, c.CertificateNumber, c.IssuedAt, c.ValidUntil,
            Status = c.Status == CertificateStatus.Active && c.ValidUntil <= now
                ? CertificateStatus.Expired : c.Status
        });
    return Results.Ok(new {
        worker.FirstName, worker.LastName, worker.Department, actor.CompanyName,
        CheckedAt = now, QrPng = qr, Assignments = assignments, Certificates = certificates,
        Assessments = practical.History(actor, workerId, latest),
        Assessors = IsCompanyAdministrator(actor)
            ? practical.Candidates(worker).Select(u => new { u.Id, u.FirstName, u.LastName }) : null
    });
});

app.MapGet("/api/worker-portal/me", (HttpRequest request, IAuthService authService, ITrainingRepository repository) =>
{
    var currentUser = ResolveCurrentUser(request, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsWorkerUser(user))
            {
                return Results.Forbid();
            }

            var worker = repository.GetWorkerByEmail(user.CompanyId, user.Email);
            if (worker is null)
            {
                return Results.NotFound(new ProblemResponse("Radnik sa email adresom prijavljenog korisnika nije pronadjen."));
            }

            var courses = repository.GetCourses();
            var enrollments = repository.GetEnrollments(user.CompanyId, worker.Id);
            var certificates = repository.GetCertificatesForWorker(user.CompanyId, worker.Id);

            request.HttpContext.Response.Headers.CacheControl = "no-store";
            return Results.Ok(new WorkerPortalResponse(worker, courses, enrollments, certificates,
                repository.GetPracticePlans(user.CompanyId, worker.Id)));
        },
        _ => Results.Unauthorized());
});

app.MapPost("/api/worker-portal/enrollments/{enrollmentId:guid}/practice", (
    Guid enrollmentId, PracticeSubmission submission, HttpRequest request,
    IAuthService authService, ITrainingRepository repository) =>
{
    var actor = ResolveCurrentUser(request, authService).Value;
    if (actor is null) return Results.Unauthorized();
    if (!IsWorkerUser(actor)) return Results.StatusCode(403);
    var worker = repository.GetWorkerByEmail(actor.CompanyId, actor.Email);
    if (worker is null) return Results.NotFound();
    return repository.CompletePractice(actor.CompanyId, worker.Id, enrollmentId, submission).Match(
        plan => Results.Ok(plan),
        error => Results.BadRequest(new ProblemResponse(error)));
});

app.MapPost("/api/worker-portal/enrollments/{enrollmentId:guid}/start", (
    Guid enrollmentId,
    HttpRequest request,
    IAuthService authService,
    ITrainingRepository repository) =>
{
    var currentUser = ResolveCurrentUser(request, authService);
    return currentUser.Match(
        user =>
        {
            if (!IsWorkerUser(user))
            {
                return Results.Forbid();
            }

            var worker = repository.GetWorkerByEmail(user.CompanyId, user.Email);
            if (worker is null)
            {
                return Results.NotFound(new ProblemResponse("Radnik sa email adresom prijavljenog korisnika nije pronadjen."));
            }

            var result = repository.StartEnrollment(user.CompanyId, worker.Id, enrollmentId);
            return result.Match(
                enrollment => Results.Ok(enrollment),
                error => Results.BadRequest(new ProblemResponse(error)));
        },
        _ => Results.Unauthorized());
});

app.MapPost("/api/worker-portal/enrollments/{enrollmentId:guid}/heights-test", SubmitFieldTest);
app.MapPost("/api/worker-portal/enrollments/{enrollmentId:guid}/field-test/{courseCode}", SubmitFieldTest);

static IResult SubmitFieldTest(
    Guid enrollmentId, FieldTestSubmission submission, HttpRequest request,
    IAuthService authService, ITrainingRepository repository) =>
    ResolveCurrentUser(request, authService).Match(
        user =>
        {
            if (!IsWorkerUser(user)) return Results.StatusCode(StatusCodes.Status403Forbidden);
            var worker = repository.GetWorkerByEmail(user.CompanyId, user.Email);
            if (worker is null) return Results.NotFound();
            var courseCode = request.RouteValues["courseCode"] as string ?? UnityCourses.Heights;
            return repository.SubmitFieldTest(user.CompanyId, worker.Id, enrollmentId, courseCode, submission).Match(
                completion => Results.Ok(completion),
                error => Results.BadRequest(new ProblemResponse(error)));
        },
        _ => Results.Unauthorized());

// Only a trusted server may submit legacy exam results, never the browser using an ExamId alone.
app.MapPost("/api/exams/{examId}/result", (
    string examId, ExternalExamResultRequest request, HttpRequest http, IConfiguration config,
    ITrainingRepository repository) =>
{
    var expected = config["ExamResults:Key"];
    if (string.IsNullOrWhiteSpace(expected) || expected.Length < 32) return Results.StatusCode(503);
    var provided = http.Headers["X-Exam-Result-Key"].ToString();
    if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(expected), Encoding.UTF8.GetBytes(provided)))
        return Results.Unauthorized();
    var result = repository.CompleteExternalExam(examId, request);
    return result.Match(
        completion => Results.Ok(completion),
        error => Results.BadRequest(new ProblemResponse(error)));
});

app.Run();

static string? GetBearerToken(HttpRequest request)
{
    var authorization = request.Headers.Authorization.ToString();
    const string bearerPrefix = "Bearer ";

    if (authorization.StartsWith(bearerPrefix, StringComparison.OrdinalIgnoreCase))
    {
        return authorization[bearerPrefix.Length..].Trim();
    }

    return null;
}

static Result<UserProfileResponse> ResolveCurrentUser(HttpRequest request, IAuthService authService)
{
    var token = GetBearerToken(request);
    return string.IsNullOrWhiteSpace(token)
        ? Result<UserProfileResponse>.Failure("Token nije poslat.")
        : authService.GetCurrentUser(token);
}

static bool IsCompanyAdministrator(UserProfileResponse user)
{
    return user.Role is UserRole.SystemAdministrator or UserRole.CompanyAdministrator;
}

static bool IsSystemAdministrator(UserProfileResponse user)
{
    return user.Role == UserRole.SystemAdministrator;
}

static bool IsWorkerUser(UserProfileResponse user)
{
    return user.Role == UserRole.User;
}

static void EnsureWorkersForUserAccounts(Guid companyId, IAuthService authService, ITrainingRepository repository)
{
    var workersByEmail = repository.GetWorkers(companyId)
        .Where(worker => !string.IsNullOrWhiteSpace(worker.Email))
        .GroupBy(worker => worker.Email.Trim().ToLowerInvariant())
        .ToDictionary(group => group.Key, group => group.First());

    var users = authService.GetUsersForCompany(companyId)
        .Where(user => !string.IsNullOrWhiteSpace(user.Email))
        .ToList();

    foreach (var user in users)
    {
        var normalizedEmail = user.Email.Trim().ToLowerInvariant();
        if (workersByEmail.ContainsKey(normalizedEmail))
        {
            continue;
        }

        var result = repository.CreateWorker(companyId, new CreateWorkerRequest(
            user.FirstName,
            user.LastName,
            user.Email,
            UserWorkerProvisioner.CreateEmployeeNumber(user.Id),
            "-"));

        if (result.IsSuccess && result.Value is not null)
        {
            workersByEmail[normalizedEmail] = result.Value;
        }
    }
}

static void EnsureCompatibilityColumns(TrainingDbContext dbContext, string provider)
{
    if (IsPostgreSqlProvider(provider))
    {
        dbContext.Database.ExecuteSqlRaw("ALTER TABLE \"Enrollments\" ADD COLUMN IF NOT EXISTS \"DueAt\" timestamp with time zone NULL;");
        dbContext.Database.ExecuteSqlRaw("ALTER TABLE \"Enrollments\" ADD COLUMN IF NOT EXISTS \"ExamId\" character varying(80) NULL;");
        dbContext.Database.ExecuteSqlRaw("ALTER TABLE \"Companies\" ADD COLUMN IF NOT EXISTS \"SubscriptionLevel\" character varying(40) NOT NULL DEFAULT 'SmallBusiness';");
        return;
    }

    dbContext.Database.ExecuteSqlRaw("IF COL_LENGTH('Enrollments', 'DueAt') IS NULL ALTER TABLE [Enrollments] ADD [DueAt] datetimeoffset NULL;");
    dbContext.Database.ExecuteSqlRaw("IF COL_LENGTH('Enrollments', 'ExamId') IS NULL ALTER TABLE [Enrollments] ADD [ExamId] nvarchar(80) NULL;");
    dbContext.Database.ExecuteSqlRaw("IF COL_LENGTH('Companies', 'SubscriptionLevel') IS NULL ALTER TABLE [Companies] ADD [SubscriptionLevel] nvarchar(40) NOT NULL CONSTRAINT DF_Companies_SubscriptionLevel DEFAULT 'SmallBusiness';");
}

static string GetApplicationBaseUrl(HttpRequest request)
{
    var forwardedProto = request.Headers["X-Forwarded-Proto"].FirstOrDefault();
    var scheme = string.IsNullOrWhiteSpace(forwardedProto) ? request.Scheme : forwardedProto;
    var forwardedHost = request.Headers["X-Forwarded-Host"].FirstOrDefault();
    var host = string.IsNullOrWhiteSpace(forwardedHost) ? request.Host.Value : forwardedHost;
    return $"{scheme}://{host}";
}

static string GetGoogleCallbackUrl(HttpRequest request)
{
    return $"{GetApplicationBaseUrl(request)}/api/auth/google/callback";
}

static string? GetGoogleClientId(IConfiguration configuration)
{
    return configuration["Authentication:Google:ClientId"] ?? configuration["GoogleAuth:ClientId"];
}

static string? GetGoogleClientSecret(IConfiguration configuration)
{
    return configuration["Authentication:Google:ClientSecret"] ?? configuration["GoogleAuth:ClientSecret"];
}

static string BuildQueryString(IReadOnlyDictionary<string, string?> values)
{
    var query = values
        .Where(value => !string.IsNullOrWhiteSpace(value.Value))
        .Select(value => $"{Uri.EscapeDataString(value.Key)}={Uri.EscapeDataString(value.Value!)}");
    return $"?{string.Join("&", query)}";
}

static string NormalizeLocalReturnUrl(string? returnUrl)
{
    if (string.IsNullOrWhiteSpace(returnUrl))
    {
        return "login.html";
    }

    var trimmed = returnUrl.Trim();
    return Uri.TryCreate(trimmed, UriKind.Absolute, out _) || trimmed.StartsWith("//", StringComparison.Ordinal)
        ? "login.html"
        : trimmed;
}

static string EncodeGoogleOAuthState(GoogleOAuthState state)
{
    return CreateBase64Url(JsonSerializer.SerializeToUtf8Bytes(state));
}

static bool TryDecodeGoogleOAuthState(string value, out GoogleOAuthState state)
{
    state = new GoogleOAuthState(string.Empty, "login", "login.html");
    try
    {
        var bytes = DecodeBase64Url(value);
        var parsedState = JsonSerializer.Deserialize<GoogleOAuthState>(bytes);
        if (parsedState is null || string.IsNullOrWhiteSpace(parsedState.Nonce))
        {
            return false;
        }

        state = parsedState;
        return true;
    }
    catch
    {
        return false;
    }
}

static GoogleProfile? ReadGoogleProfile(JsonElement userInfo)
{
    var email = GetJsonString(userInfo, "email");
    var verifiedEmail = userInfo.TryGetProperty("email_verified", out var verifiedProperty) &&
        verifiedProperty.ValueKind == JsonValueKind.True;
    if (string.IsNullOrWhiteSpace(email) || !verifiedEmail)
    {
        return null;
    }

    var firstName = GetJsonString(userInfo, "given_name");
    var lastName = GetJsonString(userInfo, "family_name");
    if (string.IsNullOrWhiteSpace(firstName) || string.IsNullOrWhiteSpace(lastName))
    {
        var displayName = GetJsonString(userInfo, "name");
        var nameParts = (displayName ?? email.Split('@')[0])
            .Split(' ', 2, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        firstName = string.IsNullOrWhiteSpace(firstName) ? nameParts.FirstOrDefault() ?? "Google" : firstName;
        lastName = string.IsNullOrWhiteSpace(lastName)
            ? nameParts.Skip(1).FirstOrDefault() ?? "User"
            : lastName;
    }

    return new GoogleProfile(email, firstName, lastName);
}

static string? GetJsonString(JsonElement element, string propertyName)
{
    return element.TryGetProperty(propertyName, out var property) && property.ValueKind == JsonValueKind.String
        ? property.GetString()
        : null;
}

static IResult RedirectToLoginWithError(string message)
{
    return Results.Redirect($"/login.html?authError={Uri.EscapeDataString(message)}");
}

static string BuildGoogleAuthSuccessHtml(AuthResponse auth)
{
    var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
    options.Converters.Add(new JsonStringEnumConverter());
    var authJson = JsonSerializer.Serialize(auth, options);
    var role = auth.User.Role;
    var redirectUrl = role == UserRole.SystemAdministrator
        ? "system-admin.html"
        : role == UserRole.User
            ? "worker.html"
            : "platform.html";

    return $$"""
<!doctype html>
<html lang="en">
  <head>
    <meta charset="utf-8" />
    <title>VR Academy Google sign in</title>
  </head>
  <body>
    <script>
      localStorage.setItem("safetySimAuth", JSON.stringify({{authJson}}));
      const passport = sessionStorage.getItem("passportAfterGoogle");
      sessionStorage.removeItem("passportAfterGoogle");
      window.location.replace(/^[a-f\d]{8}-(?:[a-f\d]{4}-){3}[a-f\d]{12}$/i.test(passport)
        ? "/passport.html#" + passport : "/{{redirectUrl}}");
    </script>
  </body>
</html>
""";
}

static string CreateBase64Url(byte[] bytes)
{
    return Convert.ToBase64String(bytes)
        .TrimEnd('=')
        .Replace("+", "-", StringComparison.Ordinal)
        .Replace("/", "_", StringComparison.Ordinal);
}

static byte[] DecodeBase64Url(string value)
{
    var base64 = value
        .Replace("-", "+", StringComparison.Ordinal)
        .Replace("_", "/", StringComparison.Ordinal);
    var padding = base64.Length % 4;
    if (padding > 0)
    {
        base64 = base64.PadRight(base64.Length + 4 - padding, '=');
    }

    return Convert.FromBase64String(base64);
}

static string? NormalizeConnectionString(string? value, string provider)
{
    if (string.IsNullOrWhiteSpace(value))
    {
        return value;
    }

    var normalized = value.Trim().Trim('`').Trim();
    if (IsPostgreSqlProvider(provider) && TryConvertPostgreSqlUrl(normalized, out var postgresConnectionString))
    {
        return postgresConnectionString;
    }

    const string secretNamePrefix = "ConnectionStrings__TrainingDatabase=";
    if (normalized.StartsWith(secretNamePrefix, StringComparison.OrdinalIgnoreCase))
    {
        normalized = normalized[secretNamePrefix.Length..].Trim();
    }

    var serverIndex = normalized.IndexOf("Server=", StringComparison.OrdinalIgnoreCase);
    if (serverIndex > 0)
    {
        normalized = normalized[serverIndex..].Trim();
    }

    var serverLine = normalized
        .Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries)
        .Select(line => line.Trim().Trim('`').Trim())
        .FirstOrDefault(line => line.Contains("Server=", StringComparison.OrdinalIgnoreCase));

    if (serverLine is not null)
    {
        var lineServerIndex = serverLine.IndexOf("Server=", StringComparison.OrdinalIgnoreCase);
        return lineServerIndex > 0 ? serverLine[lineServerIndex..].Trim() : serverLine;
    }

    return normalized;
}

static bool IsUsableConnectionString(string? value, string provider)
{
    if (string.IsNullOrWhiteSpace(value))
    {
        return false;
    }

    if (IsPostgreSqlProvider(provider))
    {
        return value.Contains("Host=", StringComparison.OrdinalIgnoreCase);
    }

    return value.Contains("Server=", StringComparison.OrdinalIgnoreCase);
}

static bool IsPostgreSqlProvider(string provider)
{
    return provider.Equals("PostgreSql", StringComparison.OrdinalIgnoreCase)
        || provider.Equals("Postgres", StringComparison.OrdinalIgnoreCase);
}

static bool TryConvertPostgreSqlUrl(string value, out string connectionString)
{
    connectionString = string.Empty;
    if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
        || (uri.Scheme != "postgres" && uri.Scheme != "postgresql"))
    {
        return false;
    }

    var userInfo = uri.UserInfo.Split(':', 2);
    var username = userInfo.Length > 0 ? Uri.UnescapeDataString(userInfo[0]) : string.Empty;
    var password = userInfo.Length > 1 ? Uri.UnescapeDataString(userInfo[1]) : string.Empty;
    var database = uri.AbsolutePath.TrimStart('/');
    var query = ParseQuery(uri.Query);
    var sslMode = query.TryGetValue("sslmode", out var configuredSslMode) ? configuredSslMode : "Require";

    var port = uri.Port > 0 ? uri.Port : 5432;
    connectionString = $"Host={uri.Host};Port={port};Database={database};Username={username};Password={password};Ssl Mode={sslMode};Trust Server Certificate=true";
    return true;
}

static Dictionary<string, string> ParseQuery(string query)
{
    return query
        .TrimStart('?')
        .Split('&', StringSplitOptions.RemoveEmptyEntries)
        .Select(part => part.Split('=', 2))
        .Where(parts => parts.Length == 2)
        .ToDictionary(
            parts => Uri.UnescapeDataString(parts[0]),
            parts => Uri.UnescapeDataString(parts[1]),
            StringComparer.OrdinalIgnoreCase);
}

public sealed record ConnectionStringCandidate(string Source, string? Value);

public sealed record GoogleOAuthState(string Nonce, string Mode, string ReturnUrl, Guid? RegistrationCompanyId = null);

public sealed record GoogleProfile(string Email, string FirstName, string LastName);
