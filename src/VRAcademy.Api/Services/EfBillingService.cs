using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Stripe;
using Stripe.Checkout;
using VRAcademy.Api.Domain;
using VRAcademy.Api.Models;
using VRAcademy.Api.Persistence;
using VRAcademy.Api.Persistence.Entities;

namespace VRAcademy.Api.Services;

public sealed class EfBillingService : IBillingService
{
    private readonly TrainingDbContext _dbContext;
    private readonly StripePaymentOptions _stripeOptions;
    private readonly BillingOptions _billingOptions;
    private readonly ILogger<EfBillingService> _logger;

    public EfBillingService(
        TrainingDbContext dbContext,
        IOptions<StripePaymentOptions> stripeOptions,
        IOptions<BillingOptions> billingOptions,
        ILogger<EfBillingService> logger)
    {
        _dbContext = dbContext;
        _stripeOptions = stripeOptions.Value;
        _billingOptions = billingOptions.Value;
        _logger = logger;
    }

    public BillingSummaryResponse GetSummary(Guid companyId)
    {
        ReleaseExpiredCheckoutSessions(companyId);

        var enrollments = CompanyEnrollments(companyId)
            .AsNoTracking()
            .OrderByDescending(enrollment => enrollment.EnrolledAt)
            .ToList();

        var items = enrollments.Select(ToBillingItem).ToList();
        var payments = enrollments
            .Where(enrollment => enrollment.BillingStatus == BillingStatus.Paid)
            .GroupBy(enrollment => enrollment.StripeCheckoutSessionId ?? $"enrollment:{enrollment.Id:D}")
            .Select(group =>
            {
                var first = group.First();
                return new PaymentHistoryItemResponse(
                    first.StripePaymentIntentId ?? first.StripeCheckoutSessionId ?? first.Id.ToString("D"),
                    group.Max(enrollment => enrollment.PaidAt) ?? first.EnrolledAt,
                    group.Count(),
                    group.Sum(enrollment => enrollment.PriceCents > 0
                        ? enrollment.PriceCents
                        : _billingOptions.CoursePriceCents),
                    NormalizedCurrency);
            })
            .OrderByDescending(payment => payment.PaidAt)
            .ToList();
        return new BillingSummaryResponse(
            items.Count,
            items.Count(item => item.Status == BillingStatus.Unpaid),
            items.Count(item => item.Status == BillingStatus.Pending),
            items.Count(item => item.Status == BillingStatus.Paid),
            items.Where(item => item.Status != BillingStatus.Paid).Sum(item => item.AmountCents),
            NormalizedCurrency,
            IsStripeConfigured,
            items,
            payments);
    }

