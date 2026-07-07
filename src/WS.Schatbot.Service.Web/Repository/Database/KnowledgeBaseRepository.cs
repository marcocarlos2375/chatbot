using Microsoft.EntityFrameworkCore;
using WS.Schatbot.Service.Web.DataAccess;
using WS.Schatbot.Service.Web.Model.KnowledgeBase;

namespace WS.Schatbot.Service.Web.Repository.Database;

public class KnowledgeBaseRepository : IKnowledgeBaseRepository
{
    private readonly SchatbotDbContext _dbContext;
    private readonly ILogger<KnowledgeBaseRepository> _logger;

    public KnowledgeBaseRepository(SchatbotDbContext dbContext, ILogger<KnowledgeBaseRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<IEnumerable<KnowledgeArticle>> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Searching knowledge base with query: {Query}", query);
        var lowerQuery = query.ToLower();
        return await _dbContext.TKnowledgeArticle
            .Where(a => a.DeletedAt == null &&
                        (a.Title.ToLower().Contains(lowerQuery) ||
                         a.Content.ToLower().Contains(lowerQuery) ||
                         a.Tags.ToLower().Contains(lowerQuery)))
            .OrderBy(a => a.Title)
            .Take(20)
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<KnowledgeArticle> Items, int TotalCount)> GetAllPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.TKnowledgeArticle
            .Where(a => a.DeletedAt == null)
            .OrderBy(a => a.Title);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<KnowledgeArticle?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.TKnowledgeArticle
            .FirstOrDefaultAsync(a => a.ObjectId == objectId && a.DeletedAt == null, cancellationToken);
    }

    public async Task<IEnumerable<KnowledgeArticle>> GetByCategoryAsync(string category, CancellationToken cancellationToken = default)
    {
        return await _dbContext.TKnowledgeArticle
            .Where(a => a.Category == category && a.DeletedAt == null)
            .OrderBy(a => a.Title)
            .ToListAsync(cancellationToken);
    }

    public async Task<KnowledgeArticle> CreateAsync(KnowledgeArticle article, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating knowledge article '{Title}'", article.Title);
        _dbContext.TKnowledgeArticle.Add(article);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return article;
    }

    public async Task<KnowledgeArticle> UpdateAsync(KnowledgeArticle article, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating knowledge article {ObjectId}", article.ObjectId);
        article.ModifiedAt = DateTime.UtcNow;
        _dbContext.TKnowledgeArticle.Update(article);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return article;
    }

    public async Task DeleteAsync(KnowledgeArticle article, string deletedBy, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Soft-deleting knowledge article {ObjectId}", article.ObjectId);
        article.DeletedBy = deletedBy;
        article.DeletedAt = DateTime.UtcNow;
        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
