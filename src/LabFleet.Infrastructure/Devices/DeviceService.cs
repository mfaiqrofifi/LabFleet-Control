using LabFleet.Application.Common.Exceptions;
using LabFleet.Application.Devices;
using LabFleet.Application.Realtime;
using LabFleet.Domain.Constants;
using LabFleet.Domain.Entities;
using LabFleet.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LabFleet.Infrastructure.Devices;

public sealed class DeviceService : IDeviceService
{
    private const string DeviceCreatedEventType = "DEVICE_CREATED";
    private const string DeviceOnlineEventType = "DEVICE_ONLINE";
    private static readonly HashSet<string> AllowedDeviceTypes = new(StringComparer.Ordinal)
    {
        DeviceTypes.RobotArm,
        DeviceTypes.LiquidHandler,
        DeviceTypes.Imager,
        DeviceTypes.Incubator,
        DeviceTypes.Sensor
    };

    private static readonly HashSet<string> AllowedDeviceStatuses = new(StringComparer.Ordinal)
    {
        DeviceStatuses.Online,
        DeviceStatuses.Offline,
        DeviceStatuses.Maintenance
    };

    private readonly LabFleetDbContext _dbContext;
    private readonly IFleetRealtimeNotifier _realtimeNotifier;

    public DeviceService(
        LabFleetDbContext dbContext,
        IFleetRealtimeNotifier realtimeNotifier)
    {
        _dbContext = dbContext;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task<DeviceResponse> CreateAsync(
        CreateDeviceRequest request,
        CancellationToken cancellationToken = default)
    {
        var serialNumber = RequireValue(request.SerialNumber, nameof(request.SerialNumber));
        var name = RequireValue(request.Name, nameof(request.Name));
        var type = RequireValue(request.Type, nameof(request.Type));
        var firmwareVersion = RequireValue(request.FirmwareVersion, nameof(request.FirmwareVersion));

        if (!AllowedDeviceTypes.Contains(type))
        {
            throw new ValidationException($"Type must be one of: {string.Join(", ", AllowedDeviceTypes)}.");
        }

        var serialNumberExists = await _dbContext.Devices
            .AnyAsync(device => device.SerialNumber == serialNumber, cancellationToken);

        if (serialNumberExists)
        {
            throw new ConflictException($"Device with serial number '{serialNumber}' already exists.");
        }

        var now = DateTime.UtcNow;
        var device = new Device
        {
            Id = Guid.NewGuid(),
            SerialNumber = serialNumber,
            Name = name,
            Type = type,
            Status = DeviceStatuses.Offline,
            FirmwareVersion = firmwareVersion,
            LastHeartbeatAt = null,
            CreatedAt = now
        };

        var auditEvent = new AuditEvent
        {
            Id = Guid.NewGuid(),
            EntityType = nameof(Device),
            EntityId = device.Id,
            EventType = DeviceCreatedEventType,
            Message = $"Device '{device.SerialNumber}' was created.",
            CreatedAt = now
        };

        _dbContext.Devices.Add(device);
        _dbContext.AuditEvents.Add(auditEvent);

        await _dbContext.SaveChangesAsync(cancellationToken);

        return ToResponse(device);
    }

    public async Task<IReadOnlyList<DeviceResponse>> GetAllAsync(
        string? status,
        string? type,
        CancellationToken cancellationToken = default)
    {
        var normalizedStatus = NormalizeOptional(status);
        var normalizedType = NormalizeOptional(type);

        if (normalizedStatus is not null && !AllowedDeviceStatuses.Contains(normalizedStatus))
        {
            throw new ValidationException($"Status must be one of: {string.Join(", ", AllowedDeviceStatuses)}.");
        }

        if (normalizedType is not null && !AllowedDeviceTypes.Contains(normalizedType))
        {
            throw new ValidationException($"Type must be one of: {string.Join(", ", AllowedDeviceTypes)}.");
        }

        var query = _dbContext.Devices
            .AsNoTracking()
            .AsQueryable();

        if (normalizedStatus is not null)
        {
            query = query.Where(device => device.Status == normalizedStatus);
        }

        if (normalizedType is not null)
        {
            query = query.Where(device => device.Type == normalizedType);
        }

        return await query
            .OrderBy(device => device.SerialNumber)
            .Select(device => ToResponse(device))
            .ToListAsync(cancellationToken);
    }

    public async Task<DeviceResponse> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var device = await _dbContext.Devices
            .AsNoTracking()
            .FirstOrDefaultAsync(device => device.Id == id, cancellationToken);

        if (device is null)
        {
            throw new NotFoundException($"Device '{id}' was not found.");
        }

        return ToResponse(device);
    }

    public async Task<DeviceResponse> SendHeartbeatAsync(Guid deviceId, CancellationToken cancellationToken = default)
    {
        var device = await _dbContext.Devices
            .FirstOrDefaultAsync(device => device.Id == deviceId, cancellationToken);

        if (device is null)
        {
            throw new NotFoundException($"Device '{deviceId}' was not found.");
        }

        var now = DateTime.UtcNow;
        var changedToOnline = false;
        device.LastHeartbeatAt = now;

        if (device.Status == DeviceStatuses.Offline)
        {
            changedToOnline = true;
            device.Status = DeviceStatuses.Online;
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

        return ToResponse(device);
    }

    private static DeviceResponse ToResponse(Device device)
    {
        return new DeviceResponse(
            device.Id,
            device.SerialNumber,
            device.Name,
            device.Type,
            device.Status,
            device.FirmwareVersion,
            device.LastHeartbeatAt,
            device.CreatedAt);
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
