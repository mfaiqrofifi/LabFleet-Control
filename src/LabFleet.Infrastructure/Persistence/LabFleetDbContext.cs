using LabFleet.Domain.Constants;
using LabFleet.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LabFleet.Infrastructure.Persistence;

public sealed class LabFleetDbContext : DbContext
{
    public LabFleetDbContext(DbContextOptions<LabFleetDbContext> options)
        : base(options)
    {
    }

    public DbSet<Device> Devices => Set<Device>();
    public DbSet<DeviceTelemetry> DeviceTelemetries => Set<DeviceTelemetry>();
    public DbSet<DeviceCommand> DeviceCommands => Set<DeviceCommand>();
    public DbSet<DeviceLog> DeviceLogs => Set<DeviceLog>();
    public DbSet<AuditEvent> AuditEvents => Set<AuditEvent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        ConfigureDevices(modelBuilder);
        ConfigureDeviceTelemetries(modelBuilder);
        ConfigureDeviceCommands(modelBuilder);
        ConfigureDeviceLogs(modelBuilder);
        ConfigureAuditEvents(modelBuilder);
        SeedDevices(modelBuilder);
    }

    private static void ConfigureDevices(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Device>(entity =>
        {
            entity.ToTable("Devices");

            entity.HasKey(device => device.Id);

            entity.Property(device => device.SerialNumber)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(device => device.SerialNumber)
                .IsUnique();

            entity.Property(device => device.Name)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(device => device.Type)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(device => device.Status)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(device => device.FirmwareVersion)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(device => device.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();

            entity.HasMany(device => device.Telemetries)
                .WithOne(telemetry => telemetry.Device)
                .HasForeignKey(telemetry => telemetry.DeviceId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(device => device.Commands)
                .WithOne(command => command.Device)
                .HasForeignKey(command => command.DeviceId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasMany(device => device.Logs)
                .WithOne(log => log.Device)
                .HasForeignKey(log => log.DeviceId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_Devices_Type",
                    $"\"Type\" IN ('{DeviceTypes.RobotArm}', '{DeviceTypes.LiquidHandler}', '{DeviceTypes.Imager}', '{DeviceTypes.Incubator}', '{DeviceTypes.Sensor}')");

                table.HasCheckConstraint(
                    "CK_Devices_Status",
                    $"\"Status\" IN ('{DeviceStatuses.Online}', '{DeviceStatuses.Offline}', '{DeviceStatuses.Maintenance}')");
            });
        });
    }

    private static void ConfigureDeviceTelemetries(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DeviceTelemetry>(entity =>
        {
            entity.ToTable("DeviceTelemetries");

            entity.HasKey(telemetry => telemetry.Id);

            entity.Property(telemetry => telemetry.Temperature)
                .HasPrecision(10, 2)
                .IsRequired();

            entity.Property(telemetry => telemetry.MotorSpeed)
                .HasPrecision(10, 2);

            entity.Property(telemetry => telemetry.Voltage)
                .HasPrecision(10, 2);

            entity.Property(telemetry => telemetry.ErrorCode)
                .HasMaxLength(100);

            entity.Property(telemetry => telemetry.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();

            entity.HasIndex(telemetry => new { telemetry.DeviceId, telemetry.CreatedAt });
        });
    }

    private static void ConfigureDeviceCommands(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DeviceCommand>(entity =>
        {
            entity.ToTable("DeviceCommands");

            entity.HasKey(command => command.Id);

            entity.Property(command => command.CommandType)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(command => command.Payload)
                .HasColumnType("jsonb");

            entity.Property(command => command.Status)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(command => command.FailureReason)
                .HasMaxLength(500);

            entity.Property(command => command.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();

            entity.HasIndex(command => new { command.DeviceId, command.CreatedAt });

            entity.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_DeviceCommands_CommandType",
                    $"\"CommandType\" IN ('{DeviceCommandTypes.Restart}', '{DeviceCommandTypes.Calibrate}', '{DeviceCommandTypes.UpdateConfig}', '{DeviceCommandTypes.Stop}', '{DeviceCommandTypes.RunDiagnostic}')");

                table.HasCheckConstraint(
                    "CK_DeviceCommands_Status",
                    $"\"Status\" IN ('{DeviceCommandStatuses.Pending}', '{DeviceCommandStatuses.Sent}', '{DeviceCommandStatuses.Acked}', '{DeviceCommandStatuses.Completed}', '{DeviceCommandStatuses.Failed}')");
            });
        });
    }

    private static void ConfigureDeviceLogs(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DeviceLog>(entity =>
        {
            entity.ToTable("DeviceLogs");

            entity.HasKey(log => log.Id);

            entity.Property(log => log.Level)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(log => log.Message)
                .HasMaxLength(2000)
                .IsRequired();

            entity.Property(log => log.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();

            entity.HasIndex(log => new { log.DeviceId, log.CreatedAt });

            entity.ToTable(table =>
            {
                table.HasCheckConstraint(
                    "CK_DeviceLogs_Level",
                    $"\"Level\" IN ('{DeviceLogLevels.Info}', '{DeviceLogLevels.Warning}', '{DeviceLogLevels.Error}')");
            });
        });
    }

    private static void ConfigureAuditEvents(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditEvent>(entity =>
        {
            entity.ToTable("AuditEvents");

            entity.HasKey(auditEvent => auditEvent.Id);

            entity.Property(auditEvent => auditEvent.EntityType)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(auditEvent => auditEvent.EventType)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(auditEvent => auditEvent.Message)
                .HasMaxLength(2000)
                .IsRequired();

            entity.Property(auditEvent => auditEvent.CreatedAt)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .IsRequired();

            entity.HasIndex(auditEvent => new { auditEvent.EntityType, auditEvent.EntityId });
            entity.HasIndex(auditEvent => auditEvent.CreatedAt);
        });
    }

    private static void SeedDevices(ModelBuilder modelBuilder)
    {
        var createdAt = new DateTime(2026, 04, 29, 0, 0, 0, DateTimeKind.Utc);

        modelBuilder.Entity<Device>().HasData(
            new Device
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                SerialNumber = "ROBOT-ARM-001",
                Name = "Alpha Robot Arm",
                Type = DeviceTypes.RobotArm,
                Status = DeviceStatuses.Offline,
                FirmwareVersion = "1.0.0",
                LastHeartbeatAt = null,
                CreatedAt = createdAt
            },
            new Device
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                SerialNumber = "LIQUID-HANDLER-001",
                Name = "Liquid Handler Unit",
                Type = DeviceTypes.LiquidHandler,
                Status = DeviceStatuses.Offline,
                FirmwareVersion = "1.0.0",
                LastHeartbeatAt = null,
                CreatedAt = createdAt
            },
            new Device
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                SerialNumber = "IMAGER-001",
                Name = "Imaging Station",
                Type = DeviceTypes.Imager,
                Status = DeviceStatuses.Offline,
                FirmwareVersion = "1.0.0",
                LastHeartbeatAt = null,
                CreatedAt = createdAt
            });
    }
}
