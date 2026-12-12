using Microsoft.Extensions.Options;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Models;

namespace VRAcademy.Api.Services;

public sealed class InMemoryBillingService : IBillingService
{
    private readonly ITrainingRepository _trainingRepository;
    private readonly BillingOptions _billingOptions;

    public InMemoryBillingService(
        ITrainingRepository trainingRepository,
        IOptions<BillingOptions> billingOptions)
    {
        _trainingRepository = trainingRepository;
        _billingOptions = billingOptions.Value;
    }

    public BillingSummaryResponse GetSummary(Guid companyId)
    {
        var workers = _trainingRepository.GetWorkers(companyId).ToDictionary(worker => worker.Id);
        var courses = _trainingRepository.GetCourses().ToDictionary(course => course.Id);
        var items = _trainingRepository.GetEnrollments(companyId)
            .OrderByDescending(enrollment => enrollment.EnrolledAt)
            .Select(enrollment =>
            {
                workers.TryGetValue(enrollment.WorkerId, out var worker);
                courses.TryGetValue(enrollment.CourseId, out var course);
                return new BillingItemResponse(
                    enrollment.Id,
                    enrollment.WorkerId,
                    worker is null ? "-" : $"{worker.FirstName} {worker.LastName}".Trim(),
                    enrollment.CourseId,
                    course?.Code ?? "",
                    course?.NameSr ?? "-",
                    course?.NameEn ?? "-",
                    enrollment.EnrolledAt,
                    enrollment.DueAt,
                    enrollment.PriceCents > 0 ? enrollment.PriceCents : _billingOptions.CoursePriceCents,
                    enrollment.BillingStatus,
                    enrollment.PaidAt);
            })
            .ToList();
        var payments = items
            .Where(item => item.Status == BillingStatus.Paid)
            .Select(item => new PaymentHistoryItemResponse(
                item.EnrollmentId.ToString("D"),
                item.PaidAt ?? item.AssignedAt,
                1,
                item.AmountCents,
                _billingOptions.Currency))
            .OrderByDescending(payment => payment.PaidAt)
            .ToList();

        return new BillingSummaryResponse(
            items.Count,
            items.Count(item => item.Status == BillingStatus.Unpaid),
            items.Count(item => item.Status == BillingStatus.Pending),
            items.Count(item => item.Status == BillingStatus.Paid),
            items.Where(item => item.Status != BillingStatus.Paid).Sum(item => item.AmountCents),
            _billingOptions.Currency,
            false,
            items,
            payments);
    }

    public Task<Result<BillingCheckoutResponse>> CreateCheckoutAsync(
        Guid companyId,
        string customerEmail,
        string applicationBaseUrl,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(Result<BillingCheckoutResponse>.Failure(
            "Stripe placanje zahteva trajnu bazu podataka."));
    }

    public Task<Result<bool>> ProcessWebhookAsync(
        string payload,
        string signature,
        CancellationToken cancellationToken)
    {
        return Task.FromResult(Result<bool>.Failure("Stripe webhook nije dostupan u memorijskom rezimu."));
    }
}
