namespace LabFleet.Domain.Entities;

public sealed class DeviceTelemetry
{
    public Guid Id { get; set; }
    public Guid DeviceId { get; set; }
    public Device Device { get; set; } = null!;
    public decimal Temperature { get; set; }
    public decimal? MotorSpeed { get; set; }
    public decimal? Voltage { get; set; }
    public string? ErrorCode { get; set; }
    public DateTime CreatedAt { get; set; }
}
