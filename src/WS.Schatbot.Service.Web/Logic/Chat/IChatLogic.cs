using WS.Schatbot.Interface.DTO.Chat;
using WS.Schatbot.Interface.DTO.Common;

namespace WS.Schatbot.Service.Web.Logic.Chat;

public interface IChatLogic
{
    Task<ChatSessionDto> GetOrCreateSessionAsync(Guid? sessionObjectId, string userName, CancellationToken cancellationToken = default);
    Task<ChatSessionDto?> GetSessionAsync(Guid sessionObjectId, CancellationToken cancellationToken = default);
    Task<IEnumerable<ChatSessionSummaryDto>> GetSessionsByUserAsync(string userName, CancellationToken cancellationToken = default);
    Task<PaginatedResultDto<ChatSessionSummaryDto>> GetSessionsByUserPagedAsync(string userName, int page, int pageSize, CancellationToken cancellationToken = default);
    Task ProcessMessageAsync(Guid sessionObjectId, string userMessage, string userName, CancellationToken cancellationToken = default);
    Task DeleteSessionAsync(Guid sessionObjectId, string userName, CancellationToken cancellationToken = default);
}
