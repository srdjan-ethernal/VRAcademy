namespace VRAcademy.Api.Domain;

// Job roles describe training requirements only. They never grant application permissions.
public sealed record JobRole(Guid Id, Guid CompanyId, string Name, string NormalizedName,
    string RequirementsJson, Guid Revision);

public sealed record TrainingRequirement(Guid CourseId, int Days, bool Practical, DateTimeOffset AddedAt);

public sealed record WorkerPosition(Guid WorkerId, Guid CompanyId, Guid? JobRoleId,
    string Location, DateTimeOffset AssignedAt, Guid Revision);
