using System.Net.Http.Json;
using WS.Schatbot.Client.Web.Services;
using WS.Schatbot.Interface.DTO.Chat;

namespace WS.Schatbot.Client.Web.Areas.Chat.Repository;

public class ChatRepository : IChatRepository
{
    private readonly AuthorizedHttpClient _http;
    private readonly ILogger<ChatRepository> _logger;

    public ChatRepository(AuthorizedHttpClient http, ILogger<ChatRepository> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<ChatSessionDto> SendMessageAsync(Guid? sessionObjectId, string message, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Sending message to API. Session: {SessionId}", sessionObjectId);
        var response = await _http.Create().PostAsJsonAsync("api/chat/message", new { SessionObjectId = sessionObjectId, Message = message }, cancellationToken);
        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<SendMessageResponse>(cancellationToken: cancellationToken);
        return new ChatSessionDto { ObjectId = result!.SessionObjectId };
    }

    private record SendMessageResponse(Guid SessionObjectId);

    public async Task<ChatSessionDto?> GetSessionAsync(Guid sessionObjectId, CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().GetAsync($"api/chat/session/{sessionObjectId}", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ChatSessionDto>(cancellationToken: cancellationToken);
    }

    public async Task<List<ChatSessionSummaryDto>> GetSessionsAsync(CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().GetAsync("api/chat/sessions", cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<List<ChatSessionSummaryDto>>(cancellationToken: cancellationToken) ?? new();
    }

    public async Task DeleteSessionAsync(Guid sessionObjectId, CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().DeleteAsync($"api/chat/session/{sessionObjectId}", cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
