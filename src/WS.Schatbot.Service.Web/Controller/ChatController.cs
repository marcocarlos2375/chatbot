using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WS.Schatbot.Service.Web.Logic.Chat;

namespace WS.Schatbot.Service.Web.Controller;

[ApiController]
[Route("api/chat")]
[Authorize]
public class ChatController : ControllerBase
{
    private readonly IChatLogic _chatLogic;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<ChatController> _logger;

    public ChatController(IChatLogic chatLogic, IServiceScopeFactory scopeFactory, ILogger<ChatController> logger)
    {
        _chatLogic = chatLogic;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    [HttpPost("message")]
    [EnableRateLimiting("chat-message")]
    public async Task<IActionResult> SendMessage([FromBody] SendMessageRequest request, CancellationToken cancellationToken)
    {
        var userName = User.Identity?.Name ?? string.Empty;
        _logger.LogInformation("Message received from {UserName} for session {SessionId}", userName, request.SessionObjectId);

        var session = await _chatLogic.GetOrCreateSessionAsync(request.SessionObjectId, userName, cancellationToken);

        var sessionObjectId = session.ObjectId;
        var message = request.Message;

        _ = Task.Run(async () =>
        {
            using var scope = _scopeFactory.CreateScope();
            var chatLogic = scope.ServiceProvider.GetRequiredService<IChatLogic>();
            await chatLogic.ProcessMessageAsync(sessionObjectId, message, userName, CancellationToken.None);
        });

        return Accepted(new { sessionObjectId });
    }

    [HttpGet("sessions")]
    public async Task<IActionResult> GetSessions([FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken cancellationToken)
    {
        var userName = User.Identity?.Name ?? string.Empty;
        if (page.HasValue)
        {
            var paged = await _chatLogic.GetSessionsByUserPagedAsync(userName, page.Value, pageSize ?? 20, cancellationToken);
            return Ok(paged);
        }
        var sessions = await _chatLogic.GetSessionsByUserAsync(userName, cancellationToken);
        return Ok(sessions);
    }

    [HttpDelete("session/{sessionObjectId:guid}")]
    public async Task<IActionResult> DeleteSession(Guid sessionObjectId, CancellationToken cancellationToken)
    {
        var userName = User.Identity?.Name ?? string.Empty;
        await _chatLogic.DeleteSessionAsync(sessionObjectId, userName, cancellationToken);
        return NoContent();
    }

    [HttpGet("session/{sessionObjectId:guid}")]
    public async Task<IActionResult> GetSession(Guid sessionObjectId, CancellationToken cancellationToken)
    {
        var session = await _chatLogic.GetSessionAsync(sessionObjectId, cancellationToken);
        if (session is null) return NotFound();
        return Ok(session);
    }
}

public record SendMessageRequest(Guid? SessionObjectId, [Required] string Message);
