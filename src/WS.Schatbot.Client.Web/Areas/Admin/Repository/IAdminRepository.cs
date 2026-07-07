using WS.Schatbot.Interface.DTO.SystemPrompt;
using WS.Schatbot.Interface.DTO.User;

namespace WS.Schatbot.Client.Web.Areas.Admin.Repository;

public interface IAdminRepository
{
    Task<IEnumerable<UserRoleDto>> GetAdminsAsync(CancellationToken cancellationToken = default);
    Task SetAdminAsync(string userName, CancellationToken cancellationToken = default);
    Task RevokeAdminAsync(string userName, CancellationToken cancellationToken = default);
    Task<IEnumerable<SystemPromptDto>> GetAllSystemPromptsAsync(CancellationToken cancellationToken = default);
    Task<SystemPromptDto> CreateSystemPromptAsync(string name, string content, CancellationToken cancellationToken = default);
    Task<SystemPromptDto> UpdateSystemPromptAsync(Guid objectId, string name, string content, CancellationToken cancellationToken = default);
    Task<SystemPromptDto> ActivateSystemPromptAsync(Guid objectId, CancellationToken cancellationToken = default);
}
