using VRAcademy.Api.Domain;
using VRAcademy.Api.Models;

namespace VRAcademy.Api.Services;

public sealed class InMemoryTrainingRepository : ITrainingRepository
{
    private readonly object _lock = new();
    private readonly List<TrainingScenario> _scenarios;
    private readonly List<Course> _courses;
    private readonly List<Worker> _workers = new();
    private readonly List<Enrollment> _enrollments = new();
    private readonly List<Certificate> _certificates = new();
    private readonly Dictionary<string, TrainingAttempt> _attempts = new();

    public IReadOnlyCollection<TrainingAttempt> GetAttempts(Guid companyId, Guid enrollmentId, Guid? workerId)
    {
        lock (_lock)
        {
            if (!_enrollments.Any(e => e.Id == enrollmentId && (workerId == null || e.WorkerId == workerId) &&
                WorkerBelongsToCompany(e.WorkerId, companyId))) return [];
            return _attempts.Values.Where(a => a.EnrollmentId == enrollmentId).OrderByDescending(a => a.StartedAt).ToArray();
        }
    }

    public IReadOnlyCollection<EnrollmentTopicResult> GetTopicResults(Guid companyId)
    {
        lock (_lock)
        {
            var workers = _workers.Where(w => w.CompanyId == companyId).Select(w => w.Id).ToHashSet();
            var ids = _enrollments.Where(e => workers.Contains(e.WorkerId)).Select(e => e.Id).ToHashSet();
            return EnrollmentTopicResult.Summarize(_attempts.Values.Where(a => ids.Contains(a.EnrollmentId)));
        }
    }

    public IReadOnlyCollection<PracticePlan> GetPracticePlans(Guid companyId, Guid workerId)
    {
        lock (_lock)
        {
            if (!WorkerBelongsToCompany(workerId, companyId)) return [];
            return _enrollments.Where(e => e.WorkerId == workerId &&
                    e.Status is EnrollmentStatus.Passed or EnrollmentStatus.Failed)
                .Select(e => _attempts.TryGetValue(e.ExamId, out var a) ? PracticePlan.From(a) : null)
                .OfType<PracticePlan>().ToArray();
        }
    }

    public Result<PracticePlan> CompletePractice(Guid companyId, Guid workerId, Guid enrollmentId, PracticeSubmission submission)
    {
        lock (_lock)
        {
            var plan = GetPracticePlans(companyId, workerId).SingleOrDefault(p => p.EnrollmentId == enrollmentId);
            if (plan == null || !plan.IsComplete(submission))
                return Result<PracticePlan>.Failure("Invalid or outdated practice.");
            if (plan.CompletedAt == null)
            {
                plan = plan with { CompletedAt = DateTimeOffset.UtcNow };
                _attempts[plan.ExamId] = _attempts[plan.ExamId] with { PracticeCompletedAt = plan.CompletedAt };
            }
            return Result<PracticePlan>.Success(plan);
        }
    }

    public InMemoryTrainingRepository()
    {
        _scenarios = SeedData.CreateScenarios();
        _courses = SeedData.CreateCourses(_scenarios);
    }

    public IReadOnlyCollection<TrainingScenario> GetScenarios() => _scenarios;

    public IReadOnlyCollection<Course> GetCourses() => _courses;

    public IReadOnlyCollection<Worker> GetWorkers(Guid companyId)
    {
        lock (_lock)
        {
            return _workers
                .Where(worker => worker.CompanyId == companyId)
                .ToList();
        }
    }

    public Worker? GetWorker(Guid companyId, Guid workerId)
    {
        lock (_lock)
        {
            return _workers.SingleOrDefault(worker =>
                worker.Id == workerId &&
                worker.CompanyId == companyId);
        }
    }

    public Worker? GetWorkerByEmail(Guid companyId, string email)
    {
        lock (_lock)
        {
            return _workers.SingleOrDefault(worker =>
                worker.CompanyId == companyId &&
                string.Equals(worker.Email, email.Trim(), StringComparison.OrdinalIgnoreCase));
        }
    }

