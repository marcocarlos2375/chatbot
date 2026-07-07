using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WS.Schatbot.Interface.DTO.Ticket;
using WS.Schatbot.Service.Web.Logic.Ticket;

namespace WS.Schatbot.Service.Web.Controller;

[ApiController]
[Route("api/ticket")]
[Authorize]
public class TicketController : ControllerBase
{
    private readonly ITicketLogic _ticketLogic;
    private readonly ILogger<TicketController> _logger;

    public TicketController(ITicketLogic ticketLogic, ILogger<TicketController> logger)
    {
        _ticketLogic = ticketLogic;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken cancellationToken)
    {
        var userName = User.Identity?.Name ?? string.Empty;

        if (User.IsInRole("Admin"))
        {
            _logger.LogDebug("Admin {UserName} requesting all tickets", userName);
            if (page.HasValue)
            {
                var paged = await _ticketLogic.GetAllPagedAsync(page.Value, pageSize ?? 20, cancellationToken);
                return Ok(paged);
            }
            var allTickets = await _ticketLogic.GetAllAsync(cancellationToken);
            return Ok(allTickets);
        }

        var tickets = await _ticketLogic.GetByUserAsync(userName, cancellationToken);
        return Ok(tickets);
    }

    [HttpGet("{objectId:guid}")]
    public async Task<IActionResult> GetById(Guid objectId, CancellationToken cancellationToken)
    {
        var ticket = await _ticketLogic.GetByObjectIdAsync(objectId, cancellationToken);
        if (ticket is null) return NotFound();
        return Ok(ticket);
    }

    [HttpPost]
    [EnableRateLimiting("ticket-create")]
    public async Task<IActionResult> Create([FromBody] TicketCreateRequestDto request, CancellationToken cancellationToken)
    {
        var userName = User.Identity?.Name ?? string.Empty;
        _logger.LogInformation("Creating ticket by {UserName}: {Title}", userName, request.Title);
        var ticket = await _ticketLogic.CreateAsync(request, userName, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { objectId = ticket.ObjectId }, ticket);
    }

    [HttpPut("{objectId:guid}")]
    public async Task<IActionResult> Update(Guid objectId, [FromBody] TicketUpdateRequestDto request, CancellationToken cancellationToken)
    {
        var userName = User.Identity?.Name ?? string.Empty;
        var isAdmin = User.IsInRole("Admin");
        try
        {
            var ticket = await _ticketLogic.UpdateAsync(objectId, request, userName, isAdmin, cancellationToken);
            return Ok(ticket);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    [HttpPatch("{objectId:guid}/status")]
    public async Task<IActionResult> UpdateStatus(Guid objectId, [FromBody] TicketUpdateStatusRequestDto request, CancellationToken cancellationToken)
    {
        var userName = User.Identity?.Name ?? string.Empty;
        var isAdmin = User.IsInRole("Admin");
        try
        {
            var ticket = await _ticketLogic.UpdateStatusAsync(objectId, request.Status, userName, isAdmin, cancellationToken);
            return Ok(ticket);
        }
        catch (UnauthorizedAccessException ex)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message });
        }
    }

    [HttpPatch("{objectId:guid}/assignment")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> UpdateAssignment(Guid objectId, [FromBody] TicketUpdateAssignmentRequestDto request, CancellationToken cancellationToken)
    {
        var userName = User.Identity?.Name ?? string.Empty;
        var ticket = await _ticketLogic.UpdateAssignmentAsync(objectId, request.AssignedDepartment, request.AssignedToEmail, userName, cancellationToken);
        return Ok(ticket);
    }

    [HttpDelete("{objectId:guid}")]
    public async Task<IActionResult> Delete(Guid objectId, CancellationToken cancellationToken)
    {
        var userName = User.Identity?.Name ?? string.Empty;
        await _ticketLogic.DeleteAsync(objectId, userName, cancellationToken);
        return NoContent();
    }

    [HttpPost("classify")]
    [EnableRateLimiting("ai-classify")]
    public async Task<IActionResult> Classify([FromBody] string description, CancellationToken cancellationToken)
    {
        var classification = await _ticketLogic.ClassifyAsync(description, cancellationToken);
        return Ok(classification);
    }
}
