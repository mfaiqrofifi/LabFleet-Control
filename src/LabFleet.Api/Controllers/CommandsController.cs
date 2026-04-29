using LabFleet.Application.Commands;
using Microsoft.AspNetCore.Mvc;

namespace LabFleet.Api.Controllers;

[ApiController]
[Route("api/commands")]
public sealed class CommandsController : ControllerBase
{
    private readonly ICommandService _commandService;

    public CommandsController(ICommandService commandService)
    {
        _commandService = commandService;
    }

    [HttpPost("{id:guid}/ack")]
    [ProducesResponseType(typeof(DeviceCommandResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Acknowledge(Guid id, CancellationToken cancellationToken)
    {
        var command = await _commandService.AcknowledgeCommandAsync(id, cancellationToken);
        return Ok(command);
    }

    [HttpPost("{id:guid}/complete")]
    [ProducesResponseType(typeof(DeviceCommandResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Complete(Guid id, CancellationToken cancellationToken)
    {
        var command = await _commandService.CompleteCommandAsync(id, cancellationToken);
        return Ok(command);
    }

    [HttpPost("{id:guid}/fail")]
    [ProducesResponseType(typeof(DeviceCommandResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Fail(
        Guid id,
        [FromBody] FailCommandRequest request,
        CancellationToken cancellationToken)
    {
        var command = await _commandService.FailCommandAsync(id, request, cancellationToken);
        return Ok(command);
    }
}
