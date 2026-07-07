using WS.Schatbot.Interface.DTO.Common;
using WS.Schatbot.Interface.DTO.SystemPrompt;

namespace WS.Schatbot.Service.Web.Logic.User;

public interface ISystemPromptLogic
{
    Task<SystemPromptDto?> GetActiveAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<SystemPromptDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<PaginatedResultDto<SystemPromptDto>> GetAllPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    Task<SystemPromptDto?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default);
    Task<SystemPromptDto> CreateAsync(string name, string content, string createdBy, CancellationToken cancellationToken = default);
    Task<SystemPromptDto> UpdateAsync(Guid objectId, string name, string content, string modifiedBy, CancellationToken cancellationToken = default);
    Task<SystemPromptDto> SetActiveAsync(Guid objectId, string modifiedBy, CancellationToken cancellationToken = default);
}