    public Result<Worker> CreateWorker(Guid companyId, CreateWorkerRequest request)
    {
        var normalizedEmployeeNumber = request.EmployeeNumber.Trim();

        lock (_lock)
        {
            var employeeNumberExists = _workers.Any(worker =>
                worker.CompanyId == companyId &&
                worker.EmployeeNumber == normalizedEmployeeNumber);

            if (employeeNumberExists)
            {
                return Result<Worker>.Failure("Radnik sa ovim brojem zaposlenog vec postoji u kompaniji.");
            }
        }

        var worker = new Worker(
            Guid.NewGuid(),
            companyId,
            request.FirstName.Trim(),
            request.LastName.Trim(),
            request.Email?.Trim() ?? string.Empty,
            normalizedEmployeeNumber,
            request.Department.Trim(),
            DateTimeOffset.UtcNow);

        lock (_lock)
        {
            _workers.Add(worker);
        }

        return Result<Worker>.Success(worker);
    }

    public IReadOnlyCollection<Enrollment> GetEnrollments(Guid companyId, Guid? workerId = null)
    {
        lock (_lock)
        {
            return _enrollments
                .Where(enrollment => workerId == null || enrollment.WorkerId == workerId)
                .Where(enrollment => WorkerBelongsToCompany(enrollment.WorkerId, companyId))
                .ToList();
        }
    }

    public Result<Enrollment> CreateEnrollment(Guid companyId, CreateEnrollmentRequest request)
    {
        lock (_lock)
        {
            if (!WorkerBelongsToCompany(request.WorkerId, companyId))
            {
                return Result<Enrollment>.Failure("Radnik nije pronadjen.");
            }

            var course = _courses.SingleOrDefault(item => item.Id == request.CourseId);
            if (course is null)
            {
                return Result<Enrollment>.Failure("Kurs nije pronadjen.");
            }

            if (!UnityCourses.IsReleased(course.Code))
                return Result<Enrollment>.Failure(UnityCourses.ComingSoon);

            var existingOpenEnrollment = _enrollments.Any(enrollment =>
                enrollment.WorkerId == request.WorkerId &&
                enrollment.CourseId == request.CourseId &&
                enrollment.Status is EnrollmentStatus.Enrolled or EnrollmentStatus.InProgress);

            if (existingOpenEnrollment)
            {
                return Result<Enrollment>.Failure("Radnik vec ima aktivan upis na ovaj kurs.");
            }

            var enrollment = new Enrollment(
                Guid.NewGuid(),
                request.WorkerId,
                request.CourseId,
                CreateExamId(),
                EnrollmentStatus.Enrolled,
                DateTimeOffset.UtcNow,
                request.DueAt,
                null,
                null,
                null,
                Enrollment.StandardPriceCents,
                BillingStatus.Unpaid,
                null);

            _enrollments.Add(enrollment);
            return Result<Enrollment>.Success(enrollment);
        }
    }

    public Result<Enrollment> StartEnrollment(Guid companyId, Guid workerId, Guid enrollmentId)
    {
        lock (_lock)
        {
            if (!WorkerBelongsToCompany(workerId, companyId))
            {
                return Result<Enrollment>.Failure("Radnik nije pronadjen.");
            }

            var enrollmentIndex = _enrollments.FindIndex(enrollment =>
                enrollment.Id == enrollmentId &&
                enrollment.WorkerId == workerId);

            if (enrollmentIndex < 0)
            {
                return Result<Enrollment>.Failure("Upis na kurs nije pronadjen.");
            }

            var enrollment = _enrollments[enrollmentIndex];
            if (!UnityCourses.IsReleased(_courses.Single(course => course.Id == enrollment.CourseId).Code))
                return Result<Enrollment>.Failure(UnityCourses.ComingSoon);
            if (enrollment.Status == EnrollmentStatus.Passed)
            {
                return Result<Enrollment>.Failure("Polozena obuka ne moze ponovo da se pokrene.");
            }

            if (enrollment.Status == EnrollmentStatus.InProgress) return Result<Enrollment>.Success(enrollment);
            var startedEnrollment = enrollment with
            {
                ExamId = CreateExamId(),
                Status = EnrollmentStatus.InProgress,
                CompletedAt = null,
                Score = null,
                DurationMinutes = null
            };
            _enrollments[enrollmentIndex] = startedEnrollment;
            _attempts.Add(startedEnrollment.ExamId, TrainingAttempt.Start(enrollmentId, startedEnrollment.ExamId));

            return Result<Enrollment>.Success(startedEnrollment);
        }
    }

