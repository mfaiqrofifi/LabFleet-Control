namespace LabFleet.Application.Audit;

public interface IAuditEventService
{
    Task<IReadOnlyList<AuditEventResponse>> GetAuditEventsAsync(
        string? entityType,
        Guid? entityId,
        string? eventType,
        int limit,
        CancellationToken cancellationToken = default);
}
