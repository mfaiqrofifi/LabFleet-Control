namespace LabFleet.Infrastructure.Monitoring;

public sealed class FleetMonitoringOptions
{
    public const string SectionName = "FleetMonitoring";

    public int OfflineThresholdSeconds { get; set; } = 30;
    public int CheckIntervalSeconds { get; set; } = 10;
}
