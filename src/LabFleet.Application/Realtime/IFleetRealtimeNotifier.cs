namespace LabFleet.Application.Realtime;

public interface IFleetRealtimeNotifier
{
    Task NotifyDeviceStatusChangedAsync(
        DeviceStatusChangedNotification notification,
        CancellationToken cancellationToken = default);

    Task NotifyTelemetryReceivedAsync(
        TelemetryReceivedNotification notification,
        CancellationToken cancellationToken = default);

    Task NotifyCommandStatusChangedAsync(
        CommandStatusChangedNotification notification,
        CancellationToken cancellationToken = default);

    Task NotifyDeviceLogReceivedAsync(
        DeviceLogReceivedNotification notification,
        CancellationToken cancellationToken = default);
}
