using VRAcademy.Api.Models;

namespace VRAcademy.Api.Services;

public interface IBillingService
{
    BillingSummaryResponse GetSummary(Guid companyId);

    Task<Result<BillingCheckoutResponse>> CreateCheckoutAsync(
        Guid companyId,
        string customerEmail,
        string applicationBaseUrl,
        CancellationToken cancellationToken);

    Task<Result<bool>> ProcessWebhookAsync(
        string payload,
        string signature,
        CancellationToken cancellationToken);
}
