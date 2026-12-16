namespace VRAcademy.Api.Domain;

public sealed record TrainingCampaign(Guid Id, Guid CompanyId, Guid CreatedBy, string Name,
    DateTimeOffset CreatedAt, DateTimeOffset DueAt, bool Notify, string Currency, int CostCents);

// Link to the original assignment, not to whichever renewal happens to be current later.
public sealed record CampaignEnrollment(Guid CampaignId, Guid EnrollmentId, bool NewAssignment);
