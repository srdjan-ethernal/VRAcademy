using Microsoft.EntityFrameworkCore;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Models;
using VRAcademy.Api.Persistence;
using VRAcademy.Api.Persistence.Entities;

namespace VRAcademy.Api.Services;

public sealed class EfTrainingRepository : ITrainingRepository
{
    private readonly TrainingDbContext _dbContext;

    public EfTrainingRepository(TrainingDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public IReadOnlyCollection<TrainingScenario> GetScenarios()
    {
        return _dbContext.Scenarios
            .AsNoTracking()
            .OrderBy(scenario => scenario.NameSr)
            .Select(ToDomain)
            .ToList();
    }

    public IReadOnlyCollection<Course> GetCourses()
    {
        return _dbContext.Courses
            .AsNoTracking()
            .Include(course => course.CourseScenarios)
            .OrderBy(course => course.NameSr)
            .Select(ToDomain)
            .ToList();
    }

    public IReadOnlyCollection<Worker> GetWorkers(Guid companyId)
    {
        return _dbContext.Workers
            .AsNoTracking()
            .Where(worker => worker.CompanyId == companyId)
            .OrderBy(worker => worker.LastName)
            .ThenBy(worker => worker.FirstName)
            .Select(ToDomain)
            .ToList();
    }

    public Worker? GetWorker(Guid companyId, Guid workerId)
    {
        var worker = _dbContext.Workers
            .AsNoTracking()
            .SingleOrDefault(existingWorker =>
                existingWorker.Id == workerId &&
                existingWorker.CompanyId == companyId);

        return worker is null ? null : ToDomain(worker);
    }

    public Worker? GetWorkerByEmail(Guid companyId, string email)
    {
        var normalizedEmail = email.Trim().ToLowerInvariant();
        var worker = _dbContext.Workers
            .AsNoTracking()
            .SingleOrDefault(existingWorker =>
                existingWorker.CompanyId == companyId &&
                existingWorker.Email.ToLower() == normalizedEmail);

        return worker is null ? null : ToDomain(worker);
    }

    public Result<Worker> CreateWorker(Guid companyId, CreateWorkerRequest request)
    {
        var normalizedEmployeeNumber = request.EmployeeNumber.Trim();

        var employeeNumberExists = _dbContext.Workers.Any(worker =>
            worker.CompanyId == companyId &&
            worker.EmployeeNumber == normalizedEmployeeNumber);

        if (employeeNumberExists)
        {
            return Result<Worker>.Failure("Radnik sa ovim brojem zaposlenog vec postoji u kompaniji.");
        }

        var worker = NewWorker(companyId, request);
        _dbContext.Workers.Add(worker);
        _dbContext.SaveChanges();
        return Result<Worker>.Success(ToDomain(worker));
    }

    internal static WorkerEntity NewWorker(Guid companyId, CreateWorkerRequest request) => new()
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email?.Trim() ?? string.Empty,
            EmployeeNumber = request.EmployeeNumber.Trim(),
            Department = request.Department.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };

    public IReadOnlyCollection<Enrollment> GetEnrollments(Guid companyId, Guid? workerId = null)
    {
        return _dbContext.Enrollments
            .AsNoTracking()
            .Include(enrollment => enrollment.Worker)
            .Where(enrollment => enrollment.Worker != null && enrollment.Worker.CompanyId == companyId)
            .Where(enrollment => workerId == null || enrollment.WorkerId == workerId)
            .OrderByDescending(enrollment => enrollment.EnrolledAt)
            .Select(ToDomain)
            .ToList();
    }

    public Result<Enrollment> CreateEnrollment(Guid companyId, CreateEnrollmentRequest request)
    {
        var workerExists = _dbContext.Workers.Any(worker =>
            worker.Id == request.WorkerId &&
            worker.CompanyId == companyId);

        if (!workerExists)
        {
            return Result<Enrollment>.Failure("Radnik nije pronadjen.");
        }

        var courseCode = _dbContext.Courses.Where(course => course.Id == request.CourseId)
            .Select(course => course.Code).SingleOrDefault();
        if (courseCode is null)
        {
            return Result<Enrollment>.Failure("Kurs nije pronadjen.");
        }

        if (!UnityCourses.IsReleased(courseCode))
            return Result<Enrollment>.Failure(UnityCourses.ComingSoon);

        var existingOpenEnrollment = _dbContext.Enrollments.Any(enrollment =>
            enrollment.WorkerId == request.WorkerId &&
            enrollment.CourseId == request.CourseId &&
            (enrollment.Status == EnrollmentStatus.Enrolled || enrollment.Status == EnrollmentStatus.InProgress));

        if (existingOpenEnrollment)
        {
            return Result<Enrollment>.Failure("Radnik vec ima aktivan upis na ovaj kurs.");
        }

        var enrollment = NewEnrollment(request);
        _dbContext.Enrollments.Add(enrollment);
        _dbContext.SaveChanges();
        return Result<Enrollment>.Success(ToDomain(enrollment));
    }

