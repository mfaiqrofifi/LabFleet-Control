namespace LabFleet.Application.Commands;

public sealed record DeviceCommandResponse(
    Guid Id,
    Guid DeviceId,
    string CommandType,
    string? Payload,
    string Status,
    string? FailureReason,
    DateTime CreatedAt,
    DateTime? CompletedAt);
