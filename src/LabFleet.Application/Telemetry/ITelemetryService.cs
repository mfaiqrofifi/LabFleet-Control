namespace LabFleet.Application.Telemetry;

public interface ITelemetryService
{
    Task<TelemetryResponse> SubmitTelemetryAsync(
        Guid deviceId,
        CreateTelemetryRequest request,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<TelemetryResponse>> GetTelemetryAsync(
        Guid deviceId,
        int limit,
        CancellationToken cancellationToken = default);
}