    internal static EnrollmentEntity NewEnrollment(CreateEnrollmentRequest request) => new()
        {
            Id = Guid.NewGuid(),
            WorkerId = request.WorkerId,
            CourseId = request.CourseId,
            ExamId = CreateExamId(),
            Status = EnrollmentStatus.Enrolled,
            EnrolledAt = DateTimeOffset.UtcNow,
            DueAt = request.DueAt,
            PriceCents = Enrollment.StandardPriceCents,
            BillingStatus = BillingStatus.Unpaid
        };

    public IReadOnlyCollection<TrainingAttempt> GetAttempts(Guid companyId, Guid enrollmentId, Guid? workerId)
    {
        return (from a in _dbContext.TrainingAttempts.AsNoTracking()
                join e in _dbContext.Enrollments on a.EnrollmentId equals e.Id
                where e.Id == enrollmentId && e.Worker!.CompanyId == companyId && (workerId == null || e.WorkerId == workerId)
                select a).ToList().OrderByDescending(a => a.StartedAt ?? a.CompletedAt).ToArray();
    }

    public IReadOnlyCollection<EnrollmentTopicResult> GetTopicResults(Guid companyId)
    {
        var attempts = from a in _dbContext.TrainingAttempts.AsNoTracking()
                       join e in _dbContext.Enrollments on a.EnrollmentId equals e.Id
                       where e.Worker!.CompanyId == companyId && a.Score != null
                       select a;
        return EnrollmentTopicResult.Summarize(attempts);
    }

    private IQueryable<TrainingAttempt> PracticeAttempts(Guid companyId, Guid workerId) =>
        from a in _dbContext.TrainingAttempts.AsNoTracking()
        join e in _dbContext.Enrollments on a.EnrollmentId equals e.Id
        where e.WorkerId == workerId && e.Worker!.CompanyId == companyId && a.ExamId == e.ExamId &&
            (e.Status == EnrollmentStatus.Passed || e.Status == EnrollmentStatus.Failed) &&
            a.AssessmentJson != null && a.Score < 100
        select a;

    public IReadOnlyCollection<PracticePlan> GetPracticePlans(Guid companyId, Guid workerId) =>
        PracticeAttempts(companyId, workerId).AsEnumerable().Select(PracticePlan.From).OfType<PracticePlan>().ToArray();

    public Result<PracticePlan> CompletePractice(Guid companyId, Guid workerId, Guid enrollmentId, PracticeSubmission submission)
    {
        var query = PracticeAttempts(companyId, workerId)
            .Where(a => a.EnrollmentId == enrollmentId && a.ExamId == submission.ExamId);
        var attempt = query.SingleOrDefault();
        if (attempt == null || PracticePlan.From(attempt) is not { } plan || !plan.IsComplete(submission))
            return Result<PracticePlan>.Failure("Invalid or outdated practice.");
        if (plan.CompletedAt != null) return Result<PracticePlan>.Success(plan);

        var now = DateTimeOffset.UtcNow;
        query.Where(a => a.PracticeCompletedAt == null)
            .ExecuteUpdate(s => s.SetProperty(a => a.PracticeCompletedAt, now));
        var completed = query.Select(a => a.PracticeCompletedAt).SingleOrDefault();
        return completed == null ? Result<PracticePlan>.Failure("Outdated practice.") :
            Result<PracticePlan>.Success(plan with { CompletedAt = completed });
    }

