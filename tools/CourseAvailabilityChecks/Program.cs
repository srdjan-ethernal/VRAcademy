using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Models;
using VRAcademy.Api.Persistence;
using VRAcademy.Api.Persistence.Entities;
using VRAcademy.Api.Services;

using var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();
using var db = new TrainingDbContext(new DbContextOptionsBuilder<TrainingDbContext>().UseSqlite(connection)
    .ReplaceService<IModelCustomizer, SqliteDates>().Options);
db.Database.EnsureCreated();
var company = Guid.NewGuid();
db.Companies.Add(new CompanyEntity { Id = company, Name = "Course availability check" });
db.SaveChanges();
var ef = new EfTrainingRepository(db);
var released = new HashSet<string> { "first-aid", "fire-protection", "radioactive-materials", "personal-protective-equipment", UnityCourses.Heights };
foreach (var repo in new ITrainingRepository[] { ef, new InMemoryTrainingRepository() })
{
    var worker = repo.CreateWorker(company, new("Test", "Worker", null, "T01", "Testing")).Value!;
    var courses = repo.GetCourses();
    Check(courses.Count == 24, "Full catalog remains visible");
    foreach (var course in courses)
    {
        var result = repo.CreateEnrollment(company, new(worker.Id, course.Id, null));
        Check(course.IsAvailable == released.Contains(course.Code), course.Code);
        if (!course.IsAvailable)
        {
            Check(result.Error == UnityCourses.ComingSoon, "Unreleased course cannot be assigned: " + course.Code);
            continue;
        }
        Check(result.IsSuccess && repo.StartEnrollment(company, worker.Id, result.Value!.Id).IsSuccess, "Start: " + course.Code);
        if (course.Code == UnityCourses.Heights)
        {
            var id = result.Value!.Id;
            var started = repo.StartEnrollment(company, worker.Id, id).Value!;
            HeightsTestSubmission Answers(string exam, int correct) => new(exam,
                Enumerable.Range(0, 5).Select(i => new HeightsAnswer(i * 2, i < correct ? 0 : 2)).ToArray(), 12);
            var failedPaper = Answers(started.ExamId, 3);
            Check(!repo.CompleteEnrollment(company, id, new(100, 1)).IsSuccess, "No generic score for Heights");
            Check(!repo.CompleteExternalExam(started.ExamId, new("passed", 100, 1)).IsSuccess, "No legacy exam callback");
            Check(!repo.SubmitHeightsTest(Guid.NewGuid(), worker.Id, id, failedPaper).IsSuccess, "Wrong organization");
            Check(!repo.SubmitHeightsTest(company, Guid.NewGuid(), id, failedPaper).IsSuccess, "Wrong worker");
            Check(!repo.SubmitHeightsTest(company, worker.Id, id, failedPaper with { Answers = [new(1,0)] }).IsSuccess, "Incomplete test");
            Check(!repo.SubmitHeightsTest(company, worker.Id, id, failedPaper with { Answers = [new(1,0),new(0,0),new(4,0),new(6,0),new(8,0)] }).IsSuccess, "Repeated topic");
            var fail = repo.SubmitHeightsTest(company, worker.Id, id, failedPaper).Value!;
            Check(fail.Enrollment.Score == 60 && fail.Enrollment.Status == EnrollmentStatus.Failed && fail.Certificate is null, "Failure recorded without certificate");
            var retake = repo.StartEnrollment(company, worker.Id, id).Value!;
            Check(retake.ExamId != started.ExamId && !repo.SubmitHeightsTest(company, worker.Id, id, failedPaper).IsSuccess, "Discard stale attempt after restart");
            var pass = repo.SubmitHeightsTest(company, worker.Id, id, Answers(retake.ExamId, 4)).Value!;
            var retry = repo.SubmitHeightsTest(company, worker.Id, id, Answers(retake.ExamId, 4)).Value!;
            Check(pass.Enrollment.Status == EnrollmentStatus.Passed && pass.Enrollment.Score == 80 && pass.Enrollment.DurationMinutes == 12, "Actual Unity grade");
            Check(pass.Certificate?.WorkerId == worker.Id && pass.Certificate.CourseId == course.Id && pass.Certificate.Id == id &&
                pass.Certificate == retry.Certificate && repo.GetCertificatesForWorker(company, worker.Id).Count == 1, "Exactly one certificate for this assignment");
            Check(repo.VerifyCertificate(pass.Certificate!.CertificateNumber) is not null, "Public verification");
        }
    }
    if (repo != ef) continue;
    Check(db.Enrollments.Count() == released.Count, "No new billable assignment for unreleased courses");
    var legacy = new EnrollmentEntity { Id = Guid.NewGuid(), WorkerId = worker.Id, CourseId = courses.First(c => !c.IsAvailable).Id,
        ExamId = "legacy", Status = EnrollmentStatus.InProgress, EnrolledAt = DateTimeOffset.UtcNow };
    db.Enrollments.Add(legacy);
    db.SaveChanges();
    Check(ef.StartEnrollment(company, worker.Id, legacy.Id).Error == UnityCourses.ComingSoon, "Legacy start blocked");
    Check(ef.CompleteEnrollment(company, legacy.Id, new(100, 15)).Error == UnityCourses.ComingSoon, "Legacy completion blocked");
    Check(ef.CompleteExternalExam(legacy.ExamId, new("passed", 100, 15)).Error == UnityCourses.ComingSoon, "No external completion");
    Check(legacy.Status == EnrollmentStatus.InProgress && !db.Certificates.Any(c => c.CourseId == legacy.CourseId), "History unchanged");
}
Console.WriteLine("Passed: all 24 courses in both repositories, legacy assignments preserved, no invalid charge or certificate created.");
if (args.Contains("--browser")) await HeightsBrowserCheck.Run();

static void Check(bool condition, string detail)
{
    if (!condition) throw new InvalidOperationException(detail);
}

sealed class SqliteDates(ModelCustomizerDependencies dependencies) : ModelCustomizer(dependencies)
{
    public override void Customize(ModelBuilder model, DbContext context)
    {
        base.Customize(model, context);
        model.Entity<CertificateEntity>().Property(c => c.IssuedAt).HasConversion<long>();
    }
}
