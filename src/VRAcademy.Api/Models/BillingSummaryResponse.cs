using VRAcademy.Api.Domain;

namespace VRAcademy.Api.Models;

public sealed record BillingSummaryResponse(
    int AssignedCourseCount,
    int UnpaidCourseCount,
    int PendingCourseCount,
    int PaidCourseCount,
    int OutstandingAmountCents,
    string Currency,
    bool StripeConfigured,
    IReadOnlyCollection<BillingItemResponse> Items);

public sealed record BillingItemResponse(
    Guid EnrollmentId,
    Guid WorkerId,
    string WorkerName,
    Guid CourseId,
    string CourseNameSr,
    string CourseNameEn,
    DateTimeOffset AssignedAt,
    DateTimeOffset? DueAt,
    int AmountCents,
    BillingStatus Status,
    DateTimeOffset? PaidAt);
