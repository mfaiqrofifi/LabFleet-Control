namespace LabFleet.Application.Devices;

public sealed record DeviceResponse(
    Guid Id,
    string SerialNumber,
    string Name,
    string Type,
    string Status,
    string FirmwareVersion,
    DateTime? LastHeartbeatAt,
    DateTime CreatedAt);
