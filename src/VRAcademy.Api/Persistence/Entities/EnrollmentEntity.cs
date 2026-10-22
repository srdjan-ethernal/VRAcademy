using VRAcademy.Api.Domain;

namespace VRAcademy.Api.Persistence.Entities;

public sealed class EnrollmentEntity
{
    public Guid Id { get; set; }

    public Guid WorkerId { get; set; }

    public Guid CourseId { get; set; }

    public string ExamId { get; set; } = string.Empty;

    public EnrollmentStatus Status { get; set; }

    public DateTimeOffset EnrolledAt { get; set; }

    public DateTimeOffset? DueAt { get; set; }

    public DateTimeOffset? CompletedAt { get; set; }

    public int? Score { get; set; }

    public int? DurationMinutes { get; set; }

    public int PriceCents { get; set; } = 2999;

    public BillingStatus BillingStatus { get; set; } = BillingStatus.Unpaid;

    public DateTimeOffset? PaidAt { get; set; }

    public string? StripeCheckoutSessionId { get; set; }

    public string? StripeCheckoutUrl { get; set; }

    public DateTimeOffset? StripeCheckoutExpiresAt { get; set; }

    public string? StripePaymentIntentId { get; set; }

    public WorkerEntity? Worker { get; set; }

    public CourseEntity? Course { get; set; }
}

