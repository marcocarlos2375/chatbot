using WS.Schatbot.Service.Web.Model.KnowledgeBase;

namespace WS.Schatbot.Service.Web.Repository.Database;

public interface IKnowledgeBaseRepository
{
    Task<IEnumerable<KnowledgeArticle>> SearchAsync(string query, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<KnowledgeArticle> Items, int TotalCount)> GetAllPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    Task<KnowledgeArticle?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default);
    Task<IEnumerable<KnowledgeArticle>> GetByCategoryAsync(string category, CancellationToken cancellationToken = default);
    Task<KnowledgeArticle> CreateAsync(KnowledgeArticle article, CancellationToken cancellationToken = default);
    Task<KnowledgeArticle> UpdateAsync(KnowledgeArticle article, CancellationToken cancellationToken = default);
    Task DeleteAsync(KnowledgeArticle article, string deletedBy, CancellationToken cancellationToken = default);
}
