using LabFleet.Application.Common.Exceptions;
using LabFleet.Application.Logs;
using LabFleet.Application.Realtime;
using LabFleet.Domain.Constants;
using LabFleet.Domain.Entities;
using LabFleet.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LabFleet.Infrastructure.Logs;

public sealed class DeviceLogService : IDeviceLogService
{
    private const string DeviceWarningLoggedEventType = "DEVICE_WARNING_LOGGED";
    private const string DeviceErrorLoggedEventType = "DEVICE_ERROR_LOGGED";
    private const int DefaultLimit = 50;
    private const int MaxLimit = 200;

    private static readonly HashSet<string> AllowedLevels = new(StringComparer.Ordinal)
    {
        DeviceLogLevels.Info,
        DeviceLogLevels.Warning,
        DeviceLogLevels.Error
    };

    private readonly LabFleetDbContext _dbContext;
    private readonly IFleetRealtimeNotifier _realtimeNotifier;

    public DeviceLogService(
        LabFleetDbContext dbContext,
        IFleetRealtimeNotifier realtimeNotifier)
    {
        _dbContext = dbContext;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task<DeviceLogResponse> CreateLogAsync(
        Guid deviceId,
        CreateDeviceLogRequest request,
        CancellationToken cancellationToken = default)
    {
        var level = RequireValue(request.Level, nameof(request.Level));
        var message = RequireValue(request.Message, nameof(request.Message));

        if (!AllowedLevels.Contains(level))
        {
            throw new ValidationException($"Level must be one of: {string.Join(", ", AllowedLevels)}.");
        }

        var device = await _dbContext.Devices
            .FirstOrDefaultAsync(device => device.Id == deviceId, cancellationToken);

        if (device is null)
        {
            throw new NotFoundException($"Device '{deviceId}' was not found.");
        }

        var now = DateTime.UtcNow;
        var deviceLog = new DeviceLog
        {
            Id = Guid.NewGuid(),
            DeviceId = device.Id,
            Level = level,
            Message = message,
            CreatedAt = now
        };

        if (level is DeviceLogLevels.Warning or DeviceLogLevels.Error)
        {
            _dbContext.AuditEvents.Add(new AuditEvent
            {
                Id = Guid.NewGuid(),
                EntityType = nameof(Device),
                EntityId = device.Id,
                EventType = level == DeviceLogLevels.Warning
                    ? DeviceWarningLoggedEventType
                    : DeviceErrorLoggedEventType,
                Message = $"Device {device.SerialNumber} logged {level}: {message}",
                CreatedAt = now
            });
        }

        _dbContext.DeviceLogs.Add(deviceLog);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _realtimeNotifier.NotifyDeviceLogReceivedAsync(
            new DeviceLogReceivedNotification(
                device.Id,
                device.SerialNumber,
                deviceLog.Level,
                deviceLog.Message,
                deviceLog.CreatedAt),
            cancellationToken);

        return ToResponse(deviceLog);
    }

    public async Task<IReadOnlyList<DeviceLogResponse>> GetDeviceLogsAsync(
        Guid deviceId,
        string? level,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var normalizedLevel = NormalizeOptional(level);
        var normalizedLimit = NormalizeLimit(limit);

        if (normalizedLevel is not null && !AllowedLevels.Contains(normalizedLevel))
        {
            throw new ValidationException($"Level must be one of: {string.Join(", ", AllowedLevels)}.");
        }

        var deviceExists = await _dbContext.Devices
            .AnyAsync(device => device.Id == deviceId, cancellationToken);

        if (!deviceExists)
        {
            throw new NotFoundException($"Device '{deviceId}' was not found.");
        }

        var query = _dbContext.DeviceLogs
            .AsNoTracking()
            .Where(log => log.DeviceId == deviceId);

        if (normalizedLevel is not null)
        {
            query = query.Where(log => log.Level == normalizedLevel);
        }

        return await query
            .OrderByDescending(log => log.CreatedAt)
            .Take(normalizedLimit)
            .Select(log => ToResponse(log))
            .ToListAsync(cancellationToken);
    }

    private static DeviceLogResponse ToResponse(DeviceLog log)
    {
        return new DeviceLogResponse(
            log.Id,
            log.DeviceId,
            log.Level,
            log.Message,
            log.CreatedAt);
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

    private static string RequireValue(string? value, string fieldName)
    {
        var normalized = NormalizeOptional(value);

        if (normalized is null)
        {
            throw new ValidationException($"{fieldName} is required.");
        }

        return normalized;
    }

    private static string? NormalizeOptional(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }
}
