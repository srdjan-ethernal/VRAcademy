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
    public static async Task Run(bool passport = false)
    {
        Environment.SetEnvironmentVariable("Database__Provider", "InMemory");
        var web = Directory.CreateTempSubdirectory("vr-heights-");
        try
        {
            foreach (var file in new[] { "worker.html", "training.html", "check.html", "certificate-view.html",
                "passport.html", "login.html", "platform-workers.html",
                "platform-competencies.html", "competencies.js", "competencies.css",
                "platform-campaigns.html", "batches.js", "batches.css",
                "script.js", "global-languages.js", "styles.css", "assets/vr-academy-icon.svg" }
                .Concat(Directory.EnumerateFiles("unity/working-at-heights", "*", SearchOption.AllDirectories))
                .Concat(Directory.EnumerateFiles("unity/field-training", "*", SearchOption.AllDirectories)))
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
            var companyId = auth.FindRegistrationCompanyId("Ethernal")!.Value;
            var invitation = auth.InviteCompanyUser(companyId, new(email, "Test", "Worker", null, null, null), "http://localhost").Value!;
            var user = auth.Register(new(email, password, "Test", "Worker", "Ethernal", invitation.TemporaryPassword)).Value!.User;
            var worker = repo.GetWorkerByEmail(user.CompanyId, email)!;
            var courses = repo.GetCourses().Where(c => UnityCourses.HasFieldTest(c.Code)).ToArray();
            foreach(var course in courses)
                if(!repo.CreateEnrollment(user.CompanyId, new(worker.Id, course.Id, null)).IsSuccess) throw new Exception(course.Code);
            var driver = new ProcessStartInfo("node") { UseShellExecute = false };
            if (passport)
            {
                var admin = auth.CreateCompanyUser(companyId, new("admin@example.invalid", password, "Test", "Admin", UserRole.User)).Value!;
                auth.UpdateUserRole(companyId, admin.Id, new(UserRole.CompanyAdministrator));
                auth.CreateCompanyUser(companyId, new("peer@example.invalid", password, "Test", "Peer", UserRole.User));
                auth.CreateCompany(new("Second Company", SubscriptionLevel.SmallBusiness, "other@example.invalid", password, "Other", "Admin"));
                var assignment = repo.GetEnrollments(companyId, worker.Id).First();
                var attempt = repo.StartEnrollment(companyId, worker.Id, assignment.Id).Value!;
                var code = courses.Single(c => c.Id == assignment.CourseId).Code;
                if (!repo.SubmitFieldTest(companyId, worker.Id, assignment.Id, code,
                    new(attempt.ExamId, [new(0,0), new(2,0), new(4,0), new(6,0), new(8,0)], 5)).IsSuccess)
                    throw new Exception("Passport test setup failed.");
                repo.CreateEnrollment(companyId, new(worker.Id, assignment.CourseId, DateTimeOffset.UtcNow.AddDays(7)));
                var second = repo.GetEnrollments(companyId, worker.Id).First(e => e.CourseId != assignment.CourseId);
                var exam = repo.StartEnrollment(companyId, worker.Id, second.Id).Value!;
                if (!repo.SubmitFieldTest(companyId, worker.Id, second.Id, courses.Single(c => c.Id == second.CourseId).Code,
                    new(exam.ExamId, [new(0,0), new(2,0), new(4,0), new(6,0), new(8,0)], 5)).IsSuccess)
                    throw new Exception("Practical test setup failed.");
                driver.Environment["PASSPORT_WORKER"] = worker.Id.ToString();
            }
            driver.ArgumentList.Add(passport ? "tests/passport.cjs" : "tests/heights-portal.cjs");
            driver.ArgumentList.Add(http.BaseAddress!.GetLeftPart(UriPartial.Authority));
            driver.Environment["HEIGHTS_FIXTURE_PASSWORD"] = password;
            using var child = Process.Start(driver)!;
            await child.WaitForExitAsync();
            if (passport)
            {
                if (child.ExitCode != 0) throw new Exception("Passport browser check failed.");
                return;
            }
            if (child.ExitCode != 0 || repo.GetEnrollments(user.CompanyId).Any(e => e.Score != 80) ||
                repo.GetCertificatesForWorker(user.CompanyId, worker.Id).Count != courses.Length)
                throw new Exception("Portal browser check failed.");
        }
        finally { web.Delete(recursive: true); }
    }
}