    public Result<EnrollmentCompletionResponse> CompleteEnrollment(Guid companyId, Guid enrollmentId, CompleteTrainingRequest request)
    {
        lock (_lock)
        {
            var enrollmentIndex = _enrollments.FindIndex(enrollment =>
                enrollment.Id == enrollmentId &&
                WorkerBelongsToCompany(enrollment.WorkerId, companyId));

            if (enrollmentIndex < 0)
            {
                return Result<EnrollmentCompletionResponse>.Failure("Upis na kurs nije pronadjen.");
            }

            var enrollment = _enrollments[enrollmentIndex];
            if (enrollment.Status is EnrollmentStatus.Passed or EnrollmentStatus.Failed)
            {
                return Result<EnrollmentCompletionResponse>.Failure("Obuka je vec zavrsena.");
            }

            var course = _courses.Single(course => course.Id == enrollment.CourseId);
            if (!UnityCourses.IsReleased(course.Code))
                return Result<EnrollmentCompletionResponse>.Failure(UnityCourses.ComingSoon);
            if (UnityCourses.HasFieldTest(course.Code))
                return Result<EnrollmentCompletionResponse>.Failure(UnityCourses.FieldTestRequired);
            if (enrollment.Status != EnrollmentStatus.InProgress || request.Score is < 0 or > 100 || request.DurationMinutes is < 1 or > 1440)
                return Result<EnrollmentCompletionResponse>.Failure("Invalid result or inactive attempt.");
            return Finish(enrollmentIndex, enrollment, course, request.Score, request.DurationMinutes);
        }
    }

    private Result<EnrollmentCompletionResponse> Finish(int index, Enrollment enrollment, Course course, int score, int durationMinutes, string? assessmentJson = null)
    {
        if (enrollment.Status == EnrollmentStatus.InProgress)
        {
            var now = DateTimeOffset.UtcNow;
            var passed = score >= course.PassScore;
            enrollment = enrollment with { Status = passed ? EnrollmentStatus.Passed : EnrollmentStatus.Failed,
                Score = score, DurationMinutes = durationMinutes, CompletedAt = now };
            _enrollments[index] = enrollment;
            _attempts[enrollment.ExamId] = _attempts[enrollment.ExamId].Finish(enrollment) with { AssessmentJson = assessmentJson };
            if (passed)
                _certificates.Add(new(enrollment.Id, $"SS-{UnityCourses.CertificatePrefix(course.Code)}-{Guid.NewGuid():N}",
                    enrollment.WorkerId, course.Id, now, now.AddMonths(course.ValidityMonths), CertificateStatus.Active));
        }
        return Result<EnrollmentCompletionResponse>.Success(new(enrollment, _certificates.SingleOrDefault(c => c.Id == enrollment.Id)));
    }

    public Result<EnrollmentCompletionResponse> SubmitFieldTest(Guid companyId, Guid workerId, Guid enrollmentId, string courseCode, FieldTestSubmission submission)
    {
        if (!UnityCourses.HasFieldTest(courseCode) || submission.Assess() is not { } assessment)
            return Result<EnrollmentCompletionResponse>.Failure("Invalid field assessment.");
        lock (_lock)
        {
            var index = _enrollments.FindIndex(e => e.Id == enrollmentId && e.WorkerId == workerId && e.ExamId == submission.ExamId);
            if (index < 0 || !WorkerBelongsToCompany(workerId, companyId))
                return Result<EnrollmentCompletionResponse>.Failure("Training attempt not found.");
            var enrollment = _enrollments[index];
            var course = _courses.Single(c => c.Id == enrollment.CourseId);
            if (course.Code != courseCode || enrollment.Status == EnrollmentStatus.Enrolled)
                return Result<EnrollmentCompletionResponse>.Failure("Start this assignment in My Portal first.");
            return Finish(index, enrollment, course, assessment.Score, submission.DurationMinutes, assessment.Serialize());
        }
    }

