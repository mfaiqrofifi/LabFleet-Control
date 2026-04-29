namespace LabFleet.Application.Audit;

public sealed record AuditEventResponse(
    Guid Id,
    string EntityType,
    Guid EntityId,
    string EventType,
    string Message,
    DateTime CreatedAt);
