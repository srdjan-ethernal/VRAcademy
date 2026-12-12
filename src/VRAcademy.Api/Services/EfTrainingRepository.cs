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

        var worker = new WorkerEntity
        {
            Id = Guid.NewGuid(),
            CompanyId = companyId,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = request.Email?.Trim() ?? string.Empty,
            EmployeeNumber = normalizedEmployeeNumber,
            Department = request.Department.Trim(),
            CreatedAt = DateTimeOffset.UtcNow
        };

        _dbContext.Workers.Add(worker);
        _dbContext.SaveChanges();

        return Result<Worker>.Success(ToDomain(worker));
    }

    public IReadOnlyCollection<Enrollment> GetEnrollments(Guid companyId)
    {
        return _dbContext.Enrollments
            .AsNoTracking()
            .Include(enrollment => enrollment.Worker)
            .Where(enrollment => enrollment.Worker != null && enrollment.Worker.CompanyId == companyId)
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

        var enrollment = new EnrollmentEntity
        {
            Id = Guid.NewGuid(),
            WorkerId = request.WorkerId,
            CourseId = request.CourseId,
            ExamId = CreateExamId(),
            Status = EnrollmentStatus.Enrolled,
            EnrolledAt = DateTimeOffset.UtcNow,
            DueAt = request.DueAt,
            PriceCents = 2999,
            BillingStatus = BillingStatus.Unpaid
        };

        _dbContext.Enrollments.Add(enrollment);
        _dbContext.SaveChanges();

        return Result<Enrollment>.Success(ToDomain(enrollment));
    }

    public Result<Enrollment> StartEnrollment(Guid companyId, Guid workerId, Guid enrollmentId)
    {
        var enrollment = _dbContext.Enrollments
            .Include(existingEnrollment => existingEnrollment.Course)
            .Include(existingEnrollment => existingEnrollment.Worker)
            .SingleOrDefault(existingEnrollment =>
                existingEnrollment.Id == enrollmentId &&
                existingEnrollment.WorkerId == workerId &&
                existingEnrollment.Worker != null &&
                existingEnrollment.Worker.CompanyId == companyId);

        if (enrollment is null)
        {
            return Result<Enrollment>.Failure("Upis na kurs nije pronadjen.");
        }

        if (!UnityCourses.IsReleased(enrollment.Course?.Code))
            return Result<Enrollment>.Failure(UnityCourses.ComingSoon);

        if (UnityCourses.HasFieldTest(enrollment.Course?.Code))
        {
            var attempt = _dbContext.Enrollments.Where(e => e.Id == enrollmentId && e.WorkerId == workerId && e.Worker!.CompanyId == companyId);
            var nextExamId = CreateExamId();
            attempt.Where(e => e.Status == EnrollmentStatus.Enrolled || e.Status == EnrollmentStatus.Failed)
                .ExecuteUpdate(s => s.SetProperty(e => e.Status, EnrollmentStatus.InProgress)
                    .SetProperty(e => e.ExamId, nextExamId).SetProperty(e => e.Score, (int?)null)
                    .SetProperty(e => e.DurationMinutes, (int?)null).SetProperty(e => e.CompletedAt, (DateTimeOffset?)null));
            var current = attempt.AsNoTracking().Single();
            return current.Status == EnrollmentStatus.InProgress
                ? Result<Enrollment>.Success(ToDomain(current))
                : Result<Enrollment>.Failure("This assignment is already complete.");
        }

        if (enrollment.Status == EnrollmentStatus.Passed)
        {
            return Result<Enrollment>.Failure("Polozena obuka ne moze ponovo da se pokrene.");
        }

        enrollment.Status = EnrollmentStatus.InProgress;
        enrollment.CompletedAt = null;
        enrollment.Score = null;
        enrollment.DurationMinutes = null;
        _dbContext.SaveChanges();

        return Result<Enrollment>.Success(ToDomain(enrollment));
    }

    public Result<EnrollmentCompletionResponse> CompleteEnrollment(Guid companyId, Guid enrollmentId, CompleteTrainingRequest request)
    {
        var enrollment = _dbContext.Enrollments
            .Include(existingEnrollment => existingEnrollment.Worker)
            .SingleOrDefault(existingEnrollment =>
                existingEnrollment.Id == enrollmentId &&
                existingEnrollment.Worker != null &&
                existingEnrollment.Worker.CompanyId == companyId);

        if (enrollment is null)
        {
            return Result<EnrollmentCompletionResponse>.Failure("Upis na kurs nije pronadjen.");
        }

        if (enrollment.Status is EnrollmentStatus.Passed or EnrollmentStatus.Failed)
        {
            return Result<EnrollmentCompletionResponse>.Failure("Obuka je vec zavrsena.");
        }

        var course = _dbContext.Courses.Single(course => course.Id == enrollment.CourseId);
        if (!UnityCourses.IsReleased(course.Code))
            return Result<EnrollmentCompletionResponse>.Failure(UnityCourses.ComingSoon);
        if (UnityCourses.HasFieldTest(course.Code))
            return Result<EnrollmentCompletionResponse>.Failure(UnityCourses.FieldTestRequired);
        var passed = request.Score >= course.PassScore;

        enrollment.Status = passed ? EnrollmentStatus.Passed : EnrollmentStatus.Failed;
        enrollment.CompletedAt = DateTimeOffset.UtcNow;
        enrollment.Score = request.Score;
        enrollment.DurationMinutes = request.DurationMinutes;

        CertificateEntity? certificate = null;
        if (passed)
        {
            certificate = new CertificateEntity
            {
                Id = Guid.NewGuid(),
                CertificateNumber = CreateCertificateNumber(course.Code),
                WorkerId = enrollment.WorkerId,
                CourseId = enrollment.CourseId,
                IssuedAt = DateTimeOffset.UtcNow,
                ValidUntil = DateTimeOffset.UtcNow.AddMonths(course.ValidityMonths),
                Status = CertificateStatus.Active
            };

            _dbContext.Certificates.Add(certificate);
        }

        _dbContext.SaveChanges();

        return Result<EnrollmentCompletionResponse>.Success(new EnrollmentCompletionResponse(
            ToDomain(enrollment),
            certificate is null ? null : ToDomain(certificate)));
    }

    public Result<EnrollmentCompletionResponse> SubmitFieldTest(Guid companyId, Guid workerId, Guid enrollmentId, string courseCode, FieldTestSubmission submission)
    {
        if (!UnityCourses.HasFieldTest(courseCode) || submission.Grade() is not int score)
            return Result<EnrollmentCompletionResponse>.Failure("Invalid field assessment.");

        return _dbContext.Database.CreateExecutionStrategy().Execute(() =>
        {
            using var tx = _dbContext.Database.BeginTransaction();
            var attempt = _dbContext.Enrollments.AsNoTracking().Where(e =>
                e.Id == enrollmentId && e.WorkerId == workerId && e.Worker!.CompanyId == companyId &&
                e.ExamId == submission.ExamId && e.Course!.Code == courseCode);
            var course = attempt.Select(e => new { e.CourseId, e.Course!.PassScore, e.Course.ValidityMonths }).SingleOrDefault();
            if (course is null) return Result<EnrollmentCompletionResponse>.Failure("Training attempt not found.");

            var passed = score >= course.PassScore;
            var now = DateTimeOffset.UtcNow;
            var changed = _dbContext.Enrollments.Where(e => e.Id == enrollmentId && e.WorkerId == workerId &&
                    e.CourseId == course.CourseId && e.ExamId == submission.ExamId && e.Status == EnrollmentStatus.InProgress)
                .ExecuteUpdate(s => s.SetProperty(e => e.Status, passed ? EnrollmentStatus.Passed : EnrollmentStatus.Failed)
                    .SetProperty(e => e.Score, score).SetProperty(e => e.DurationMinutes, submission.DurationMinutes)
                    .SetProperty(e => e.CompletedAt, now));
            // One certificate per assignment, in the same transaction as the grade.
            if (changed == 1 && passed)
            {
                _dbContext.Certificates.Add(new CertificateEntity { Id = enrollmentId,
                    CertificateNumber = $"SS-{UnityCourses.CertificatePrefix(courseCode)}-{Guid.NewGuid():N}",
                    WorkerId = workerId, CourseId = course.CourseId, IssuedAt = now,
                    ValidUntil = now.AddMonths(course.ValidityMonths), Status = CertificateStatus.Active });
                _dbContext.SaveChanges();
            }
            var completed = attempt.SingleOrDefault();
            if (completed is null || completed.Status is not (EnrollmentStatus.Passed or EnrollmentStatus.Failed))
                return Result<EnrollmentCompletionResponse>.Failure("Start this assignment in My Portal first.");
            var certificate = completed.Status == EnrollmentStatus.Passed
                ? _dbContext.Certificates.AsNoTracking().SingleOrDefault(c => c.Id == enrollmentId) : null;
            tx.Commit();
            return Result<EnrollmentCompletionResponse>.Success(new(ToDomain(completed), certificate is null ? null : ToDomain(certificate)));
        });
    }

    public Result<EnrollmentCompletionResponse> CompleteExternalExam(string examId, ExternalExamResultRequest request)
    {
        if (string.IsNullOrWhiteSpace(examId))
        {
            return Result<EnrollmentCompletionResponse>.Failure("ExamId je obavezan.");
        }

        if (request.Score < 0 || request.Score > 100)
        {
            return Result<EnrollmentCompletionResponse>.Failure("Rezultat mora biti izmedju 0 i 100.");
        }

        if (request.DurationMinutes <= 0)
        {
            return Result<EnrollmentCompletionResponse>.Failure("Trajanje obuke mora biti vece od 0.");
        }

        var normalizedStatus = request.Status.Trim().ToLowerInvariant();
        var passed = normalizedStatus is "passed" or "pass" or "polozeno" or "prosao";
        var failed = normalizedStatus is "failed" or "fail" or "pao" or "nije polozeno";
        if (!passed && !failed)
        {
            return Result<EnrollmentCompletionResponse>.Failure("Status mora biti Passed ili Failed.");
        }

        var enrollment = _dbContext.Enrollments
            .SingleOrDefault(existingEnrollment => existingEnrollment.ExamId == examId.Trim());
        if (enrollment is null)
        {
            return Result<EnrollmentCompletionResponse>.Failure("ExamId nije pronadjen.");
        }

        if (enrollment.Status is EnrollmentStatus.Passed or EnrollmentStatus.Failed)
        {
            return Result<EnrollmentCompletionResponse>.Failure("Obuka je vec zavrsena.");
        }

        var course = _dbContext.Courses.Single(course => course.Id == enrollment.CourseId);
        if (!UnityCourses.IsReleased(course.Code))
            return Result<EnrollmentCompletionResponse>.Failure(UnityCourses.ComingSoon);
        if (UnityCourses.HasFieldTest(course.Code))
            return Result<EnrollmentCompletionResponse>.Failure(UnityCourses.FieldTestRequired);
        enrollment.Status = passed ? EnrollmentStatus.Passed : EnrollmentStatus.Failed;
        enrollment.CompletedAt = DateTimeOffset.UtcNow;
        enrollment.Score = request.Score;
        enrollment.DurationMinutes = request.DurationMinutes;

        CertificateEntity? certificate = null;
        if (passed)
        {
            certificate = new CertificateEntity
            {
                Id = Guid.NewGuid(),
                CertificateNumber = CreateCertificateNumber(course.Code),
                WorkerId = enrollment.WorkerId,
                CourseId = enrollment.CourseId,
                IssuedAt = DateTimeOffset.UtcNow,
                ValidUntil = DateTimeOffset.UtcNow.AddMonths(course.ValidityMonths),
                Status = CertificateStatus.Active
            };
            _dbContext.Certificates.Add(certificate);
        }

        _dbContext.SaveChanges();
        return Result<EnrollmentCompletionResponse>.Success(new EnrollmentCompletionResponse(
            ToDomain(enrollment),
            certificate is null ? null : ToDomain(certificate)));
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

        foreach (var enrollment in enrollments)
        {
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

    private static Worker ToDomain(WorkerEntity worker)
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

    private static string CreateCertificateNumber(string courseCode)
    {
        return $"SS-{courseCode.ToUpperInvariant()}-{DateTimeOffset.UtcNow:yyyyMMddHHmmss}";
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
