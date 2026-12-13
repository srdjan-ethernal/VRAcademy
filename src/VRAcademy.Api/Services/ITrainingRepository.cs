using VRAcademy.Api.Domain;
using VRAcademy.Api.Models;

namespace VRAcademy.Api.Services;

public interface ITrainingRepository
{
    IReadOnlyCollection<TrainingScenario> GetScenarios();

    IReadOnlyCollection<Course> GetCourses();

    IReadOnlyCollection<Worker> GetWorkers(Guid companyId);

    Worker? GetWorker(Guid companyId, Guid workerId);

    Worker? GetWorkerByEmail(Guid companyId, string email);

    Result<Worker> CreateWorker(Guid companyId, CreateWorkerRequest request);

    IReadOnlyCollection<Enrollment> GetEnrollments(Guid companyId, Guid? workerId = null);
    IReadOnlyCollection<TrainingAttempt> GetAttempts(Guid companyId, Guid enrollmentId, Guid? workerId);
    IReadOnlyCollection<EnrollmentTopicResult> GetTopicResults(Guid companyId);
    IReadOnlyCollection<PracticePlan> GetPracticePlans(Guid companyId, Guid workerId);
    Result<PracticePlan> CompletePractice(Guid companyId, Guid workerId, Guid enrollmentId, PracticeSubmission submission);

    Result<Enrollment> CreateEnrollment(Guid companyId, CreateEnrollmentRequest request);

    Result<Enrollment> StartEnrollment(Guid companyId, Guid workerId, Guid enrollmentId);

    Result<EnrollmentCompletionResponse> CompleteEnrollment(Guid companyId, Guid enrollmentId, CompleteTrainingRequest request);

    Result<EnrollmentCompletionResponse> SubmitFieldTest(Guid companyId, Guid workerId, Guid enrollmentId, string courseCode, FieldTestSubmission submission);

    Result<EnrollmentCompletionResponse> CompleteExternalExam(string examId, ExternalExamResultRequest request);

    ResetEnrollmentsResponse ResetEnrollments(Guid companyId);

    DashboardSummaryResponse GetDashboardSummary(Guid companyId);

    IReadOnlyCollection<Certificate> GetCertificates(Guid companyId);

    IReadOnlyCollection<Certificate> GetCertificatesForWorker(Guid companyId, Guid workerId);

    Certificate? GetCertificate(Guid companyId, Guid certificateId);

    CertificateVerificationResponse? VerifyCertificate(string certificateNumber);
}

