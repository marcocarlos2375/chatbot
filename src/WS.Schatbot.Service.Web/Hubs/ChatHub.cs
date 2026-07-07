using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using WS.Schatbot.Interface.SignalR;
using WS.Schatbot.Service.Web.Services;

namespace WS.Schatbot.Service.Web.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly StreamCancellationService _streamCancellation;
    private readonly ILogger<ChatHub> _logger;

    public ChatHub(StreamCancellationService streamCancellation, ILogger<ChatHub> logger)
    {
        _streamCancellation = streamCancellation;
        _logger = logger;
    }

    public async Task JoinSession(string sessionObjectId)
    {
        var groupName = $"session_{sessionObjectId}";
        await Groups.AddToGroupAsync(Context.ConnectionId, groupName);
        _logger.LogInformation("Client {ConnectionId} joined session group {GroupName}", Context.ConnectionId, groupName);
    }

    public async Task LeaveSession(string sessionObjectId)
    {
        var groupName = $"session_{sessionObjectId}";
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, groupName);
        _logger.LogInformation("Client {ConnectionId} left session group {GroupName}", Context.ConnectionId, groupName);
    }

    public Task StopStream(string sessionObjectId)
    {
        _logger.LogInformation("Client {ConnectionId} requested stop stream for session {SessionId}", Context.ConnectionId, sessionObjectId);
        if (Guid.TryParse(sessionObjectId, out var sessionGuid))
            _streamCancellation.Cancel(sessionGuid);
        return Task.CompletedTask;
    }

    public override Task OnConnectedAsync()
    {
        _logger.LogInformation("SignalR client connected: {ConnectionId} | User: {User}", Context.ConnectionId, Context.User?.Identity?.Name);
        return base.OnConnectedAsync();
    }

    public override Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation("SignalR client disconnected: {ConnectionId}", Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }
}
