namespace LabFleet.Domain.Entities;

public sealed class DeviceCommand
{
    public Guid Id { get; set; }
    public Guid DeviceId { get; set; }
    public Device Device { get; set; } = null!;
    public required string CommandType { get; set; }
    public string? Payload { get; set; }
    public required string Status { get; set; }
    public string? FailureReason { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
}