    public Result<Enrollment> StartEnrollment(Guid companyId, Guid workerId, Guid enrollmentId)
    {
        var enrollment = _dbContext.Enrollments.Include(e => e.Course)
            .SingleOrDefault(e => e.Id == enrollmentId && e.WorkerId == workerId && e.Worker!.CompanyId == companyId);
        if (enrollment is null) return Result<Enrollment>.Failure("Training assignment not found.");
        if (!UnityCourses.IsReleased(enrollment.Course?.Code)) return Result<Enrollment>.Failure(UnityCourses.ComingSoon);
        if (enrollment.Status == EnrollmentStatus.Passed) return Result<Enrollment>.Failure("This assignment is already complete.");
        if (enrollment.Status == EnrollmentStatus.InProgress) return Result<Enrollment>.Success(ToDomain(enrollment));

        enrollment.ExamId = CreateExamId();
        enrollment.Status = EnrollmentStatus.InProgress;
        enrollment.CompletedAt = null;
        enrollment.Score = null;
        enrollment.DurationMinutes = null;
        _dbContext.TrainingAttempts.Add(TrainingAttempt.Start(enrollment.Id, enrollment.ExamId));
        try { _dbContext.SaveChanges(); }
        catch (DbUpdateConcurrencyException)
        {
            _dbContext.ChangeTracker.Clear();
            var current = _dbContext.Enrollments.AsNoTracking().SingleOrDefault(e =>
                e.Id == enrollmentId && e.WorkerId == workerId && e.Worker!.CompanyId == companyId);
            if (current?.Status != EnrollmentStatus.InProgress)
                return Result<Enrollment>.Failure("This assignment has changed.");
            return Result<Enrollment>.Success(ToDomain(current));
        }
        return Result<Enrollment>.Success(ToDomain(enrollment));
    }

    public Result<EnrollmentCompletionResponse> CompleteEnrollment(Guid companyId, Guid enrollmentId, CompleteTrainingRequest request)
    {
        var enrollment = _dbContext.Enrollments.AsNoTracking().Include(e => e.Course)
            .SingleOrDefault(e => e.Id == enrollmentId && e.Worker!.CompanyId == companyId);
        if (enrollment is null) return Result<EnrollmentCompletionResponse>.Failure("Training assignment not found.");
        return CompleteLegacy(companyId, enrollment, request, null);
    }

    public Result<EnrollmentCompletionResponse> CompleteExternalExam(string examId, ExternalExamResultRequest request)
    {
        if (string.IsNullOrWhiteSpace(examId)) return Result<EnrollmentCompletionResponse>.Failure("ExamId required.");
        var enrollment = _dbContext.Enrollments.AsNoTracking().Include(e => e.Course).Include(e => e.Worker)
            .SingleOrDefault(e => e.ExamId == examId.Trim());
        if (enrollment?.Worker is null) return Result<EnrollmentCompletionResponse>.Failure("ExamId not found.");
        return CompleteLegacy(enrollment.Worker.CompanyId, enrollment, new(request.Score, request.DurationMinutes), request);
    }

    private Result<EnrollmentCompletionResponse> CompleteLegacy(Guid companyId, EnrollmentEntity enrollment,
        CompleteTrainingRequest request, ExternalExamResultRequest? external)
    {
        var course = enrollment.Course!;
        if (!UnityCourses.IsReleased(course.Code)) return Result<EnrollmentCompletionResponse>.Failure(UnityCourses.ComingSoon);
        if (UnityCourses.HasFieldTest(course.Code)) return Result<EnrollmentCompletionResponse>.Failure(UnityCourses.FieldTestRequired);
        if (enrollment.Status != EnrollmentStatus.InProgress || request.Score is < 0 or > 100 ||
            request.DurationMinutes is < 1 or > 1440 || (external != null && !external.MatchesScore(course.PassScore)))
            return Result<EnrollmentCompletionResponse>.Failure("Invalid result or inactive attempt.");
        return Finish(companyId, enrollment.WorkerId, enrollment.Id, course.Code, enrollment.ExamId, request.Score, request.DurationMinutes);
    }

    public Result<EnrollmentCompletionResponse> SubmitFieldTest(Guid companyId, Guid workerId, Guid enrollmentId, string courseCode, FieldTestSubmission submission)
    {
        if (!UnityCourses.HasFieldTest(courseCode) || submission.Assess() is not { } assessment)
            return Result<EnrollmentCompletionResponse>.Failure("Invalid field assessment.");
        return Finish(companyId, workerId, enrollmentId, courseCode, submission.ExamId, assessment.Score, submission.DurationMinutes, assessment.Serialize());
    }