    public async Task<Result<BillingCheckoutResponse>> CreateCheckoutAsync(
        Guid companyId,
        string customerEmail,
        string applicationBaseUrl,
        CancellationToken cancellationToken)
    {
        if (!IsStripeConfigured)
        {
            return Result<BillingCheckoutResponse>.Failure("Stripe placanje jos nije konfigurisano.");
        }

        ReleaseExpiredCheckoutSessions(companyId);

        var pending = CompanyEnrollments(companyId)
            .Where(enrollment =>
                enrollment.BillingStatus == BillingStatus.Pending &&
                enrollment.StripeCheckoutExpiresAt > DateTimeOffset.UtcNow &&
                enrollment.StripeCheckoutSessionId != null &&
                enrollment.StripeCheckoutUrl != null)
            .OrderByDescending(enrollment => enrollment.StripeCheckoutExpiresAt)
            .ToList();

        var reusableSessionId = pending.FirstOrDefault()?.StripeCheckoutSessionId;
        if (!string.IsNullOrWhiteSpace(reusableSessionId))
        {
            var reusableItems = pending
                .Where(enrollment => enrollment.StripeCheckoutSessionId == reusableSessionId)
                .ToList();
            var firstItem = reusableItems[0];
            return Result<BillingCheckoutResponse>.Success(new BillingCheckoutResponse(
                reusableSessionId,
                firstItem.StripeCheckoutUrl!,
                reusableItems.Count,
                reusableItems.Sum(enrollment => enrollment.PriceCents),
                NormalizedCurrency));
        }

        var unpaid = CompanyEnrollments(companyId)
            .Where(enrollment => enrollment.BillingStatus == BillingStatus.Unpaid)
            .ToList();

        if (unpaid.Count == 0)
        {
            return Result<BillingCheckoutResponse>.Failure("Kompanija nema neplacenih dodeljenih kurseva.");
        }

        foreach (var enrollment in unpaid.Where(enrollment => enrollment.PriceCents <= 0))
        {
            enrollment.PriceCents = _billingOptions.CoursePriceCents;
        }

        var totalAmount = unpaid.Sum(enrollment => enrollment.PriceCents);
        var normalizedBaseUrl = applicationBaseUrl.TrimEnd('/');
        var options = new SessionCreateOptions
        {
            Mode = "payment",
            ClientReferenceId = companyId.ToString("D"),
            CustomerEmail = string.IsNullOrWhiteSpace(customerEmail) ? null : customerEmail,
            SuccessUrl = $"{normalizedBaseUrl}/platform-finance.html?payment=success&session_id={{CHECKOUT_SESSION_ID}}",
            CancelUrl = $"{normalizedBaseUrl}/platform-finance.html?payment=cancelled",
            Locale = "auto",
            Metadata = new Dictionary<string, string>
            {
                ["companyId"] = companyId.ToString("D"),
                ["itemCount"] = unpaid.Count.ToString()
            },
            LineItems = unpaid
                .GroupBy(enrollment => enrollment.PriceCents)
                .Select(group => new SessionLineItemOptions
                {
                    Quantity = group.Count(),
                    PriceData = new SessionLineItemPriceDataOptions
                    {
                        Currency = NormalizedCurrency,
                        UnitAmount = group.Key,
                        ProductData = new SessionLineItemPriceDataProductDataOptions
                        {
                            Name = "VR Academy assigned course",
                            Description = "One assigned VR training course for one employee"
                        }
                    }
                })
                .ToList()
        };

        try
        {
            var sessionService = new SessionService(new StripeClient(_stripeOptions.SecretKey));
            var session = await sessionService.CreateAsync(options, cancellationToken: cancellationToken);
            if (string.IsNullOrWhiteSpace(session.Url))
            {
                return Result<BillingCheckoutResponse>.Failure("Stripe nije vratio adresu za placanje.");
            }

            var expiresAt = new DateTimeOffset(session.ExpiresAt.ToUniversalTime());
            foreach (var enrollment in unpaid)
            {
                enrollment.BillingStatus = BillingStatus.Pending;
                enrollment.StripeCheckoutSessionId = session.Id;
                enrollment.StripeCheckoutUrl = session.Url;
                enrollment.StripeCheckoutExpiresAt = expiresAt;
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
            return Result<BillingCheckoutResponse>.Success(new BillingCheckoutResponse(
                session.Id,
                session.Url,
                unpaid.Count,
                totalAmount,
                NormalizedCurrency));
        }
        catch (StripeException exception)
        {
            _logger.LogError(exception, "Stripe Checkout session creation failed for company {CompanyId}.", companyId);
            return Result<BillingCheckoutResponse>.Failure("Stripe trenutno ne moze da pokrene placanje.");
        }
    }

    public async Task<Result<bool>> ProcessWebhookAsync(
        string payload,
        string signature,
        CancellationToken cancellationToken)
    {
        if (!_stripeOptions.Enabled || string.IsNullOrWhiteSpace(_stripeOptions.WebhookSecret))
        {
            return Result<bool>.Failure("Stripe webhook nije konfigurisan.");
        }

        Stripe.Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(
                payload,
                signature,
                _stripeOptions.WebhookSecret,
                tolerance: 300,
                throwOnApiVersionMismatch: false);
        }
        catch (StripeException exception)
        {
            _logger.LogWarning(exception, "Stripe webhook signature validation failed.");
            return Result<bool>.Failure("Stripe webhook potpis nije ispravan.");
        }

        if (stripeEvent.Data.Object is not Session session)
        {
            return Result<bool>.Success(true);
        }

        if (stripeEvent.Type is "checkout.session.completed" or "checkout.session.async_payment_succeeded")
        {
            return await MarkSessionPaidAsync(session, cancellationToken);
        }

        if (stripeEvent.Type is "checkout.session.expired" or "checkout.session.async_payment_failed")
        {
            var enrollments = _dbContext.Enrollments
                .Where(enrollment =>
                    enrollment.StripeCheckoutSessionId == session.Id &&
                    enrollment.BillingStatus == BillingStatus.Pending)
                .ToList();
            foreach (var enrollment in enrollments)
            {
                ResetCheckout(enrollment);
            }

            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return Result<bool>.Success(true);
    }

    private bool IsStripeConfigured =>
        _stripeOptions.Enabled &&
        !string.IsNullOrWhiteSpace(_stripeOptions.SecretKey) &&
        !string.IsNullOrWhiteSpace(_stripeOptions.WebhookSecret);

    private string NormalizedCurrency => string.IsNullOrWhiteSpace(_billingOptions.Currency)
        ? "eur"
        : _billingOptions.Currency.Trim().ToLowerInvariant();

    private IQueryable<EnrollmentEntity> CompanyEnrollments(Guid companyId)
    {
        return _dbContext.Enrollments
            .Include(enrollment => enrollment.Worker)
            .Include(enrollment => enrollment.Course)
            .Where(enrollment => enrollment.Worker != null && enrollment.Worker.CompanyId == companyId);
    }

    private BillingItemResponse ToBillingItem(EnrollmentEntity enrollment)
    {
        var workerName = enrollment.Worker is null
            ? "-"
            : $"{enrollment.Worker.FirstName} {enrollment.Worker.LastName}".Trim();
        return new BillingItemResponse(
            enrollment.Id,
            enrollment.WorkerId,
            workerName,
            enrollment.CourseId,
            enrollment.Course?.Code ?? "",
            enrollment.Course?.NameSr ?? "-",
            enrollment.Course?.NameEn ?? "-",
            enrollment.EnrolledAt,
            enrollment.DueAt,
            enrollment.PriceCents > 0 ? enrollment.PriceCents : _billingOptions.CoursePriceCents,
            enrollment.BillingStatus,
            enrollment.PaidAt);
    }

    private void ReleaseExpiredCheckoutSessions(Guid companyId)
    {
        var expired = CompanyEnrollments(companyId)
            .Where(enrollment =>
                enrollment.BillingStatus == BillingStatus.Pending &&
                enrollment.StripeCheckoutExpiresAt <= DateTimeOffset.UtcNow)
            .ToList();
        if (expired.Count == 0)
        {
            return;
        }

        foreach (var enrollment in expired)
        {
            ResetCheckout(enrollment);
        }

        _dbContext.SaveChanges();
    }

    private async Task<Result<bool>> MarkSessionPaidAsync(Session session, CancellationToken cancellationToken)
    {
        if (!string.Equals(session.PaymentStatus, "paid", StringComparison.OrdinalIgnoreCase))
        {
            return Result<bool>.Success(true);
        }

        var enrollments = _dbContext.Enrollments
            .Where(enrollment => enrollment.StripeCheckoutSessionId == session.Id)
            .ToList();
        if (enrollments.Count == 0)
        {
            _logger.LogWarning("Stripe session {SessionId} does not match any billing items.", session.Id);
            return Result<bool>.Success(true);
        }

        var expectedAmount = enrollments.Sum(enrollment => enrollment.PriceCents);
        if (session.AmountTotal is not null && session.AmountTotal.Value != expectedAmount)
        {
            _logger.LogError(
                "Stripe session {SessionId} amount mismatch. Expected {ExpectedAmount}, received {ReceivedAmount}.",
                session.Id,
                expectedAmount,
                session.AmountTotal.Value);
            return Result<bool>.Failure("Stripe iznos se ne podudara sa dugovanjem.");
        }

        var paidAt = DateTimeOffset.UtcNow;
        foreach (var enrollment in enrollments)
        {
            enrollment.BillingStatus = BillingStatus.Paid;
            enrollment.PaidAt = paidAt;
            enrollment.StripePaymentIntentId = session.PaymentIntentId;
            enrollment.StripeCheckoutUrl = null;
            enrollment.StripeCheckoutExpiresAt = null;
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
        return Result<bool>.Success(true);
    }

    private static void ResetCheckout(EnrollmentEntity enrollment)
    {
        enrollment.BillingStatus = BillingStatus.Unpaid;
        enrollment.StripeCheckoutSessionId = null;
        enrollment.StripeCheckoutUrl = null;
        enrollment.StripeCheckoutExpiresAt = null;
    }
}
