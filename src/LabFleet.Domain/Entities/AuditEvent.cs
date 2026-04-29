namespace LabFleet.Domain.Entities;

public sealed class AuditEvent
{
    public Guid Id { get; set; }
    public required string EntityType { get; set; }
    public Guid EntityId { get; set; }
    public required string EventType { get; set; }
    public required string Message { get; set; }
    public DateTime CreatedAt { get; set; }
}
