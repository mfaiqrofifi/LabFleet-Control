namespace LabFleet.Application.Realtime;

public sealed record DeviceStatusChangedNotification(
    Guid DeviceId,
    string SerialNumber,
    string Status,
    DateTime Timestamp);
