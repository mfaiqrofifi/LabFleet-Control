using LabFleet.Application.Common.Exceptions;
using LabFleet.Application.Realtime;
using LabFleet.Application.Telemetry;
using LabFleet.Domain.Constants;
using LabFleet.Domain.Entities;
using LabFleet.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LabFleet.Infrastructure.Telemetry;

public sealed class TelemetryService : ITelemetryService
{
    private const string DeviceErrorReportedEventType = "DEVICE_ERROR_REPORTED";
    private const string DeviceOnlineEventType = "DEVICE_ONLINE";
    private const int DefaultLimit = 50;
    private const int MaxLimit = 200;

    private readonly LabFleetDbContext _dbContext;
    private readonly IFleetRealtimeNotifier _realtimeNotifier;

    public TelemetryService(
        LabFleetDbContext dbContext,
        IFleetRealtimeNotifier realtimeNotifier)
    {
        _dbContext = dbContext;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task<TelemetryResponse> SubmitTelemetryAsync(
        Guid deviceId,
        CreateTelemetryRequest request,
        CancellationToken cancellationToken = default)
    {
        ValidateTelemetry(request);

        var device = await _dbContext.Devices
            .FirstOrDefaultAsync(device => device.Id == deviceId, cancellationToken);

        if (device is null)
        {
            throw new NotFoundException($"Device '{deviceId}' was not found.");
        }

        var now = DateTime.UtcNow;
        var errorCode = NormalizeOptional(request.ErrorCode);
        var changedToOnline = false;

        var telemetry = new DeviceTelemetry
        {
            Id = Guid.NewGuid(),
            DeviceId = device.Id,
            Temperature = request.Temperature,
            MotorSpeed = request.MotorSpeed,
            Voltage = request.Voltage,
            ErrorCode = errorCode,
            CreatedAt = now
        };

        if (device.Status == DeviceStatuses.Offline)
        {
            changedToOnline = true;
            device.Status = DeviceStatuses.Online;
            device.LastHeartbeatAt = now;

            _dbContext.AuditEvents.Add(new AuditEvent
            {
                Id = Guid.NewGuid(),
                EntityType = nameof(Device),
                EntityId = device.Id,
                EventType = DeviceOnlineEventType,
                Message = $"Device '{device.SerialNumber}' is online.",
                CreatedAt = now
            });
        }

        if (errorCode is not null)
        {
            _dbContext.AuditEvents.Add(new AuditEvent
            {
                Id = Guid.NewGuid(),
                EntityType = nameof(Device),
                EntityId = device.Id,
                EventType = DeviceErrorReportedEventType,
                Message = $"Device {device.SerialNumber} reported error code {errorCode}",
                CreatedAt = now
            });
        }

        _dbContext.DeviceTelemetries.Add(telemetry);

        await _dbContext.SaveChangesAsync(cancellationToken);

        if (changedToOnline)
        {
            await _realtimeNotifier.NotifyDeviceStatusChangedAsync(
                new DeviceStatusChangedNotification(
                    device.Id,
                    device.SerialNumber,
                    device.Status,
                    now),
                cancellationToken);
        }

        await _realtimeNotifier.NotifyTelemetryReceivedAsync(
            new TelemetryReceivedNotification(
                device.Id,
                device.SerialNumber,
                telemetry.Temperature,
                telemetry.MotorSpeed,
                telemetry.Voltage,
                telemetry.ErrorCode,
                telemetry.CreatedAt),
            cancellationToken);

        return ToResponse(telemetry);
    }

    public async Task<IReadOnlyList<TelemetryResponse>> GetTelemetryAsync(
        Guid deviceId,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var normalizedLimit = NormalizeLimit(limit);

        var deviceExists = await _dbContext.Devices
            .AnyAsync(device => device.Id == deviceId, cancellationToken);

        if (!deviceExists)
        {
            throw new NotFoundException($"Device '{deviceId}' was not found.");
        }

        return await _dbContext.DeviceTelemetries
            .AsNoTracking()
            .Where(telemetry => telemetry.DeviceId == deviceId)
            .OrderByDescending(telemetry => telemetry.CreatedAt)
            .Take(normalizedLimit)
            .Select(telemetry => ToResponse(telemetry))
            .ToListAsync(cancellationToken);
    }

    private static void ValidateTelemetry(CreateTelemetryRequest request)
    {
        if (request.Temperature < -50 || request.Temperature > 150)
        {
            throw new ValidationException("Temperature must be between -50 and 150.");
        }

        if (request.MotorSpeed < 0)
        {
            throw new ValidationException("MotorSpeed must be greater than or equal to 0.");
        }

        if (request.Voltage < 0)
        {
            throw new ValidationException("Voltage must be greater than or equal to 0.");
        }
    }

    private static int NormalizeLimit(int limit)
    {
        if (limit <= 0)
        {
            return DefaultLimit;
        }

        if (limit > MaxLimit)
        {
            throw new ValidationException($"Limit must be less than or equal to {MaxLimit}.");
        }

        return limit;
    }

    private static TelemetryResponse ToResponse(DeviceTelemetry telemetry)
    {
        return new TelemetryResponse(
            telemetry.Id,
            telemetry.DeviceId,
            telemetry.Temperature,
            telemetry.MotorSpeed,
            telemetry.Voltage,
            telemetry.ErrorCode,
            telemetry.CreatedAt);
    }

    private static string? NormalizeOptional(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }
}
