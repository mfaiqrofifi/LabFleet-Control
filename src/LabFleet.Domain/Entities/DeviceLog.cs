namespace LabFleet.Domain.Entities;

public sealed class DeviceLog
{
    public Guid Id { get; set; }
    public Guid DeviceId { get; set; }
    public Device Device { get; set; } = null!;
    public required string Level { get; set; }
    public required string Message { get; set; }
    public DateTime CreatedAt { get; set; }
}
