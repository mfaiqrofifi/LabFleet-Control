namespace LabFleet.Application.Telemetry;

public sealed record CreateTelemetryRequest(
    decimal Temperature,
    decimal? MotorSpeed,
    decimal? Voltage,
    string? ErrorCode);
