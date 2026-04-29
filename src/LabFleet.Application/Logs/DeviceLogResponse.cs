namespace LabFleet.Application.Logs;

public sealed record DeviceLogResponse(
    Guid Id,
    Guid DeviceId,
    string Level,
    string Message,
    DateTime CreatedAt);