    private Result<EnrollmentCompletionResponse> Finish(Guid companyId, Guid workerId, Guid enrollmentId,
        string courseCode, string examId, int score, int durationMinutes, string? assessmentJson = null)
    {
        return _dbContext.Database.CreateExecutionStrategy().Execute(() =>
        {
            using var tx = _dbContext.Database.BeginTransaction();
            var attempt = _dbContext.Enrollments.AsNoTracking().Where(e =>
                e.Id == enrollmentId && e.WorkerId == workerId && e.Worker!.CompanyId == companyId &&
                e.ExamId == examId && e.Course!.Code == courseCode);
            var course = attempt.Select(e => new { e.CourseId, e.Course!.PassScore, e.Course.ValidityMonths }).SingleOrDefault();
            if (course is null) return Result<EnrollmentCompletionResponse>.Failure("Training attempt not found.");

            var passed = score >= course.PassScore;
            var now = DateTimeOffset.UtcNow;
            var changed = _dbContext.Enrollments.Where(e => e.Id == enrollmentId && e.WorkerId == workerId &&
                    e.CourseId == course.CourseId && e.ExamId == examId && e.Status == EnrollmentStatus.InProgress)
                .ExecuteUpdate(s => s.SetProperty(e => e.Status, passed ? EnrollmentStatus.Passed : EnrollmentStatus.Failed)
                    .SetProperty(e => e.Score, score).SetProperty(e => e.DurationMinutes, durationMinutes)
                    .SetProperty(e => e.CompletedAt, now));
            var completed = attempt.SingleOrDefault();
            if (completed is null || completed.Status is not (EnrollmentStatus.Passed or EnrollmentStatus.Failed))
                return Result<EnrollmentCompletionResponse>.Failure("Start this assignment in My Portal first.");
            if (changed == 1)
            {
                var updated = _dbContext.TrainingAttempts.Where(a => a.EnrollmentId == enrollmentId && a.ExamId == examId)
                    .ExecuteUpdate(s => s.SetProperty(a => a.Status, passed ? "Passed" : "Failed")
                        .SetProperty(a => a.AssessmentJson, assessmentJson)
                        .SetProperty(a => a.Score, score).SetProperty(a => a.DurationMinutes, durationMinutes)
                        .SetProperty(a => a.CompletedAt, now));
                if (updated == 0)
                    _dbContext.TrainingAttempts.Add(new TrainingAttempt(enrollmentId, examId, null, now, completed.Status.ToString(), score, durationMinutes)
                        { AssessmentJson = assessmentJson });
                if (passed)
                    _dbContext.Certificates.Add(new CertificateEntity { Id = enrollmentId,
                        CertificateNumber = $"SS-{UnityCourses.CertificatePrefix(courseCode)}-{Guid.NewGuid():N}",
                        WorkerId = workerId, CourseId = course.CourseId, IssuedAt = now,
                        ValidUntil = now.AddMonths(course.ValidityMonths), Status = CertificateStatus.Active });
                _dbContext.SaveChanges();
            }
            var certificate = completed.Status == EnrollmentStatus.Passed
                ? _dbContext.Certificates.AsNoTracking().SingleOrDefault(c => c.Id == enrollmentId) : null;
            tx.Commit();
            // ExecuteUpdate bypasses tracking. A subsequent retake must see the final state.
            _dbContext.ChangeTracker.Clear();
            return Result<EnrollmentCompletionResponse>.Success(new(ToDomain(completed), certificate is null ? null : ToDomain(certificate)));
        });
    }

    public ResetEnrollmentsResponse ResetEnrollments(Guid companyId)
    {
        var enrollments = _dbContext.Enrollments
            .Include(enrollment => enrollment.Worker)
            .Where(enrollment => enrollment.Worker != null && enrollment.Worker.CompanyId == companyId)
            .ToList();

        var enrollmentKeys = enrollments
            .Select(enrollment => CreateEnrollmentCertificateKey(enrollment.WorkerId, enrollment.CourseId))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var certificates = _dbContext.Certificates
            .Include(certificate => certificate.Worker)
            .Where(certificate => certificate.Worker != null && certificate.Worker.CompanyId == companyId)
            .ToList()
            .Where(certificate => enrollmentKeys.Contains(CreateEnrollmentCertificateKey(certificate.WorkerId, certificate.CourseId)))
            .ToList();

        var open = _dbContext.TrainingAttempts
            .Where(a => a.Status == "InProgress" && _dbContext.Enrollments.Any(e =>
                e.Id == a.EnrollmentId && e.Worker!.CompanyId == companyId)).ToList();
        foreach (var a in open)
            _dbContext.Entry(a).CurrentValues.SetValues(a with { Status = "Reset", CompletedAt = DateTimeOffset.UtcNow });

        foreach (var enrollment in enrollments)
        {
            enrollment.ExamId = CreateExamId();
            enrollment.Status = EnrollmentStatus.Enrolled;
            enrollment.CompletedAt = null;
            enrollment.Score = null;
            enrollment.DurationMinutes = null;
        }

        _dbContext.Certificates.RemoveRange(certificates);
        _dbContext.SaveChanges();

        return new ResetEnrollmentsResponse(enrollments.Count, certificates.Count, EnrollmentStatus.Enrolled);
    }

