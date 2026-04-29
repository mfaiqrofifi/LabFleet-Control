using LabFleet.Application.Commands;
using LabFleet.Application.Devices;
using LabFleet.Application.Logs;
using LabFleet.Application.Telemetry;
using Microsoft.AspNetCore.Mvc;

namespace LabFleet.Api.Controllers;

[ApiController]
[Route("api/devices")]
public sealed class DevicesController : ControllerBase
{
    private readonly IDeviceService _deviceService;
    private readonly ICommandService _commandService;
    private readonly IDeviceLogService _deviceLogService;
    private readonly ITelemetryService _telemetryService;

    public DevicesController(
        IDeviceService deviceService,
        ICommandService commandService,
        IDeviceLogService deviceLogService,
        ITelemetryService telemetryService)
    {
        _deviceService = deviceService;
        _commandService = commandService;
        _deviceLogService = deviceLogService;
        _telemetryService = telemetryService;
    }

    [HttpPost]
    [ProducesResponseType(typeof(DeviceResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create(
        [FromBody] CreateDeviceRequest request,
        CancellationToken cancellationToken)
    {
        var device = await _deviceService.CreateAsync(request, cancellationToken);

        return CreatedAtAction(
            nameof(GetById),
            new { id = device.Id },
            device);
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<DeviceResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? status,
        [FromQuery] string? type,
        CancellationToken cancellationToken)
    {
        var devices = await _deviceService.GetAllAsync(status, type, cancellationToken);
        return Ok(devices);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(DeviceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var device = await _deviceService.GetByIdAsync(id, cancellationToken);
        return Ok(device);
    }

    [HttpPost("{id:guid}/heartbeat")]
    [ProducesResponseType(typeof(DeviceResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SendHeartbeat(Guid id, CancellationToken cancellationToken)
    {
        var device = await _deviceService.SendHeartbeatAsync(id, cancellationToken);
        return Ok(device);
    }

    [HttpPost("{id:guid}/telemetry")]
    [ProducesResponseType(typeof(TelemetryResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> SubmitTelemetry(
        Guid id,
        [FromBody] CreateTelemetryRequest request,
        CancellationToken cancellationToken)
    {
        var telemetry = await _telemetryService.SubmitTelemetryAsync(id, request, cancellationToken);
        return Ok(telemetry);
    }

    [HttpGet("{id:guid}/telemetry")]
    [ProducesResponseType(typeof(IReadOnlyList<TelemetryResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetTelemetry(
        Guid id,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var telemetry = await _telemetryService.GetTelemetryAsync(id, limit, cancellationToken);
        return Ok(telemetry);
    }

    [HttpPost("{id:guid}/commands")]
    [ProducesResponseType(typeof(DeviceCommandResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateCommand(
        Guid id,
        [FromBody] CreateCommandRequest request,
        CancellationToken cancellationToken)
    {
        var command = await _commandService.CreateCommandAsync(id, request, cancellationToken);
        return Ok(command);
    }

    [HttpGet("{id:guid}/commands")]
    [ProducesResponseType(typeof(IReadOnlyList<DeviceCommandResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetCommands(
        Guid id,
        [FromQuery] string? status,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var commands = await _commandService.GetDeviceCommandsAsync(id, status, limit, cancellationToken);
        return Ok(commands);
    }

    [HttpPost("{id:guid}/logs")]
    [ProducesResponseType(typeof(DeviceLogResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateLog(
        Guid id,
        [FromBody] CreateDeviceLogRequest request,
        CancellationToken cancellationToken)
    {
        var log = await _deviceLogService.CreateLogAsync(id, request, cancellationToken);
        return Ok(log);
    }

    [HttpGet("{id:guid}/logs")]
    [ProducesResponseType(typeof(IReadOnlyList<DeviceLogResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetLogs(
        Guid id,
        [FromQuery] string? level,
        [FromQuery] int limit = 50,
        CancellationToken cancellationToken = default)
    {
        var logs = await _deviceLogService.GetDeviceLogsAsync(id, level, limit, cancellationToken);
        return Ok(logs);
    }
}
