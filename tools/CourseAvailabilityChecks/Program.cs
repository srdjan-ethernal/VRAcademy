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
var auth = new InMemoryAuthService(new InMemoryTrainingRepository());
var company = auth.FindRegistrationCompanyId("Ethernal")!.Value;
var assessor = auth.CreateCompanyUser(company, new("assessor@example.invalid", Guid.NewGuid().ToString("N"),
    "Test", "Assessor", UserRole.User)).Value!;
var manager = assessor with { Id = Guid.NewGuid(), Role = UserRole.CompanyAdministrator };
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
            var plan = repo.GetPracticePlans(company, worker.Id).Single(p => p.EnrollmentId == id);
            Check(plan.Questions is [7,9] && plan.CompletedAt == null, "Alternate questions for missed topics only");
            var answers = new PracticeSubmission(started.ExamId, [new(9,0),new(7,0)]);
            Check(!repo.CompletePractice(Guid.NewGuid(), worker.Id, id, answers).IsSuccess &&
                  !repo.CompletePractice(company, Guid.NewGuid(), id, answers).IsSuccess, "Private practice");
            Check(!repo.CompletePractice(company, worker.Id, id, answers with { Answers = [new(7,0)] }).IsSuccess &&
                  !repo.CompletePractice(company, worker.Id, id, answers with { Answers = [new(7,0),new(7,0)] }).IsSuccess &&
                  !repo.CompletePractice(company, worker.Id, id, answers with { Answers = [new(6,0),new(9,0)] }).IsSuccess &&
                  !repo.CompletePractice(company, worker.Id, id, answers with { Answers = [new(7,0),new(9,1)] }).IsSuccess,
                  "Reject incomplete, duplicate, wrong variant and incorrect practice");
            var done = repo.CompletePractice(company, worker.Id, id, answers).Value!;
            Check(done.CompletedAt != null && repo.CompletePractice(company, worker.Id, id, answers).Value!.CompletedAt == done.CompletedAt &&
                repo.GetPracticePlans(company, worker.Id).Single(p => p.EnrollmentId == id).CompletedAt == done.CompletedAt,
                "Practice saved once");
            var afterPractice = repo.GetEnrollments(company).Single(e => e.Id == id);
            Check(afterPractice.Status == EnrollmentStatus.Failed && afterPractice.Score == 60 &&
                afterPractice.BillingStatus == fail.Enrollment.BillingStatus && afterPractice.PriceCents == fail.Enrollment.PriceCents &&
                !repo.GetCertificatesForWorker(company, worker.Id).Any(c => c.CourseId == course.Id),
                "Practice does not change exam, charge or certificate");
            var retake = repo.StartEnrollment(company, worker.Id, id).Value!;
            Check(!repo.GetPracticePlans(company, worker.Id).Any(p => p.EnrollmentId == id) &&
                !repo.CompletePractice(company,worker.Id,id,answers).IsSuccess, "No practice from a previous attempt");
            Check(retake.ExamId != started.ExamId && !repo.SubmitFieldTest(company, worker.Id, id, course.Code, failedPaper).IsSuccess, "Discard stale attempt after restart");
            var pass = repo.SubmitFieldTest(company, worker.Id, id, course.Code, Answers(retake.ExamId, 4)).Value!;
            var retry = repo.SubmitFieldTest(company, worker.Id, id, course.Code, Answers(retake.ExamId, 5)).Value!;
            var review = repo.GetTopicResults(company).Single(r => r.EnrollmentId == id);
            Check(review.FirstMissed is [3, 4] && review.LatestMissed is [4] && retry.Enrollment.Score == 80,
                "Keep first and last topic results without overwriting a submitted attempt");
            Check(!repo.GetTopicResults(Guid.NewGuid()).Any(), "Company-scoped topic results");
            Check(repo.GetPracticePlans(company, worker.Id).Single(p => p.EnrollmentId == id)
                is { Questions: [9], CompletedAt: null }, "New practice after a passed retake");
            Check(repo.CompletePractice(company, worker.Id, id, new(retake.ExamId, [new(9,0)])).IsSuccess,
                "Practice after a pass");
            Check(pass.Enrollment.Status == EnrollmentStatus.Passed && pass.Enrollment.Score == 80 && pass.Enrollment.DurationMinutes == 12, "Actual Unity grade");
            Check(pass.Certificate?.WorkerId == worker.Id && pass.Certificate.CourseId == course.Id && pass.Certificate.Id == id &&
                pass.Certificate == retry.Certificate && repo.GetCertificatesForWorker(company, worker.Id).Count(c => c.CourseId == course.Id) == 1, "Exactly one certificate for this assignment");
            Check(repo.VerifyCertificate(pass.Certificate!.CertificateNumber) is not null, "Public verification");
            var attempts = repo.GetAttempts(company, id, worker.Id);
            Check(attempts.First().MissedTopics is [4] && attempts.Last().MissedTopics is [3, 4],
                "Private topics for each attempt");
            var json = System.Text.Json.JsonSerializer.Serialize(attempts.First());
            Check(!json.Contains("AssessmentJson") && !json.Contains("Choice") && json.Contains("MissedTopics"),
                "The API does not publish raw answers");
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
    var ungraded = repo.GetEnrollments(company).Single(e => e.CourseId == courses.Single(c => c.Code == "first-aid").Id);
    Check(repo.GetTopicResults(company).Single(r => r.EnrollmentId == ungraded.Id)
        is { FirstMissed: null, LatestMissed: null }, "No topic data inferred from a score");
    var passed = repo.GetEnrollments(company).First(e => e.Status == EnrollmentStatus.Passed);
    var practical = new PracticalAssessments(repo, auth, repo == ef ? db : null);
    var assignment = new AssignPractical(passed.Id, passed.CompletedAt!.Value, assessor.Id,
        "Main site", "v1", ["First criterion", "Second criterion"], null);
    static int? Status(Microsoft.AspNetCore.Http.IResult result) =>
        ((Microsoft.AspNetCore.Http.IStatusCodeHttpResult)result).StatusCode;
    Check(Status(practical.Assign(manager, worker.Id, assignment with { EnrollmentId = open.Id })) == 409, "Requires a passed test");
    Check(Status(practical.Assign(manager, worker.Id, assignment)) == 200, "Practical assessment assigned");
    Check(Status(practical.Assign(manager, worker.Id, assignment)) == 409, "Duplicate blocked");
    Check(practical.Tasks(assessor, null).Count() == 1 && !practical.Tasks(manager, null).Any(), "Tasks are personal");
    var first = System.Text.Json.JsonSerializer.SerializeToElement(practical.History(manager, worker.Id, [passed])[0]);
    var firstId = first.GetProperty("Id").GetGuid();
    db.ChangeTracker.Clear();
    Check(Status(practical.Close(assessor, firstId, new([true, false], ""))) == 400, "Follow-up required");
    Check(Status(practical.Close(assessor, firstId, new([true, false], "Repeat item two"))) == 204, "Assessment recorded");
    Check(Status(practical.Close(assessor, firstId, new([true, true], ""))) == 409, "Immutable result");
    Check(Status(practical.Assign(manager, worker.Id, assignment with { PreviousId = firstId })) == 200, "New assessment");
    Check(practical.History(manager, worker.Id, [passed]).Length == 2, "Original result retained");
    var jobs = new JobRoles(repo, practical, Microsoft.Extensions.Options.Options.Create(new BillingOptions()), repo == ef ? db : null);
    var policy = new SaveJobRole(null, null, "Warehouse", [new(passed.CourseId, 15, true),new(open.CourseId, 30, false)]);
    Check(Status(jobs.Save(company, policy)) == 200, "Create role");
    Check(Status(jobs.Save(company, policy)) == 409, "Prevent duplicate names");
    var role = jobs.Report(company).Roles.Single();
    Check(Status(jobs.Place(company, new(role.Id, "HQ", [new(worker.Id, null)]))) == 200, "Place in role");
    Check(Status(jobs.Remove(company,role.Id,role.Revision)) == 409, "Assigned role protected");
    Check(Status(jobs.Place(Guid.NewGuid(),new(role.Id,null,[new(worker.Id,null)]))) == 404, "No cross-company position");
    var position = jobs.Report(company).Workers.Single(w => w.Id == worker.Id);
    Check(position.Cells.Single(c => c.CourseId == passed.CourseId) is { Practical:"Pending", Ready:false, CanAssign:false },
        "Pending practical does not qualify or generate a new charge");
    Check(position.Cells.Single(c => c.CourseId == open.CourseId) is { Digital:"InProgress", CanAssign:false }, "Open training respected");
    Check(Status(jobs.Place(company, new(role.Id, "New", [new(worker.Id,null)]))) == 409, "Stale position rejected");
    db.ChangeTracker.Clear();
    Check(Status(jobs.Save(company, policy with { Id = role.Id, Revision = role.Revision,
        Requirements = [new(passed.CourseId, 15, false)] })) == 200, "Change requirements");
    Check(jobs.Report(company).Workers.Single(w=>w.Id==worker.Id).Cells.Single().Ready, "Valid certificate meets digital-only rule");
    var valid = repo.GetCertificatesForWorker(company,worker.Id).Single(c => c.Id == passed.Id);
    var now = DateTimeOffset.UtcNow;
    var rule = new TrainingRequirement(passed.CourseId, 7, false, now.AddDays(-50));
    var noChecks = Array.Empty<PracticalAssessment>().ToLookup(a => a.EnrollmentId);
    Check(CompetencyReport.Evaluate(rule,rule.AddedAt,[passed],[valid with { ValidUntil = now }],noChecks,now)
        is { Ready:false, Digital:"Expired", CanAssign:true }, "Expiration boundary");
    Check(CompetencyReport.Evaluate(rule,rule.AddedAt,[passed,passed with { Id=Guid.NewGuid(), Status=EnrollmentStatus.Enrolled,
        EnrolledAt=now.AddDays(1) }],[valid with { ValidUntil=now.AddDays(15) }],noChecks,now)
        is { Ready:true, Renewal:"Enrolled", CanAssign:false, Expiring:true }, "Keep an active certificate during renewal");
    Check(CompetencyReport.Evaluate(rule,rule.AddedAt,[],[],noChecks,now)
        is { Overdue:true, Ready:false, CanAssign:true }, "Missing overdue course");
    Check(CompetencyReport.Evaluate(rule,rule.AddedAt,[passed with { Status=EnrollmentStatus.Failed }],[],noChecks,now)
        is { Digital:"Failed", CanAssign:false }, "Retaking a failed test does not require another purchase");
    repo.ResetEnrollments(company);
    Check(!jobs.Report(company).Workers.Single(w=>w.Id==worker.Id).Cells.Single().Ready, "Reset invalidates qualification");
    Check(!practical.Tasks(assessor, null).Any(), "Reset invalidates outstanding assessments");
    Check(repo.GetPracticePlans(company,worker.Id).Count == 0, "Reset hides prior practice plans");
    Check(repo.GetAttempts(company, open.Id, worker.Id).Single().Status == "Reset" &&
        repo.GetAttempts(company, passed.Id, worker.Id).First().Status == "Passed", "Reset retains historical attempts");
    Check(repo.GetCertificatesForWorker(company, worker.Id).Count == 0, "Reset revokes test certificates");
    Check(!repo.CompleteExternalExam(open.ExamId, new("Passed", 90, 6)).IsSuccess, "Reset invalidates outstanding exam identifiers");
    if (repo != ef) continue;
    Check(db.Enrollments.Count() == released.Count, "No new billable assignment for unreleased courses");
    var newWorker = repo.CreateWorker(company, new("Sample","Worker",null,"T02","QA")).Value!;
    Check(Status(jobs.Place(company,new(role.Id,"HQ",[new(newWorker.Id,null)]))) == 200, "Assign role to new worker");
    var choice = new TrainingChoice(newWorker.Id,passed.CourseId,DateTimeOffset.UtcNow.AddDays(12));
    Check(Status(jobs.Assign(company,new([choice,choice],5998,"EUR"))) == 409 &&
        !repo.GetEnrollments(company,newWorker.Id).Any(), "Invalid batch creates no charges");
    Check(Status(jobs.Assign(company,new([choice],2999,"EUR"))) == 200 &&
        Status(jobs.Assign(company,new([choice],2999,"EUR"))) == 409 &&
        repo.GetEnrollments(company,newWorker.Id).Single().PriceCents == 2999, "Exactly one billable assignment");
    var legacy = new EnrollmentEntity { Id = Guid.NewGuid(), WorkerId = worker.Id, CourseId = courses.First(c => !c.IsAvailable).Id,
        ExamId = "legacy", Status = EnrollmentStatus.InProgress, EnrolledAt = DateTimeOffset.UtcNow };
    db.Enrollments.Add(legacy);
    db.SaveChanges();
    Check(ef.StartEnrollment(company, worker.Id, legacy.Id).Error == UnityCourses.ComingSoon, "Legacy start blocked");
    Check(ef.CompleteEnrollment(company, legacy.Id, new(100, 15)).Error == UnityCourses.ComingSoon, "Legacy completion blocked");
    Check(ef.CompleteExternalExam(legacy.ExamId, new("passed", 100, 15)).Error == UnityCourses.ComingSoon, "No external completion");
    Check(legacy.Status == EnrollmentStatus.InProgress && !db.Certificates.Any(c => c.CourseId == legacy.CourseId), "History unchanged");
    await BatchChecks.Run(repo, jobs, manager, db);
}
var shuffled = new FieldTestSubmission("test", [new(9,0),new(1,0),new(7,0),new(5,1),new(3,0)], 5);
var sample = TrainingAttempt.Start(Guid.NewGuid(), "test");
Check((sample with { AssessmentJson = shuffled.Assess()!.Serialize() }).MissedTopics is [2],
    "Topic uses the question pair, not display order");
Check((sample with { AssessmentJson = (shuffled with { Answers = [new(9,0),new(1,0),new(7,0),new(5,0),new(3,0)] }).Assess()!.Serialize() })
    .MissedTopics is [], "Perfect results are distinct from missing data");
Console.WriteLine("Passed: all 24 courses in both repositories, including topic history, retakes and privacy.");
if (args.Contains("--browser")) await HeightsBrowserCheck.Run();
if (args.Contains("--passport")) await HeightsBrowserCheck.Run(passport: true);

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
