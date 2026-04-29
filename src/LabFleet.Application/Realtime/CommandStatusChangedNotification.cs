namespace LabFleet.Application.Realtime;

public sealed record CommandStatusChangedNotification(
    Guid CommandId,
    Guid DeviceId,
    string SerialNumber,
    string CommandType,
    string Status,
    string? FailureReason,
    DateTime Timestamp);
