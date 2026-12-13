namespace VRAcademy.Api.Persistence.Entities;

public sealed class ReminderDeliveryEntity
{
    public Guid WorkerId { get; set; }
    public DateOnly SendDate { get; set; }
    public string Status { get; set; } = "Sending";
    public DateTimeOffset? SentAt { get; set; }
}