    public DashboardSummaryResponse GetDashboardSummary(Guid companyId)
    {
        var now = DateTimeOffset.UtcNow;
        var expiringUntil = now.AddDays(30);
        var enrollmentStatusCounts = _dbContext.Enrollments
            .AsNoTracking()
            .Include(enrollment => enrollment.Worker)
            .Where(enrollment => enrollment.Worker != null && enrollment.Worker.CompanyId == companyId)
            .GroupBy(enrollment => enrollment.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToList();
        var certificateStatusCounts = _dbContext.Certificates
            .AsNoTracking()
            .Include(certificate => certificate.Worker)
            .Where(certificate => certificate.Worker != null && certificate.Worker.CompanyId == companyId)
            .GroupBy(certificate => certificate.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToList();
        var scoredEnrollments = _dbContext.Enrollments
            .AsNoTracking()
            .Include(enrollment => enrollment.Worker)
            .Where(enrollment =>
                enrollment.Worker != null &&
                enrollment.Worker.CompanyId == companyId &&
                enrollment.Score.HasValue)
            .Select(enrollment => enrollment.Score!.Value)
            .ToList();

        var passedEnrollmentCount = enrollmentStatusCounts
            .SingleOrDefault(status => status.Status == EnrollmentStatus.Passed)?.Count ?? 0;
        var failedEnrollmentCount = enrollmentStatusCounts
            .SingleOrDefault(status => status.Status == EnrollmentStatus.Failed)?.Count ?? 0;
        var completedEnrollmentCount = passedEnrollmentCount + failedEnrollmentCount;
        var averageScore = scoredEnrollments.Count == 0 ? 0 : Math.Round(scoredEnrollments.Average(), 1);
        var passRate = completedEnrollmentCount == 0 ? 0 : Math.Round((double)passedEnrollmentCount / completedEnrollmentCount * 100, 1);

        return new DashboardSummaryResponse(
            _dbContext.Courses.Count(),
            _dbContext.Workers.Count(worker => worker.CompanyId == companyId),
            enrollmentStatusCounts.Sum(status => status.Count),
            enrollmentStatusCounts
                .Where(status => status.Status is EnrollmentStatus.Enrolled or EnrollmentStatus.InProgress)
                .Sum(status => status.Count),
            passedEnrollmentCount,
            failedEnrollmentCount,
            certificateStatusCounts.Sum(status => status.Count),
            _dbContext.Certificates.Count(certificate =>
                certificate.Worker != null &&
                certificate.Worker.CompanyId == companyId &&
                certificate.Status == CertificateStatus.Active &&
                certificate.ValidUntil >= now),
            _dbContext.Certificates.Count(certificate =>
                certificate.Worker != null &&
                certificate.Worker.CompanyId == companyId &&
                certificate.Status == CertificateStatus.Active &&
                certificate.ValidUntil >= now &&
                certificate.ValidUntil <= expiringUntil),
            _dbContext.Certificates.Count(certificate =>
                certificate.Worker != null &&
                certificate.Worker.CompanyId == companyId &&
                (certificate.Status == CertificateStatus.Expired || certificate.ValidUntil < now)),
            averageScore,
            passRate,
            Enum.GetValues<EnrollmentStatus>()
                .Select(status => new EnrollmentStatusCountResponse(
                    status,
                    enrollmentStatusCounts.SingleOrDefault(item => item.Status == status)?.Count ?? 0))
                .ToList(),
            Enum.GetValues<CertificateStatus>()
                .Select(status => new CertificateStatusCountResponse(
                    status,
                    certificateStatusCounts.SingleOrDefault(item => item.Status == status)?.Count ?? 0))
                .ToList());
    }

    public IReadOnlyCollection<Certificate> GetCertificates(Guid companyId)
    {
        return _dbContext.Certificates
            .AsNoTracking()
            .Include(certificate => certificate.Worker)
            .Where(certificate => certificate.Worker != null && certificate.Worker.CompanyId == companyId)
            .OrderByDescending(certificate => certificate.IssuedAt)
            .Select(ToDomain)
            .ToList();
    }

    public IReadOnlyCollection<Certificate> GetCertificatesForWorker(Guid companyId, Guid workerId)
    {
        var workerBelongsToCompany = _dbContext.Workers.Any(worker =>
            worker.Id == workerId &&
            worker.CompanyId == companyId);

        if (!workerBelongsToCompany)
        {
            return Array.Empty<Certificate>();
        }

        return _dbContext.Certificates
            .AsNoTracking()
            .Where(certificate => certificate.WorkerId == workerId)
            .OrderByDescending(certificate => certificate.IssuedAt)
            .Select(ToDomain)
            .ToList();
    }

    public Certificate? GetCertificate(Guid companyId, Guid certificateId)
    {
        var certificate = _dbContext.Certificates
            .AsNoTracking()
            .Include(existingCertificate => existingCertificate.Worker)
            .SingleOrDefault(existingCertificate =>
                existingCertificate.Id == certificateId &&
                existingCertificate.Worker != null &&
                existingCertificate.Worker.CompanyId == companyId);

        return certificate is null ? null : ToDomain(certificate);
    }

    public CertificateVerificationResponse? VerifyCertificate(string certificateNumber)
    {
        var normalizedNumber = certificateNumber.Trim();
        var certificate = _dbContext.Certificates
            .AsNoTracking()
            .Include(existingCertificate => existingCertificate.Course)
            .Include(existingCertificate => existingCertificate.Worker)
            .SingleOrDefault(existingCertificate => existingCertificate.CertificateNumber == normalizedNumber);

        if (certificate?.Course is null || certificate.Worker is null)
        {
            return null;
        }

        var workerName = $"{certificate.Worker.FirstName} {certificate.Worker.LastName}".Trim();
        return new CertificateVerificationResponse(
            certificate.CertificateNumber,
            workerName,
            certificate.Course.NameSr,
            certificate.Course.NameEn,
            certificate.IssuedAt,
            certificate.ValidUntil,
            certificate.Status);
    }

    private static TrainingScenario ToDomain(TrainingScenarioEntity scenario)
    {
        return new TrainingScenario(
            scenario.Id,
            scenario.Code,
            scenario.NameSr,
            scenario.NameEn,
            scenario.DescriptionSr,
            scenario.DescriptionEn,
            scenario.RiskCategory,
            scenario.EstimatedMinutes);
    }

    private static Course ToDomain(CourseEntity course)
    {
        return new Course(
            course.Id,
            course.Code,
            course.NameSr,
            course.NameEn,
            course.DescriptionSr,
            course.DescriptionEn,
            course.ValidityMonths,
            course.PassScore,
            course.CourseScenarios.Select(courseScenario => courseScenario.ScenarioId).ToList());
    }

    internal static Worker ToDomain(WorkerEntity worker)
    {
        return new Worker(
            worker.Id,
            worker.CompanyId,
            worker.FirstName,
            worker.LastName,
            worker.Email,
            worker.EmployeeNumber,
            worker.Department,
            worker.CreatedAt);
    }

    private static Enrollment ToDomain(EnrollmentEntity enrollment)
    {
        return new Enrollment(
            enrollment.Id,
            enrollment.WorkerId,
            enrollment.CourseId,
            enrollment.ExamId,
            enrollment.Status,
            enrollment.EnrolledAt,
            enrollment.DueAt,
            enrollment.CompletedAt,
            enrollment.Score,
            enrollment.DurationMinutes,
            enrollment.PriceCents,
            enrollment.BillingStatus,
            enrollment.PaidAt);
    }

    private static Certificate ToDomain(CertificateEntity certificate)
    {
        return new Certificate(
            certificate.Id,
            certificate.CertificateNumber,
            certificate.WorkerId,
            certificate.CourseId,
            certificate.IssuedAt,
            certificate.ValidUntil,
            certificate.Status);
    }

    private static string CreateExamId()
    {
        return $"EX-{Guid.NewGuid():N}";
    }

    private static string CreateEnrollmentCertificateKey(Guid workerId, Guid courseId)
    {
        return $"{workerId:N}:{courseId:N}";
    }
}
