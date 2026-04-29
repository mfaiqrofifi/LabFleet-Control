namespace LabFleet.Application.Logs;

public sealed record CreateDeviceLogRequest(
    string? Level,
    string? Message);
