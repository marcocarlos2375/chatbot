using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WS.Schatbot.Service.Web.Logic.User;

namespace WS.Schatbot.Service.Web.Controller;

[ApiController]
[Route("api/systemprompt")]
[Authorize]
public class SystemPromptController : ControllerBase
{
    private readonly ISystemPromptLogic _systemPromptLogic;
    private readonly ILogger<SystemPromptController> _logger;

    public SystemPromptController(ISystemPromptLogic systemPromptLogic, ILogger<SystemPromptController> logger)
    {
        _systemPromptLogic = systemPromptLogic;
        _logger = logger;
    }

    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAll([FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken cancellationToken)
    {
        if (page.HasValue)
        {
            var paged = await _systemPromptLogic.GetAllPagedAsync(page.Value, pageSize ?? 20, cancellationToken);
            return Ok(paged);
        }
        var prompts = await _systemPromptLogic.GetAllAsync(cancellationToken);
        return Ok(prompts);
    }

    [HttpGet("active")]
    public async Task<IActionResult> GetActive(CancellationToken cancellationToken)
    {
        var prompt = await _systemPromptLogic.GetActiveAsync(cancellationToken);
        if (prompt is null) return NotFound();
        return Ok(prompt);
    }

    [HttpGet("{objectId:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetById(Guid objectId, CancellationToken cancellationToken)
    {
        var prompt = await _systemPromptLogic.GetByObjectIdAsync(objectId, cancellationToken);
        if (prompt is null) return NotFound();
        return Ok(prompt);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create([FromBody] SystemPromptCreateRequest request, CancellationToken cancellationToken)
    {
        var userName = User.Identity?.Name ?? string.Empty;
        var prompt = await _systemPromptLogic.CreateAsync(request.Name, request.Content, userName, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { objectId = prompt.ObjectId }, prompt);
    }

    [HttpPut("{objectId:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(Guid objectId, [FromBody] SystemPromptUpdateRequest request, CancellationToken cancellationToken)
    {
        var userName = User.Identity?.Name ?? string.Empty;
        var prompt = await _systemPromptLogic.UpdateAsync(objectId, request.Name, request.Content, userName, cancellationToken);
        return Ok(prompt);
    }

    [HttpPost("{objectId:guid}/activate")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Activate(Guid objectId, CancellationToken cancellationToken)
    {
        var userName = User.Identity?.Name ?? string.Empty;
        _logger.LogInformation("Activating system prompt {ObjectId} by {UserName}", objectId, userName);
        var prompt = await _systemPromptLogic.SetActiveAsync(objectId, userName, cancellationToken);
        return Ok(prompt);
    }
}

public record SystemPromptCreateRequest([Required] string Name, [Required] string Content);
public record SystemPromptUpdateRequest([Required] string Name, [Required] string Content);
