namespace LabFleet.Application.Realtime;

public sealed record TelemetryReceivedNotification(
    Guid DeviceId,
    string SerialNumber,
    decimal Temperature,
    decimal? MotorSpeed,
    decimal? Voltage,
    string? ErrorCode,
    DateTime Timestamp);
