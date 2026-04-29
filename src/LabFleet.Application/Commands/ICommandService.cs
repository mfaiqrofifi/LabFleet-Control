namespace LabFleet.Application.Commands;

public interface ICommandService
{
    Task<DeviceCommandResponse> CreateCommandAsync(
        Guid deviceId,
        CreateCommandRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<DeviceCommandResponse>> GetDeviceCommandsAsync(
        Guid deviceId,
        string? status,
        int limit,
        CancellationToken cancellationToken = default);

    Task<DeviceCommandResponse> AcknowledgeCommandAsync(Guid commandId, CancellationToken cancellationToken = default);
    Task<DeviceCommandResponse> CompleteCommandAsync(Guid commandId, CancellationToken cancellationToken = default);
    Task<DeviceCommandResponse> FailCommandAsync(Guid commandId, FailCommandRequest request, CancellationToken cancellationToken = default);
}
