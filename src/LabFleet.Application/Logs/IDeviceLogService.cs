namespace LabFleet.Application.Logs;

public interface IDeviceLogService
{
    Task<DeviceLogResponse> CreateLogAsync(
        Guid deviceId,
        CreateDeviceLogRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DeviceLogResponse>> GetDeviceLogsAsync(
        Guid deviceId,
        string? level,
        int limit,
        CancellationToken cancellationToken = default);
}
