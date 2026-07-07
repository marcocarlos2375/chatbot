using System.Net.Http.Json;
using WS.Schatbot.Client.Web.Services;
using WS.Schatbot.Interface.DTO.KnowledgeBase;

namespace WS.Schatbot.Client.Web.Areas.KnowledgeBase.Repository;

public class KnowledgeBaseRepository : IKnowledgeBaseRepository
{
    private readonly AuthorizedHttpClient _http;
    private readonly ILogger<KnowledgeBaseRepository> _logger;

    public KnowledgeBaseRepository(AuthorizedHttpClient http, ILogger<KnowledgeBaseRepository> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<IEnumerable<KnowledgeArticleDto>> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Searching KB: {Query}", query);
        var result = await _http.Create().GetFromJsonAsync<IEnumerable<KnowledgeArticleDto>>($"api/kb/search?q={Uri.EscapeDataString(query)}", cancellationToken);
        return result ?? Enumerable.Empty<KnowledgeArticleDto>();
    }

    public async Task<KnowledgeArticleDto?> GetByObjectIdAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        var response = await _http.Create().GetAsync($"api/kb/{objectId}", cancellationToken);
        if (response.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<KnowledgeArticleDto>(cancellationToken: cancellationToken);
    }

    public async Task<KnowledgeArticleDto> CreateAsync(KnowledgeArticleCreateRequestDto request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Creating KB article: {Title}", request.Title);
        var response = await _http.Create().PostAsJsonAsync("api/kb", request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<KnowledgeArticleDto>(cancellationToken: cancellationToken))!;
    }

    public async Task<KnowledgeArticleDto> UpdateAsync(Guid objectId, KnowledgeArticleUpdateRequestDto request, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Updating KB article {ObjectId}", objectId);
        var response = await _http.Create().PutAsJsonAsync($"api/kb/{objectId}", request, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<KnowledgeArticleDto>(cancellationToken: cancellationToken))!;
    }

    public async Task DeleteAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Deleting KB article {ObjectId}", objectId);
        var response = await _http.Create().DeleteAsync($"api/kb/{objectId}", cancellationToken);
        response.EnsureSuccessStatusCode();
    }
}
