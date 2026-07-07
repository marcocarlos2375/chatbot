using System.Net.Http.Json;
using WS.Schatbot.Client.Web.Services;
using WS.Schatbot.Interface.DTO.SystemPrompt;
using WS.Schatbot.Interface.DTO.User;

namespace WS.Schatbot.Client.Web.Areas.Admin.Repository;

public class AdminRepository : IAdminRepository
{
    private readonly AuthorizedHttpClient _http;
    private readonly ILogger<AdminRepository> _logger;

    public AdminRepository(AuthorizedHttpClient http, ILogger<AdminRepository> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<IEnumerable<UserRoleDto>> GetAdminsAsync(CancellationToken cancellationToken = default)
    {
        var result = await _http.Create().GetFromJsonAsync<IEnumerable<UserRoleDto>>("api/user/admins", cancellationToken);
        return result ?? Enumerable.Empty<UserRoleDto>();
    }

    public async Task SetAdminAsync(string userName, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Granting admin to {UserName}", userName);
        var response = await _http.Create().PostAsync($"api/user/{Uri.EscapeDataString(userName)}/admin", null, cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task RevokeAdminAsync(string userName, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Revoking admin from {UserName}", userName);
        var response = await _http.Create().DeleteAsync($"api/user/{Uri.EscapeDataString(userName)}/admin", cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<IEnumerable<SystemPromptDto>> GetAllSystemPromptsAsync(CancellationToken cancellationToken = default)
    {
        var result = await _http.Create().GetFromJsonAsync<IEnumerable<SystemPromptDto>>("api/systemprompt", cancellationToken);
        return result ?? Enumerable.Empty<SystemPromptDto>();
    }

    public async Task<SystemPromptDto> CreateSystemPromptAsync(string name, string content, CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().PostAsJsonAsync("api/systemprompt", new { name, content }, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SystemPromptDto>(cancellationToken: cancellationToken))!;
    }

    public async Task<SystemPromptDto> UpdateSystemPromptAsync(Guid objectId, string name, string content, CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().PutAsJsonAsync($"api/systemprompt/{objectId}", new { name, content }, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SystemPromptDto>(cancellationToken: cancellationToken))!;
    }

    public async Task<SystemPromptDto> ActivateSystemPromptAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().PostAsync($"api/systemprompt/{objectId}/activate", null, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SystemPromptDto>(cancellationToken: cancellationToken))!;
    }
}
