namespace LabFleet.Application.Realtime;

public sealed record DeviceLogReceivedNotification(
    Guid DeviceId,
    string SerialNumber,
    string Level,
    string Message,
    DateTime Timestamp);
