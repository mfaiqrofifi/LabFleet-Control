using LabFleet.Application.Audit;
using LabFleet.Application.Common.Exceptions;
using LabFleet.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace LabFleet.Infrastructure.Audit;

public sealed class AuditEventService : IAuditEventService
{
    private const int DefaultLimit = 100;
    private const int MaxLimit = 500;

    private readonly LabFleetDbContext _dbContext;

    public AuditEventService(LabFleetDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<AuditEventResponse>> GetAuditEventsAsync(
        string? entityType,
        Guid? entityId,
        string? eventType,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var normalizedEntityType = NormalizeOptional(entityType);
        var normalizedEventType = NormalizeOptional(eventType);
        var normalizedLimit = NormalizeLimit(limit);

        var query = _dbContext.AuditEvents
            .AsNoTracking()
            .AsQueryable();

        if (normalizedEntityType is not null)
        {
            query = query.Where(auditEvent => auditEvent.EntityType == normalizedEntityType);
        }

        if (entityId is not null)
        {
            query = query.Where(auditEvent => auditEvent.EntityId == entityId.Value);
        }

        if (normalizedEventType is not null)
        {
            query = query.Where(auditEvent => auditEvent.EventType == normalizedEventType);
        }

        return await query
            .OrderByDescending(auditEvent => auditEvent.CreatedAt)
            .Take(normalizedLimit)
            .Select(auditEvent => new AuditEventResponse(
                auditEvent.Id,
                auditEvent.EntityType,
                auditEvent.EntityId,
                auditEvent.EventType,
                auditEvent.Message,
                auditEvent.CreatedAt))
            .ToListAsync(cancellationToken);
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

    private static string? NormalizeOptional(string? value)
    {
        var normalized = value?.Trim();
        return string.IsNullOrWhiteSpace(normalized) ? null : normalized;
    }
}
