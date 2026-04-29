using LabFleet.Application.Audit;
using Microsoft.AspNetCore.Mvc;

namespace LabFleet.Api.Controllers;

[ApiController]
[Route("api/audit-events")]
public sealed class AuditEventsController : ControllerBase
{
    private readonly IAuditEventService _auditEventService;

    public AuditEventsController(IAuditEventService auditEventService)
    {
        _auditEventService = auditEventService;
    }

    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<AuditEventResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAuditEvents(
        [FromQuery] string? entityType,
        [FromQuery] Guid? entityId,
        [FromQuery] string? eventType,
        [FromQuery] int limit = 100,
        CancellationToken cancellationToken = default)
    {
        var auditEvents = await _auditEventService.GetAuditEventsAsync(
            entityType,
            entityId,
            eventType,
            limit,
            cancellationToken);

        return Ok(auditEvents);
    }
}
