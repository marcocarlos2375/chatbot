using WS.Schatbot.Interface.DTO.Common;
using WS.Schatbot.Interface.DTO.KnowledgeBase;

namespace WS.Schatbot.Service.Web.Logic.KnowledgeBase;

public interface IKnowledgeBaseLogic
{
    Task<IEnumerable<KnowledgeArticleDto>> SearchAsync(string query, CancellationToken cancellationToken = default);
    Task<PaginatedResultDto<KnowledgeArticleDto>> GetAllPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    Task<KnowledgeArticleDto?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default);
    Task<KnowledgeArticleDto> CreateAsync(KnowledgeArticleCreateRequestDto request, string createdBy, CancellationToken cancellationToken = default);
    Task<KnowledgeArticleDto> UpdateAsync(Guid objectId, KnowledgeArticleUpdateRequestDto request, string modifiedBy, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid objectId, string deletedBy, CancellationToken cancellationToken = default);
}
