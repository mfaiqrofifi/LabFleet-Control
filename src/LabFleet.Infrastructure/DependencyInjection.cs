using LabFleet.Application.Audit;
using LabFleet.Application.Commands;
using LabFleet.Application.Devices;
using LabFleet.Application.Logs;
using LabFleet.Application.Telemetry;
using LabFleet.Infrastructure.Audit;
using LabFleet.Infrastructure.Commands;
using LabFleet.Infrastructure.Devices;
using LabFleet.Infrastructure.Logs;
using LabFleet.Infrastructure.Monitoring;
using LabFleet.Infrastructure.Persistence;
using LabFleet.Infrastructure.Telemetry;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace LabFleet.Infrastructure;

public static class DependencyInjection
{
    private const string DatabaseConnectionEnvironmentVariable = "LABFLEET_DB_CONNECTION";

    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration[DatabaseConnectionEnvironmentVariable]
            ?? configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"Database connection string is not configured. Set {DatabaseConnectionEnvironmentVariable} or ConnectionStrings:DefaultConnection.");
        }

        services.AddDbContext<LabFleetDbContext>(options =>
            options.UseNpgsql(
                connectionString,
                npgsqlOptions => npgsqlOptions.MigrationsAssembly(typeof(LabFleetDbContext).Assembly.FullName)));

        services.Configure<FleetMonitoringOptions>(
            configuration.GetSection(FleetMonitoringOptions.SectionName));

        services.AddScoped<IAuditEventService, AuditEventService>();
        services.AddScoped<ICommandService, CommandService>();
        services.AddScoped<IDeviceService, DeviceService>();
        services.AddScoped<IDeviceLogService, DeviceLogService>();
        services.AddScoped<ITelemetryService, TelemetryService>();
        services.AddHostedService<DeviceOfflineMonitorService>();

        return services;
    }
}
