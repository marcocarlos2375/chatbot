using System.Net.Http.Json;
using WS.Schatbot.Client.Web.Services;
using WS.Schatbot.Interface.DTO.Rag;

namespace WS.Schatbot.Client.Web.Areas.Admin.Repository;

public class RagDocumentRepository : IRagDocumentRepository
{
    private readonly AuthorizedHttpClient _http;
    private readonly IHttpClientFactory _factory;
    private readonly ILogger<RagDocumentRepository> _logger;

    public RagDocumentRepository(AuthorizedHttpClient http, IHttpClientFactory factory, ILogger<RagDocumentRepository> logger)
    {
        _http = http;
        _factory = factory;
        _logger = logger;
    }

    public async Task<IEnumerable<RagDocumentDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var result = await _http.Create().GetFromJsonAsync<IEnumerable<RagDocumentDto>>("api/rag/documents", cancellationToken);
        return result ?? Enumerable.Empty<RagDocumentDto>();
    }

    public async Task<RagDocumentDto> UploadAsync(Stream fileStream, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Uploading document '{FileName}'", fileName);

        using var content = new MultipartFormDataContent();
        using var streamContent = new StreamContent(fileStream);
        streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(contentType);
        content.Add(streamContent, "file", fileName);

        var response = await _http.Create().PostAsync("api/rag/documents/upload", content, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RagDocumentDto>(cancellationToken: cancellationToken))!;
    }

    public async Task DeleteAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Deleting document {ObjectId}", objectId);
        var response = await _http.Create().DeleteAsync($"api/rag/documents/{objectId}", cancellationToken);
        response.EnsureSuccessStatusCode();
    }

    public async Task<RagDocumentDto> ReprocessAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Reprocessing document {ObjectId}", objectId);
        var response = await _http.Create().PostAsync($"api/rag/documents/{objectId}/reprocess", null, cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RagDocumentDto>(cancellationToken: cancellationToken))!;
    }

    public string GetDownloadUrl(Guid objectId)
    {
        var client = _factory.CreateClient("SchatbotApi");
        return $"{client.BaseAddress}api/rag/documents/{objectId}/download";
    }
}
