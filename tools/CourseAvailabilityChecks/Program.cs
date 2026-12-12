using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Models;
using VRAcademy.Api.Persistence;
using VRAcademy.Api.Persistence.Entities;
using VRAcademy.Api.Services;

using var connection = new SqliteConnection("Data Source=:memory:");
connection.Open();
using var db = new TrainingDbContext(new DbContextOptionsBuilder<TrainingDbContext>().UseSqlite(connection).Options);
db.Database.EnsureCreated();
var company = Guid.NewGuid();
db.Companies.Add(new CompanyEntity { Id = company, Name = "Course availability check" });
db.SaveChanges();
var ef = new EfTrainingRepository(db);
var released = new HashSet<string> { "first-aid", "fire-protection", "radioactive-materials", "personal-protective-equipment" };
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
    Check(legacy.Status == EnrollmentStatus.InProgress && !db.Certificates.Any(), "History unchanged");
}
Console.WriteLine("Passed: all 24 courses in both repositories, legacy assignments preserved, no invalid charge or certificate created.");

static void Check(bool condition, string detail)
{
    if (!condition) throw new InvalidOperationException(detail);
}
