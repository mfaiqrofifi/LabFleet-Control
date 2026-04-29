namespace LabFleet.Application.Devices;

public interface IDeviceService
{
    Task<DeviceResponse> CreateAsync(CreateDeviceRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<DeviceResponse>> GetAllAsync(string? status, string? type, CancellationToken cancellationToken = default);
    Task<DeviceResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<DeviceResponse> SendHeartbeatAsync(Guid deviceId, CancellationToken cancellationToken = default);
}
