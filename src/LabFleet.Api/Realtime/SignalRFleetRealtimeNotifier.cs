using LabFleet.Api.Hubs;
using LabFleet.Application.Realtime;
using Microsoft.AspNetCore.SignalR;

namespace LabFleet.Api.Realtime;

public sealed class SignalRFleetRealtimeNotifier : IFleetRealtimeNotifier
{
    private readonly IHubContext<FleetHub> _hubContext;

    public SignalRFleetRealtimeNotifier(IHubContext<FleetHub> hubContext)
    {
        _hubContext = hubContext;
    }

    public Task NotifyDeviceStatusChangedAsync(
        DeviceStatusChangedNotification notification,
        CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients.All.SendAsync("DeviceStatusChanged", notification, cancellationToken);
    }

    public Task NotifyTelemetryReceivedAsync(
        TelemetryReceivedNotification notification,
        CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients.All.SendAsync("TelemetryReceived", notification, cancellationToken);
    }

    public Task NotifyCommandStatusChangedAsync(
        CommandStatusChangedNotification notification,
        CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients.All.SendAsync("CommandStatusChanged", notification, cancellationToken);
    }

    public Task NotifyDeviceLogReceivedAsync(
        DeviceLogReceivedNotification notification,
        CancellationToken cancellationToken = default)
    {
        return _hubContext.Clients.All.SendAsync("DeviceLogReceived", notification, cancellationToken);
    }
}
