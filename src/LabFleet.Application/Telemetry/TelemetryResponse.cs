namespace LabFleet.Application.Telemetry;

public sealed record TelemetryResponse(
    Guid Id,
    Guid DeviceId,
    decimal Temperature,
    decimal? MotorSpeed,
    decimal? Voltage,
    string? ErrorCode,
    DateTime CreatedAt);
