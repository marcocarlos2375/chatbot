using Microsoft.EntityFrameworkCore;
using WS.Schatbot.Service.Web.DataAccess;
using WS.Schatbot.Service.Web.Model.User;

namespace WS.Schatbot.Service.Web.Repository.Database;

public class SystemPromptRepository : ISystemPromptRepository
{
    private readonly SchatbotDbContext _dbContext;
    private readonly ILogger<SystemPromptRepository> _logger;

    public SystemPromptRepository(SchatbotDbContext dbContext, ILogger<SystemPromptRepository> logger)
    {
        _dbContext = dbContext;
        _logger = logger;
    }

    public async Task<SystemPrompt?> GetActiveAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.TSystemPrompt
            .FirstOrDefaultAsync(p => p.IsActive && p.DeletedAt == null, cancellationToken);
    }

    public async Task<IEnumerable<SystemPrompt>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.TSystemPrompt
            .Where(p => p.DeletedAt == null)
            .OrderByDescending(p => p.IsActive)
            .ThenByDescending(p => p.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<(IReadOnlyList<SystemPrompt> Items, int TotalCount)> GetAllPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var query = _dbContext.TSystemPrompt.Where(p => p.DeletedAt == null)
            .OrderByDescending(p => p.IsActive).ThenByDescending(p => p.CreatedAt);
        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(cancellationToken);
        return (items, totalCount);
    }

    public async Task<SystemPrompt?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        return await _dbContext.TSystemPrompt
            .FirstOrDefaultAsync(p => p.ObjectId == objectId && p.DeletedAt == null, cancellationToken);
    }

    public async Task<SystemPrompt> CreateAsync(SystemPrompt prompt, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Creating system prompt '{Name}'", prompt.Name);
        _dbContext.TSystemPrompt.Add(prompt);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return prompt;
    }

    public async Task<SystemPrompt> UpdateAsync(SystemPrompt prompt, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Updating system prompt {ObjectId}", prompt.ObjectId);
        prompt.ModifiedAt = DateTime.UtcNow;
        _dbContext.TSystemPrompt.Update(prompt);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return prompt;
    }

    public async Task SetActiveAsync(Guid objectId, string modifiedBy, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Activating system prompt {ObjectId}", objectId);

        var all = await _dbContext.TSystemPrompt
            .Where(p => p.DeletedAt == null)
            .ToListAsync(cancellationToken);

        foreach (var p in all)
        {
            var shouldBeActive = p.ObjectId == objectId;
            if (p.IsActive != shouldBeActive)
            {
                p.IsActive = shouldBeActive;
                p.ModifiedBy = modifiedBy;
                p.ModifiedAt = DateTime.UtcNow;
            }
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