    public ResetEnrollmentsResponse ResetEnrollments(Guid companyId)
    {
        lock (_lock)
        {
            var workerIds = _workers
                .Where(worker => worker.CompanyId == companyId)
                .Select(worker => worker.Id)
                .ToHashSet();

            var enrollmentKeys = _enrollments
                .Where(enrollment => workerIds.Contains(enrollment.WorkerId))
                .Select(enrollment => CreateEnrollmentCertificateKey(enrollment.WorkerId, enrollment.CourseId))
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var resetCount = 0;
            for (var index = 0; index < _enrollments.Count; index += 1)
            {
                var enrollment = _enrollments[index];
                if (!workerIds.Contains(enrollment.WorkerId))
                {
                    continue;
                }

                if (enrollment.Status == EnrollmentStatus.InProgress && _attempts.TryGetValue(enrollment.ExamId, out var previous))
                    _attempts[enrollment.ExamId] = previous with { Status = "Reset", CompletedAt = DateTimeOffset.UtcNow };
                _enrollments[index] = enrollment with
                {
                    ExamId = CreateExamId(),
                    Status = EnrollmentStatus.Enrolled,
                    CompletedAt = null,
                    Score = null,
                    DurationMinutes = null
                };
                resetCount += 1;
            }

            var removedCertificateCount = _certificates.RemoveAll(certificate =>
                enrollmentKeys.Contains(CreateEnrollmentCertificateKey(certificate.WorkerId, certificate.CourseId)));

            return new ResetEnrollmentsResponse(resetCount, removedCertificateCount, EnrollmentStatus.Enrolled);
        }
    }

    public Result<EnrollmentCompletionResponse> CompleteExternalExam(string examId, ExternalExamResultRequest request)
    {
        lock (_lock)
        {
            var enrollment = _enrollments.SingleOrDefault(e => e.ExamId == examId?.Trim());
            if (enrollment is null) return Result<EnrollmentCompletionResponse>.Failure("ExamId not found.");
            var course = _courses.Single(c => c.Id == enrollment.CourseId);
            if (!request.MatchesScore(course.PassScore)) return Result<EnrollmentCompletionResponse>.Failure("Inconsistent result.");
            var worker = _workers.Single(w => w.Id == enrollment.WorkerId);
            return CompleteEnrollment(worker.CompanyId, enrollment.Id, new(request.Score, request.DurationMinutes));
        }
    }

    public DashboardSummaryResponse GetDashboardSummary(Guid companyId)
    {
        lock (_lock)
        {
            var workers = _workers
                .Where(worker => worker.CompanyId == companyId)
                .ToList();
            var workerIds = workers.Select(worker => worker.Id).ToHashSet();
            var enrollments = _enrollments
                .Where(enrollment => workerIds.Contains(enrollment.WorkerId))
                .ToList();
            var certificates = _certificates
                .Where(certificate => workerIds.Contains(certificate.WorkerId))
                .ToList();

            return CreateDashboardSummary(_courses.Count, workers.Count, enrollments, certificates);
        }
    }

    public IReadOnlyCollection<Certificate> GetCertificates(Guid companyId)
    {
        lock (_lock)
        {
            return _certificates
                .Where(certificate => WorkerBelongsToCompany(certificate.WorkerId, companyId))
                .ToList();
        }
    }

    public IReadOnlyCollection<Certificate> GetCertificatesForWorker(Guid companyId, Guid workerId)
    {
        lock (_lock)
        {
            if (!WorkerBelongsToCompany(workerId, companyId))
            {
                return Array.Empty<Certificate>();
            }

            return _certificates
                .Where(certificate => certificate.WorkerId == workerId)
                .ToList();
        }
    }

