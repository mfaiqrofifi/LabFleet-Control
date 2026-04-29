namespace LabFleet.Application.Commands;

public sealed record CreateCommandRequest(
    string? CommandType,
    string? Payload);
