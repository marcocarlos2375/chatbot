using WS.Schatbot.Service.Web.Model.Chat;

namespace WS.Schatbot.Service.Web.Repository.Database;

public interface IChatRepository
{
    Task<ChatSession?> GetSessionByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default);
    Task<IEnumerable<ChatSession>> GetSessionsByUserAsync(string userName, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<ChatSession> Items, int TotalCount)> GetSessionsByUserPagedAsync(string userName, int page, int pageSize, CancellationToken cancellationToken = default);
    Task<ChatSession> CreateSessionAsync(ChatSession session, CancellationToken cancellationToken = default);
    Task UpdateSessionTitleAsync(long sessionId, string title, CancellationToken cancellationToken = default);
    Task<ChatMessage> AddMessageAsync(ChatMessage message, CancellationToken cancellationToken = default);
    Task<ChatMessage?> GetMessageByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default);
    Task SoftDeleteSessionAsync(Guid objectId, string userName, CancellationToken cancellationToken = default);
    Task<int> CleanupIdleSessionsAsync(DateTime idleThreshold, string deletedBy, CancellationToken cancellationToken = default);
}
