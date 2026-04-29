using LabFleet.Application.Commands;
using LabFleet.Application.Common.Exceptions;
using LabFleet.Application.Realtime;
using LabFleet.Domain.Constants;
using LabFleet.Domain.Entities;
using LabFleet.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LabFleet.Infrastructure.Commands;

public sealed class CommandService : ICommandService
{
    private const string CommandCreatedEventType = "COMMAND_CREATED";
    private const string CommandAckedEventType = "COMMAND_ACKED";
    private const string CommandCompletedEventType = "COMMAND_COMPLETED";
    private const string CommandFailedEventType = "COMMAND_FAILED";
    private const int DefaultLimit = 50;
    private const int MaxLimit = 200;

    private static readonly HashSet<string> AllowedCommandTypes = new(StringComparer.Ordinal)
    {
        DeviceCommandTypes.Restart,
        DeviceCommandTypes.Calibrate,
        DeviceCommandTypes.UpdateConfig,
        DeviceCommandTypes.Stop,
        DeviceCommandTypes.RunDiagnostic
    };

    private static readonly HashSet<string> AllowedCommandStatuses = new(StringComparer.Ordinal)
    {
        DeviceCommandStatuses.Pending,
        DeviceCommandStatuses.Sent,
        DeviceCommandStatuses.Acked,
        DeviceCommandStatuses.Completed,
        DeviceCommandStatuses.Failed
    };

    private readonly LabFleetDbContext _dbContext;
    private readonly IFleetRealtimeNotifier _realtimeNotifier;

