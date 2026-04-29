using LabFleet.Application.Realtime;
using LabFleet.Domain.Constants;
using LabFleet.Domain.Entities;
using LabFleet.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace LabFleet.Infrastructure.Monitoring;

public sealed class DeviceOfflineMonitorService : BackgroundService
{
    private const string DeviceOfflineEventType = "DEVICE_OFFLINE";

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<DeviceOfflineMonitorService> _logger;
    private readonly FleetMonitoringOptions _options;

    public DeviceOfflineMonitorService(
        IServiceScopeFactory scopeFactory,
        ILogger<DeviceOfflineMonitorService> logger,
        IOptions<FleetMonitoringOptions> options)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _options = options.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(1, _options.CheckIntervalSeconds));

        using var timer = new PeriodicTimer(interval);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await MarkStaleDevicesOfflineAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Device offline monitor failed.");
            }

            try
            {
                if (!await timer.WaitForNextTickAsync(stoppingToken))
                {
                    break;
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
        }
    }

    private async Task MarkStaleDevicesOfflineAsync(CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var staleBefore = now.AddSeconds(-Math.Max(1, _options.OfflineThresholdSeconds));

        using var scope = _scopeFactory.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<LabFleetDbContext>();
        var realtimeNotifier = scope.ServiceProvider.GetRequiredService<IFleetRealtimeNotifier>();

        var staleDevices = await dbContext.Devices
            .Where(device =>
                device.Status == DeviceStatuses.Online &&
                device.LastHeartbeatAt != null &&
                device.LastHeartbeatAt < staleBefore)
            .ToListAsync(cancellationToken);

        if (staleDevices.Count == 0)
        {
            return;
        }

        foreach (var device in staleDevices)
        {
            device.Status = DeviceStatuses.Offline;

            dbContext.AuditEvents.Add(new AuditEvent
            {
                Id = Guid.NewGuid(),
                EntityType = nameof(Device),
                EntityId = device.Id,
                EventType = DeviceOfflineEventType,
                Message = $"Device '{device.SerialNumber}' is offline.",
                CreatedAt = now
            });
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var device in staleDevices)
        {
            await realtimeNotifier.NotifyDeviceStatusChangedAsync(
                new DeviceStatusChangedNotification(
                    device.Id,
                    device.SerialNumber,
                    device.Status,
                    now),
                cancellationToken);
        }

        _logger.LogInformation("Marked {DeviceCount} stale online device(s) offline.", staleDevices.Count);
    }
}
