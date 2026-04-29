namespace LabFleet.Domain.Entities;

public sealed class Device
{
    public Guid Id { get; set; }
    public required string SerialNumber { get; set; }
    public required string Name { get; set; }
    public required string Type { get; set; }
    public required string Status { get; set; }
    public required string FirmwareVersion { get; set; }
    public DateTime? LastHeartbeatAt { get; set; }
    public DateTime CreatedAt { get; set; }

    public ICollection<DeviceTelemetry> Telemetries { get; set; } = new List<DeviceTelemetry>();
    public ICollection<DeviceCommand> Commands { get; set; } = new List<DeviceCommand>();
    public ICollection<DeviceLog> Logs { get; set; } = new List<DeviceLog>();
}