    public Certificate? GetCertificate(Guid companyId, Guid certificateId)
    {
        lock (_lock)
        {
            return _certificates.SingleOrDefault(certificate =>
                certificate.Id == certificateId &&
                WorkerBelongsToCompany(certificate.WorkerId, companyId));
        }
    }

    public CertificateVerificationResponse? VerifyCertificate(string certificateNumber)
    {
        lock (_lock)
        {
            var certificate = _certificates.SingleOrDefault(existingCertificate =>
                existingCertificate.CertificateNumber == certificateNumber.Trim());
            if (certificate is null)
            {
                return null;
            }

            var course = _courses.SingleOrDefault(existingCourse => existingCourse.Id == certificate.CourseId);
            var worker = _workers.SingleOrDefault(existingWorker => existingWorker.Id == certificate.WorkerId);
            if (course is null || worker is null)
            {
                return null;
            }

            var workerName = $"{worker.FirstName} {worker.LastName}".Trim();
            return new CertificateVerificationResponse(
                certificate.CertificateNumber,
                workerName,
                course.NameSr,
                course.NameEn,
                certificate.IssuedAt,
                certificate.ValidUntil,
                certificate.Status);
        }
    }

    private bool WorkerBelongsToCompany(Guid workerId, Guid companyId)
    {
        return _workers.Any(worker => worker.Id == workerId && worker.CompanyId == companyId);
    }

    private static DashboardSummaryResponse CreateDashboardSummary(
        int courseCount,
        int workerCount,
        IReadOnlyCollection<Enrollment> enrollments,
        IReadOnlyCollection<Certificate> certificates)
    {
        var activeEnrollmentCount = enrollments.Count(enrollment =>
            enrollment.Status is EnrollmentStatus.Enrolled or EnrollmentStatus.InProgress);
        var passedEnrollmentCount = enrollments.Count(enrollment => enrollment.Status == EnrollmentStatus.Passed);
        var failedEnrollmentCount = enrollments.Count(enrollment => enrollment.Status == EnrollmentStatus.Failed);
        var scoredEnrollments = enrollments
            .Where(enrollment => enrollment.Score.HasValue)
            .ToList();
        var averageScore = scoredEnrollments.Count == 0 ? 0 : Math.Round(scoredEnrollments.Average(enrollment => enrollment.Score!.Value), 1);
        var completedEnrollmentCount = passedEnrollmentCount + failedEnrollmentCount;
        var passRate = completedEnrollmentCount == 0 ? 0 : Math.Round((double)passedEnrollmentCount / completedEnrollmentCount * 100, 1);
        var now = DateTimeOffset.UtcNow;
        var expiringUntil = now.AddDays(30);
        var activeCertificateCount = certificates.Count(certificate =>
            certificate.Status == CertificateStatus.Active &&
            certificate.ValidUntil >= now);
        var expiringCertificateCount = certificates.Count(certificate =>
            certificate.Status == CertificateStatus.Active &&
            certificate.ValidUntil >= now &&
            certificate.ValidUntil <= expiringUntil);
        var expiredCertificateCount = certificates.Count(certificate =>
            certificate.Status == CertificateStatus.Expired ||
            certificate.ValidUntil < now);

        return new DashboardSummaryResponse(
            courseCount,
            workerCount,
            enrollments.Count,
            activeEnrollmentCount,
            passedEnrollmentCount,
            failedEnrollmentCount,
            certificates.Count,
            activeCertificateCount,
            expiringCertificateCount,
            expiredCertificateCount,
            averageScore,
            passRate,
            Enum.GetValues<EnrollmentStatus>()
                .Select(status => new EnrollmentStatusCountResponse(status, enrollments.Count(enrollment => enrollment.Status == status)))
                .ToList(),
            Enum.GetValues<CertificateStatus>()
                .Select(status => new CertificateStatusCountResponse(status, certificates.Count(certificate => certificate.Status == status)))
                .ToList());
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

