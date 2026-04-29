using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace LabFleet.Infrastructure.Persistence;

public sealed class DesignTimeLabFleetDbContextFactory : IDesignTimeDbContextFactory<LabFleetDbContext>
{
    private const string DatabaseConnectionEnvironmentVariable = "LABFLEET_DB_CONNECTION";

    public LabFleetDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable(DatabaseConnectionEnvironmentVariable)
            ?? "Host=localhost;Port=5432;Database=labfleet;Username=labfleet;Password=labfleet";

        var options = new DbContextOptionsBuilder<LabFleetDbContext>()
            .UseNpgsql(
                connectionString,
                npgsqlOptions => npgsqlOptions.MigrationsAssembly(typeof(LabFleetDbContext).Assembly.FullName))
            .Options;

        return new LabFleetDbContext(options);
    }
}
