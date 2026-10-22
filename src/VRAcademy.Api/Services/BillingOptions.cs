namespace VRAcademy.Api.Services;

public sealed class BillingOptions
{
    public const string SectionName = "Billing";

    public int CoursePriceCents { get; set; } = 2999;

    public string Currency { get; set; } = "eur";
}
