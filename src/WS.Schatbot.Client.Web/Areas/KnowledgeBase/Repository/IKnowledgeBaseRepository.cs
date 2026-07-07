using WS.Schatbot.Interface.DTO.KnowledgeBase;

namespace WS.Schatbot.Client.Web.Areas.KnowledgeBase.Repository;

public interface IKnowledgeBaseRepository
{
    Task<IEnumerable<KnowledgeArticleDto>> SearchAsync(string query, CancellationToken cancellationToken = default);
    Task<KnowledgeArticleDto?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default);
    Task<KnowledgeArticleDto> CreateAsync(KnowledgeArticleCreateRequestDto request, CancellationToken cancellationToken = default);
    Task<KnowledgeArticleDto> UpdateAsync(Guid objectId, KnowledgeArticleUpdateRequestDto request, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid objectId, CancellationToken cancellationToken = default);
}
