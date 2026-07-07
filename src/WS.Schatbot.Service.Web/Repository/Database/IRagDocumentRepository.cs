using WS.Schatbot.Service.Web.Model.Rag;

namespace WS.Schatbot.Service.Web.Repository.Database;

public interface IRagDocumentRepository
{
    Task<IEnumerable<RagDocument>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<RagDocument> Items, int TotalCount)> GetAllPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    Task<RagDocument?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default);
    Task<RagDocument> CreateAsync(RagDocument document, CancellationToken cancellationToken = default);
    Task<RagDocument> UpdateAsync(RagDocument document, CancellationToken cancellationToken = default);
    Task DeleteAsync(RagDocument document, string deletedBy, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<RagChunk>> GetChunksByObjectIdsAsync(IEnumerable<Guid> objectIds, CancellationToken cancellationToken = default);
}
