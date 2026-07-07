using Microsoft.EntityFrameworkCore;
using WS.Schatbot.Service.Web.DataAccess;
using WS.Schatbot.Service.Web.Model.Rag;

namespace WS.Schatbot.Service.Web.Repository.Database;

public class RagDocumentRepository : IRagDocumentRepository
{
    private readonly SchatbotDbContext _dbContext;
    private readonly ILogger<RagDocumentRepository> _logger;

    public RagDocumentRepository(SchatbotDbContext dbContext, ILogger<RagDocumentRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<IEnumerable<RagDocument>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Fetching all RAG documents");
        return await _dbContext.TRagDocument
            .Where(d => d.DeletedAt == null)
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<RagDocument> Items, int TotalCount)> GetAllPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.TRagDocument.Where(d => d.DeletedAt == null).OrderByDescending(d => d.CreatedAt);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    public async Task<RagDocument?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.TRagDocument
            .Include(d => d.Chunks)
            .FirstOrDefaultAsync(d => d.ObjectId == objectId && d.DeletedAt == null, cancellationToken);
    }

    public async Task<RagDocument> CreateAsync(RagDocument document, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating RAG document '{FileName}'", document.FileName);
        _dbContext.TRagDocument.Add(document);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return document;
    }

    public async Task<RagDocument> UpdateAsync(RagDocument document, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating RAG document {ObjectId}", document.ObjectId);
        document.ModifiedAt = DateTime.UtcNow;
        _dbContext.TRagDocument.Update(document);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return document;
    }

    public async Task DeleteAsync(RagDocument document, string deletedBy, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Soft-deleting RAG document {ObjectId}", document.ObjectId);
        document.DeletedBy = deletedBy;
        document.DeletedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<RagChunk>> GetChunksByObjectIdsAsync(IEnumerable<Guid> objectIds, CancellationToken cancellationToken = default)
    {
        var ids = objectIds.ToList();
        _logger.LogDebug("Fetching {Count} chunks by ObjectIds", ids.Count);
        return await _dbContext.TRagChunk
            .Include(c => c.RagDocument)
            .Where(c => ids.Contains(c.ObjectId))
            .ToListAsync(cancellationToken);
    }
}
