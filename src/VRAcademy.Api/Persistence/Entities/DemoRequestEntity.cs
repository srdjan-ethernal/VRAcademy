using System.ComponentModel.DataAnnotations;

namespace VRAcademy.Api.Persistence.Entities;

public sealed class DemoRequestEntity
{
    public Guid Id { get; set; }
    [MaxLength(100)] public required string FirstName { get; set; }
    [MaxLength(100)] public required string LastName { get; set; }
    [MaxLength(254)] public required string Email { get; set; }
    [MaxLength(150)] public required string Industry { get; set; }
    [MaxLength(200)] public required string Company { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
}