    public CommandService(
        LabFleetDbContext dbContext,
        IFleetRealtimeNotifier realtimeNotifier)
    {
        _dbContext = dbContext;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task<DeviceCommandResponse> CreateCommandAsync(
        Guid deviceId,
        CreateCommandRequest request,
        CancellationToken cancellationToken = default)
    {
        var commandType = RequireValue(request.CommandType, nameof(request.CommandType));

        if (!AllowedCommandTypes.Contains(commandType))
        {
            throw new ValidationException($"CommandType must be one of: {string.Join(", ", AllowedCommandTypes)}.");
        }

        var device = await _dbContext.Devices
            .FirstOrDefaultAsync(device => device.Id == deviceId, cancellationToken);

        if (device is null)
        {
            throw new NotFoundException($"Device '{deviceId}' was not found.");
        }

        var now = DateTime.UtcNow;
        var command = new DeviceCommand
        {
            Id = Guid.NewGuid(),
            DeviceId = device.Id,
            CommandType = commandType,
            Payload = NormalizeOptional(request.Payload),
            Status = DeviceCommandStatuses.Pending,
            FailureReason = null,
            CreatedAt = now,
            CompletedAt = null
        };

        _dbContext.DeviceCommands.Add(command);
        AddAuditEvent(
            command,
            CommandCreatedEventType,
            $"Command {command.CommandType} created for device {device.SerialNumber}",
            now);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await NotifyCommandStatusChangedAsync(command, device.SerialNumber, now, cancellationToken);

        return ToResponse(command);
    }

    public async Task<IReadOnlyList<DeviceCommandResponse>> GetDeviceCommandsAsync(
        Guid deviceId,
        string? status,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var normalizedStatus = NormalizeOptional(status);
        var normalizedLimit = NormalizeLimit(limit);

        if (normalizedStatus is not null && !AllowedCommandStatuses.Contains(normalizedStatus))
        {
            throw new ValidationException($"Status must be one of: {string.Join(", ", AllowedCommandStatuses)}.");
        }

        var deviceExists = await _dbContext.Devices
            .AnyAsync(device => device.Id == deviceId, cancellationToken);

        if (!deviceExists)
        {
            throw new NotFoundException($"Device '{deviceId}' was not found.");
        }

        var query = _dbContext.DeviceCommands
            .AsNoTracking()
            .Where(command => command.DeviceId == deviceId);

        if (normalizedStatus is not null)
        {
            query = query.Where(command => command.Status == normalizedStatus);
        }

        return await query
            .OrderByDescending(command => command.CreatedAt)
            .Take(normalizedLimit)
            .Select(command => ToResponse(command))
            .ToListAsync(cancellationToken);
    }

    public async Task<DeviceCommandResponse> AcknowledgeCommandAsync(
        Guid commandId,
        CancellationToken cancellationToken = default)
    {
        var command = await GetCommandOrThrowAsync(commandId, cancellationToken);

        if (command.Status != DeviceCommandStatuses.Pending)
        {
            throw new ValidationException($"Only {DeviceCommandStatuses.Pending} commands can be acknowledged. Current status is {command.Status}.");
        }

        command.Status = DeviceCommandStatuses.Acked;
        var now = DateTime.UtcNow;
        AddAuditEvent(command, CommandAckedEventType, $"Command {command.CommandType} acknowledged", now);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await NotifyCommandStatusChangedAsync(command, now, cancellationToken);

        return ToResponse(command);
    }

    public async Task<DeviceCommandResponse> CompleteCommandAsync(
        Guid commandId,
        CancellationToken cancellationToken = default)
    {
        var command = await GetCommandOrThrowAsync(commandId, cancellationToken);

        if (command.Status != DeviceCommandStatuses.Acked)
        {
            throw new ValidationException($"Only {DeviceCommandStatuses.Acked} commands can be completed. Current status is {command.Status}.");
        }

        var now = DateTime.UtcNow;
        command.Status = DeviceCommandStatuses.Completed;
        command.CompletedAt = now;
        AddAuditEvent(command, CommandCompletedEventType, $"Command {command.CommandType} completed", now);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await NotifyCommandStatusChangedAsync(command, now, cancellationToken);

        return ToResponse(command);
    }

    public async Task<DeviceCommandResponse> FailCommandAsync(
        Guid commandId,
        FailCommandRequest request,
        CancellationToken cancellationToken = default)
    {
        var failureReason = RequireValue(request.FailureReason, nameof(request.FailureReason));
        var command = await GetCommandOrThrowAsync(commandId, cancellationToken);

        if (command.Status is not DeviceCommandStatuses.Pending and not DeviceCommandStatuses.Acked)
        {
            throw new ValidationException($"Only {DeviceCommandStatuses.Pending} or {DeviceCommandStatuses.Acked} commands can be failed. Current status is {command.Status}.");
        }

        var now = DateTime.UtcNow;
        command.Status = DeviceCommandStatuses.Failed;
        command.FailureReason = failureReason;
        command.CompletedAt = now;
        AddAuditEvent(command, CommandFailedEventType, $"Command {command.CommandType} failed: {failureReason}", now);

        await _dbContext.SaveChangesAsync(cancellationToken);

        await NotifyCommandStatusChangedAsync(command, now, cancellationToken);

        return ToResponse(command);
    }

    private async Task NotifyCommandStatusChangedAsync(
        DeviceCommand command,
        DateTime timestamp,
        CancellationToken cancellationToken)
    {
        var serialNumber = await _dbContext.Devices
            .Where(device => device.Id == command.DeviceId)
            .Select(device => device.SerialNumber)
            .FirstAsync(cancellationToken);

        await NotifyCommandStatusChangedAsync(command, serialNumber, timestamp, cancellationToken);
    }

    private Task NotifyCommandStatusChangedAsync(
        DeviceCommand command,
        string serialNumber,
        DateTime timestamp,
        CancellationToken cancellationToken)
    {
        return _realtimeNotifier.NotifyCommandStatusChangedAsync(
            new CommandStatusChangedNotification(
                command.Id,
                command.DeviceId,
                serialNumber,
                command.CommandType,
                command.Status,
                command.FailureReason,
                timestamp),
            cancellationToken);
    }

    private async Task<DeviceCommand> GetCommandOrThrowAsync(Guid commandId, CancellationToken cancellationToken)
    {
        var command = await _dbContext.DeviceCommands
            .FirstOrDefaultAsync(command => command.Id == commandId, cancellationToken);

        if (command is null)
        {
            throw new NotFoundException($"Command '{commandId}' was not found.");
        }

        return command;
    }

    private void AddAuditEvent(DeviceCommand command, string eventType, string message, DateTime createdAt)
    {
        _dbContext.AuditEvents.Add(new AuditEvent
        {
            Id = Guid.NewGuid(),
            EntityType = nameof(DeviceCommand),
            EntityId = command.Id,
            EventType = eventType,
            Message = message,
            CreatedAt = createdAt
        });
    }

    private static DeviceCommandResponse ToResponse(DeviceCommand command)
    {
        return new DeviceCommandResponse(
            command.Id,
            command.DeviceId,
            command.CommandType,
            command.Payload,
            command.Status,
            command.FailureReason,
            command.CreatedAt,
            command.CompletedAt);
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
