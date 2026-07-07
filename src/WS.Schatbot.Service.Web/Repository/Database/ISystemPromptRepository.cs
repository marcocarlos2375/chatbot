using WS.Schatbot.Service.Web.Model.User;

namespace WS.Schatbot.Service.Web.Repository.Database;

public interface ISystemPromptRepository
{
    Task<SystemPrompt?> GetActiveAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<SystemPrompt>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<SystemPrompt> Items, int TotalCount)> GetAllPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    Task<SystemPrompt?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default);
    Task<SystemPrompt> CreateAsync(SystemPrompt prompt, CancellationToken cancellationToken = default);
    Task<SystemPrompt> UpdateAsync(SystemPrompt prompt, CancellationToken cancellationToken = default);
    Task SetActiveAsync(Guid objectId, string modifiedBy, CancellationToken cancellationToken = default);
}
