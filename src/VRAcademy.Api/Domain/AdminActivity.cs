namespace VRAcademy.Api.Domain;

public sealed record AdminActivity(Guid Id, Guid CompanyId, Guid ActorId, string ActorEmail,
    string Action, Guid? TargetId, DateTimeOffset OccurredAt);
