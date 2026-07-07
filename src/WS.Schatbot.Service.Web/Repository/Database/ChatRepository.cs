using Microsoft.EntityFrameworkCore;
using WS.Schatbot.Service.Web.DataAccess;
using WS.Schatbot.Service.Web.Model.Chat;

namespace WS.Schatbot.Service.Web.Repository.Database;

public class ChatRepository : IChatRepository
{
    private readonly SchatbotDbContext _dbContext;
    private readonly ILogger<ChatRepository> _logger;

    public ChatRepository(SchatbotDbContext dbContext, ILogger<ChatRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<ChatSession?> GetSessionByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Loading chat session with ObjectId {ObjectId}", objectId);
        return await _dbContext.TChat
            .Include(s => s.Messages.Where(m => m.DeletedAt == null))
            .FirstOrDefaultAsync(s => s.ObjectId == objectId && s.DeletedAt == null, cancellationToken);
    }

    public async Task<IEnumerable<ChatSession>> GetSessionsByUserAsync(string userName, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Loading chat sessions for user {UserName}", userName);
        return await _dbContext.TChat
            .Where(s => s.CreatedBy == userName && s.DeletedAt == null)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<ChatSession> CreateSessionAsync(ChatSession session, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating new chat session for user {UserName}", session.CreatedBy);
        _dbContext.TChat.Add(session);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return session;
    }

    public async Task UpdateSessionTitleAsync(long sessionId, string title, CancellationToken cancellationToken = default)
    {
        await _dbContext.TChat
            .Where(s => s.Id == sessionId && s.DeletedAt == null)
            .ExecuteUpdateAsync(b => b.SetProperty(s => s.Title, title), cancellationToken);
    }

    public async Task<ChatMessage> AddMessageAsync(ChatMessage message, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Adding message to session {SessionId} with role {Role}", message.FK_ChatSessionId, message.Role);
        _dbContext.TMessage.Add(message);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return message;
    }

    public async Task<ChatMessage?> GetMessageByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.TMessage
            .FirstOrDefaultAsync(m => m.ObjectId == objectId && m.DeletedAt == null, cancellationToken);
    }

    public async Task<(IReadOnlyList<ChatSession> Items, int TotalCount)> GetSessionsByUserPagedAsync(string userName, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Loading paged chat sessions for user {UserName}, page {Page}", userName, page);
        var query = _dbContext.TChat
            .Where(s => s.CreatedBy == userName && s.DeletedAt == null)
            .OrderByDescending(s => s.CreatedAt);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task SoftDeleteSessionAsync(Guid objectId, string userName, CancellationToken cancellationToken = default)
    {
        var session = await _dbContext.TChat
            .FirstOrDefaultAsync(s => s.ObjectId == objectId && s.DeletedAt == null, cancellationToken)
            ?? throw new KeyNotFoundException($"Chat session {objectId} not found.");

        session.DeletedAt = DateTime.UtcNow;
        session.DeletedBy = userName;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<int> CleanupIdleSessionsAsync(DateTime idleThreshold, string deletedBy, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        return await _dbContext.TChat
            .Where(s => s.DeletedAt == null && s.CreatedAt < idleThreshold)
            .Where(s => !s.Messages.Any(m => m.DeletedAt == null && m.CreatedAt >= idleThreshold))
            .ExecuteUpdateAsync(s => s
                .SetProperty(c => c.DeletedAt, now)
                .SetProperty(c => c.DeletedBy, deletedBy),
                cancellationToken);
    }
}
