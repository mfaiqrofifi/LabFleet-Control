namespace LabFleet.Application.Devices;

public sealed record CreateDeviceRequest(
    string? SerialNumber,
    string? Name,
    string? Type,
    string? FirmwareVersion);
