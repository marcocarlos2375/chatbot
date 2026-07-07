using WS.Schatbot.Interface.DTO.Chat;

namespace WS.Schatbot.Client.Web.Areas.Chat.Repository;

public interface IChatRepository
{
    Task<ChatSessionDto> SendMessageAsync(Guid? sessionObjectId, string message, CancellationToken cancellationToken = default);
    Task<ChatSessionDto?> GetSessionAsync(Guid sessionObjectId, CancellationToken cancellationToken = default);
    Task<List<ChatSessionSummaryDto>> GetSessionsAsync(CancellationToken cancellationToken = default);
    Task DeleteSessionAsync(Guid sessionObjectId, CancellationToken cancellationToken = default);
}
