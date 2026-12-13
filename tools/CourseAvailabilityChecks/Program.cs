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
var released = new HashSet<string> { "first-aid", "fire-protection", "radioactive-materials", "personal-protective-equipment", UnityCourses.Heights, "forklift-safety", "confined-space-entry", "gas-leak-response" };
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
        if (UnityCourses.HasFieldTest(course.Code))
        {
            var id = result.Value!.Id;
            var started = repo.StartEnrollment(company, worker.Id, id).Value!;
            FieldTestSubmission Answers(string exam, int correct) => new(exam,
                Enumerable.Range(0, 5).Select(i => new FieldAnswer(i * 2, i < correct ? 0 : 2)).ToArray(), 12);
            var failedPaper = Answers(started.ExamId, 3);
            Check(!repo.CompleteEnrollment(company, id, new(100, 1)).IsSuccess, "No generic score for Heights");
            Check(!repo.CompleteExternalExam(started.ExamId, new("passed", 100, 1)).IsSuccess, "No legacy exam callback");
            Check(!repo.SubmitFieldTest(Guid.NewGuid(), worker.Id, id, course.Code, failedPaper).IsSuccess, "Wrong organization");
            Check(!repo.SubmitFieldTest(company, Guid.NewGuid(), id, course.Code, failedPaper).IsSuccess, "Wrong worker");
            Check(!repo.SubmitFieldTest(company, worker.Id, id, course.Code, failedPaper with { Answers = [new(1,0)] }).IsSuccess, "Incomplete test");
            Check(!repo.SubmitFieldTest(company, worker.Id, id, course.Code, failedPaper with { Answers = [new(1,0),new(0,0),new(4,0),new(6,0),new(8,0)] }).IsSuccess, "Repeated topic");
            Check(!repo.SubmitFieldTest(company, worker.Id, id, course.Code == UnityCourses.Heights ? "forklift-safety" : UnityCourses.Heights, failedPaper).IsSuccess, "Wrong course cannot submit");
            var fail = repo.SubmitFieldTest(company, worker.Id, id, course.Code, failedPaper).Value!;
            Check(fail.Enrollment.Score == 60 && fail.Enrollment.Status == EnrollmentStatus.Failed && fail.Certificate is null, "Failure recorded without certificate");
            var retake = repo.StartEnrollment(company, worker.Id, id).Value!;
            Check(retake.ExamId != started.ExamId && !repo.SubmitFieldTest(company, worker.Id, id, course.Code, failedPaper).IsSuccess, "Discard stale attempt after restart");
            var pass = repo.SubmitFieldTest(company, worker.Id, id, course.Code, Answers(retake.ExamId, 4)).Value!;
            var retry = repo.SubmitFieldTest(company, worker.Id, id, course.Code, Answers(retake.ExamId, 4)).Value!;
            Check(pass.Enrollment.Status == EnrollmentStatus.Passed && pass.Enrollment.Score == 80 && pass.Enrollment.DurationMinutes == 12, "Actual Unity grade");
            Check(pass.Certificate?.WorkerId == worker.Id && pass.Certificate.CourseId == course.Id && pass.Certificate.Id == id &&
                pass.Certificate == retry.Certificate && repo.GetCertificatesForWorker(company, worker.Id).Count(c => c.CourseId == course.Id) == 1, "Exactly one certificate for this assignment");
            Check(repo.VerifyCertificate(pass.Certificate!.CertificateNumber) is not null, "Public verification");
            var attempts = repo.GetAttempts(company, id, worker.Id);
            Check(attempts.Count == 2 && attempts.First().Score == 80 && attempts.Last().Score == 60 &&
                attempts.All(a => a.StartedAt != null && a.CompletedAt != null && a.DurationMinutes == 12), "Both attempts retained");
            Check(repo.GetAttempts(Guid.NewGuid(), id, null).Count == 0 &&
                repo.GetAttempts(company, id, Guid.NewGuid()).Count == 0, "Private attempt history");
        }
        else if (course.Code == "first-aid")
        {
            var id = result.Value!.Id;
            var started = repo.StartEnrollment(company, worker.Id, id).Value!;
            Check(repo.GetAttempts(company,id,null).Count == 1, "Resume is not a new attempt");
            Check(!repo.CompleteExternalExam(started.ExamId, new("Passed", 10, 1)).IsSuccess, "Conflicting pass rejected");
            Check(repo.CompleteExternalExam(started.ExamId, new("Failed", 50, 6)).IsSuccess, "Legacy failure recorded");
            var next = repo.StartEnrollment(company, worker.Id, id).Value!;
            Check(next.ExamId != started.ExamId && !repo.CompleteExternalExam(started.ExamId, new("Passed", 95, 3)).IsSuccess, "No stale results");
            Check(repo.CompleteExternalExam(next.ExamId, new("Passed", 95, 7)).IsSuccess &&
                repo.GetAttempts(company,id,null).Count == 2, "New confirmed result");
        }
    }
    var open = repo.GetEnrollments(company).First(e => e.Status == EnrollmentStatus.InProgress);
    var passed = repo.GetEnrollments(company).First(e => e.Status == EnrollmentStatus.Passed);
    repo.ResetEnrollments(company);
    Check(repo.GetAttempts(company, open.Id, worker.Id).Single().Status == "Reset" &&
        repo.GetAttempts(company, passed.Id, worker.Id).First().Status == "Passed", "Reset retains historical attempts");
    Check(repo.GetCertificatesForWorker(company, worker.Id).Count == 0, "Reset revokes test certificates");
    Check(!repo.CompleteExternalExam(open.ExamId, new("Passed", 90, 6)).IsSuccess, "Reset invalidates outstanding exam identifiers");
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
        model.Entity<EnrollmentEntity>().Property(e => e.EnrolledAt).HasConversion<long>();
    }
}
