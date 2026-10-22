namespace VRAcademy.Api.Models;

public sealed record BillingCheckoutResponse(
    string SessionId,
    string CheckoutUrl,
    int ItemCount,
    int AmountCents,
    string Currency);
