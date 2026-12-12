using System.Diagnostics;
using System.Net;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Persistence;
using VRAcademy.Api.Services;

internal static class HeightsBrowserCheck
{
    public static async Task Run()
    {
        Environment.SetEnvironmentVariable("Database__Provider", "InMemory");
        var web = Directory.CreateTempSubdirectory("vr-heights-");
        try
        {
            foreach (var file in new[] { "worker.html", "training.html", "check.html", "certificate-view.html",
                "script.js", "global-languages.js", "styles.css", "assets/vr-academy-icon.svg" }
                .Concat(Directory.EnumerateFiles("unity/working-at-heights", "*", SearchOption.AllDirectories)))
            {
                var target = Path.Combine(web.FullName, file);
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Copy(file, target);
            }
            using var host = new WebApplicationFactory<TrainingDbContext>().WithWebHostBuilder(b =>
                b.UseContentRoot(Path.GetFullPath("src/VRAcademy.Api")).UseWebRoot(web.FullName));
            host.UseKestrel(k => k.Listen(IPAddress.Loopback, 0));
            using var http = host.CreateClient();
            using var scope = host.Services.CreateScope();
            var auth = scope.ServiceProvider.GetRequiredService<IAuthService>();
            var repo = scope.ServiceProvider.GetRequiredService<ITrainingRepository>();
            var password = Guid.NewGuid().ToString("N");
            const string email = "heights@example.invalid";
            var user = auth.Register(new(email, password, "Test", "Worker", "Ethernal")).Value!.User;
            var worker = repo.GetWorkerByEmail(user.CompanyId, email)!;
            var course = repo.GetCourses().Single(c => c.Code == UnityCourses.Heights);
            var enrollment = repo.CreateEnrollment(user.CompanyId, new(worker.Id, course.Id, null)).Value!;
            var driver = new ProcessStartInfo("node") { UseShellExecute = false };
            driver.ArgumentList.Add("tests/heights-portal.cjs");
            driver.ArgumentList.Add(http.BaseAddress!.GetLeftPart(UriPartial.Authority));
            driver.Environment["HEIGHTS_FIXTURE_PASSWORD"] = password;
            using var child = Process.Start(driver)!;
            await child.WaitForExitAsync();
            if (child.ExitCode != 0 || repo.GetEnrollments(user.CompanyId).Single(e => e.Id == enrollment.Id).Score != 80 ||
                repo.GetCertificatesForWorker(user.CompanyId, worker.Id).Count != 1)
                throw new Exception("Portal browser check failed.");
        }
        finally { web.Delete(recursive: true); }
    }
}
