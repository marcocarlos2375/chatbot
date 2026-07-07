using Microsoft.AspNetCore.SignalR.Client;
using WS.Schatbot.Client.Web.Areas.Chat.Model;
using WS.Schatbot.Client.Web.Areas.Chat.Repository;
using WS.Schatbot.Client.Web.Services;
using WS.Schatbot.Interface.DTO.Chat;
using WS.Schatbot.Interface.SignalR;

namespace WS.Schatbot.Client.Web.Areas.Chat.Logic;

public class ChatPageLogic : IAsyncDisposable
{
    private readonly IChatRepository _chatRepository;
    private readonly IConfiguration _configuration;
    private readonly AuthService _authService;
    private readonly ILogger<ChatPageLogic> _logger;

    private HubConnection? _hubConnection;
    private readonly System.Text.StringBuilder _tokenBuffer = new();

    public Guid? SessionObjectId { get; private set; }
    public List<ChatMessageViewModel> Messages { get; } = new();
    public bool IsStreaming { get; private set; }
    public bool IsWaitingForResponse { get; private set; }
    public bool IsBusy => IsWaitingForResponse || IsStreaming;
    public event Action? StateChanged;

    public ChatPageLogic(IChatRepository chatRepository, IConfiguration configuration, AuthService authService, ILogger<ChatPageLogic> logger)
    {
        _chatRepository = chatRepository;
        _configuration = configuration;
        _authService = authService;
        _logger = logger;
    }

    public async Task InitializeAsync(Guid? existingSessionId = null)
    {
        // Reset state first (scoped service survives across navigations)
        var previousSessionId = SessionObjectId;
        SessionObjectId = null;
        Messages.Clear();
        _tokenBuffer.Clear();
        IsStreaming = false;
        IsWaitingForResponse = false;

        // Leave old SignalR group safely
        if (_hubConnection is not null && previousSessionId.HasValue)
        {
            try { await _hubConnection.InvokeAsync(ChatHubMethods.LeaveSession, previousSessionId.Value.ToString()); }
            catch { /* connection may already be disposed */ }
        }

        if (existingSessionId.HasValue)
        {
            SessionObjectId = existingSessionId;
            var session = await _chatRepository.GetSessionAsync(existingSessionId.Value);
            if (session is not null)
            {
                Messages.AddRange(session.Messages.Select(m => new ChatMessageViewModel
                {
                    ObjectId = m.ObjectId,
                    Role = m.Role,
                    Content = m.Content,
                    CreatedAt = m.CreatedAt
                }));
            }
        }

        // Always create a fresh connection (previous may have been disposed)
        await ConnectSignalRAsync();
    }

    private async Task ConnectSignalRAsync()
    {
        var apiBase = _configuration["ApiBaseUrl"] ?? "https://localhost:7000/";
        var hubUrl = $"{apiBase.TrimEnd('/')}/hubs/chat";

        _hubConnection = new HubConnectionBuilder()
            .WithUrl(hubUrl, options =>
            {
                options.AccessTokenProvider = () => Task.FromResult<string?>(_authService.GetToken());
            })
            .WithAutomaticReconnect()
            .Build();

        _hubConnection.On<ChatStreamChunkDto>(ChatHubMethods.ReceiveStreamChunk, OnReceiveStreamChunk);
        _hubConnection.On<ChatStreamChunkDto>(ChatHubMethods.StreamCompleted, OnStreamCompleted);
        _hubConnection.On<string>(ChatHubMethods.StreamError, OnStreamError);
        _hubConnection.On<ChatToolExecutionDto>(ChatHubMethods.ToolExecuted, OnToolExecuted);

        await _hubConnection.StartAsync();
        _logger.LogInformation("SignalR connected to {HubUrl}", hubUrl);

        if (SessionObjectId.HasValue)
            await _hubConnection.InvokeAsync(ChatHubMethods.JoinSession, SessionObjectId.Value.ToString());
    }

    private void OnReceiveStreamChunk(ChatStreamChunkDto chunk)
    {
        if (chunk.SessionObjectId != SessionObjectId) return;

        if (!IsStreaming)
        {
            IsStreaming = true;
            IsWaitingForResponse = false;
            _tokenBuffer.Clear();
            Messages.Add(new ChatMessageViewModel { Role = "assistant", IsStreaming = true });
        }

        _tokenBuffer.Append(chunk.Token);
        Messages[^1].Content = _tokenBuffer.ToString();
        StateChanged?.Invoke();
    }

    private void OnStreamCompleted(ChatStreamChunkDto chunk)
    {
        if (chunk.SessionObjectId != SessionObjectId) return;

        IsStreaming = false;
        IsWaitingForResponse = false;
        if (Messages.Count > 0 && Messages[^1].IsStreaming)
            Messages[^1].IsStreaming = false;
        StateChanged?.Invoke();
        _logger.LogInformation("Stream completed for session {SessionId}", SessionObjectId);
    }

    private void OnToolExecuted(ChatToolExecutionDto execution)
    {
        if (execution.SessionObjectId != SessionObjectId) return;

        // If the assistant is in the middle of streaming a message, drop a tool card
        // BEFORE that bubble so the assistant's natural-language follow-up text still
        // reads as the latest message. Otherwise just append.
        var insertIndex = (Messages.Count > 0 && Messages[^1].IsStreaming) ? Messages.Count - 1 : Messages.Count;
        Messages.Insert(insertIndex, new ChatMessageViewModel
        {
            Role = "tool",
            Content = execution.Summary,
            ToolName = execution.ToolName,
            ToolPayload = execution.Payload
        });
        StateChanged?.Invoke();
        _logger.LogInformation("Tool executed: {Tool} — {Summary}", execution.ToolName, execution.Summary);
    }

    private void OnStreamError(string error)
    {
        IsStreaming = false;
        IsWaitingForResponse = false;
        _logger.LogError("Stream error for session {SessionId}: {Error}", SessionObjectId, error);
        Messages.Add(new ChatMessageViewModel { Role = "assistant", Content = $"Error: {error}" });
        StateChanged?.Invoke();
    }

    public async Task StopStreamAsync()
    {
        if (!IsStreaming || _hubConnection is null || !SessionObjectId.HasValue) return;

        try
        {
            await _hubConnection.InvokeAsync(ChatHubMethods.StopStream, SessionObjectId.Value.ToString());
            _logger.LogInformation("Stop stream requested for session {SessionId}", SessionObjectId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to send stop stream request");
        }
    }

    public async Task SendMessageAsync(string userInput)
    {
        if (string.IsNullOrWhiteSpace(userInput) || IsBusy) return;

        Messages.Add(new ChatMessageViewModel { Role = "user", Content = userInput });
        IsWaitingForResponse = true;
        StateChanged?.Invoke();

        var isNewSession = !SessionObjectId.HasValue;
        var result = await _chatRepository.SendMessageAsync(SessionObjectId, userInput);

        if (isNewSession)
        {
            SessionObjectId = result.ObjectId;
            if (_hubConnection is not null)
                await _hubConnection.InvokeAsync(ChatHubMethods.JoinSession, SessionObjectId.Value.ToString());
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_hubConnection is not null)
        {
            try
            {
                if (SessionObjectId.HasValue)
                    await _hubConnection.InvokeAsync(ChatHubMethods.LeaveSession, SessionObjectId.Value.ToString());
            }
            catch { /* connection may already be closed */ }
            await _hubConnection.DisposeAsync();
            _hubConnection = null;
        }
    }
}
