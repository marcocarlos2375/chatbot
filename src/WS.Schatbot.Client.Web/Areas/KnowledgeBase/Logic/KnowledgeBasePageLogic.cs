using WS.Schatbot.Client.Web.Areas.Admin.Repository;
using WS.Schatbot.Client.Web.Areas.KnowledgeBase.Repository;
using WS.Schatbot.Interface.DTO.KnowledgeBase;
using WS.Schatbot.Interface.DTO.Rag;

namespace WS.Schatbot.Client.Web.Areas.KnowledgeBase.Logic;

public class KnowledgeBasePageLogic
{
    private readonly IKnowledgeBaseRepository _repository;
    private readonly IRagDocumentRepository _documentRepository;
    private readonly ILogger<KnowledgeBasePageLogic> _logger;

    public List<KnowledgeArticleDto> Articles { get; } = new();
    public bool IsLoading { get; private set; }
    public bool IsUploadingDocument { get; private set; }
    public RagDocumentDto? LastUploadedDocument { get; private set; }
    public string? ErrorMessage { get; private set; }
    public event Action? StateChanged;

    public KnowledgeBasePageLogic(
        IKnowledgeBaseRepository repository,
        IRagDocumentRepository documentRepository,
        ILogger<KnowledgeBasePageLogic> logger)
    {
        _repository = repository;
        _documentRepository = documentRepository;
        _logger = logger;
    }

    public async Task SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query)) return;

        IsLoading = true;
        ErrorMessage = null;
        StateChanged?.Invoke();

        try
        {
            _logger.LogInformation("Searching KB: {Query}", query);
            var results = await _repository.SearchAsync(query, cancellationToken);
            Articles.Clear();
            Articles.AddRange(results);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "KB search failed");
            ErrorMessage = "Search failed. Please try again.";
        }
        finally
        {
            IsLoading = false;
            StateChanged?.Invoke();
        }
    }

    public async Task CreateAsync(KnowledgeArticleCreateRequestDto request, CancellationToken cancellationToken = default)
    {
        try
        {
            ErrorMessage = null;
            var created = await _repository.CreateAsync(request, cancellationToken);
            Articles.Insert(0, created);
            StateChanged?.Invoke();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create KB article");
            ErrorMessage = "Failed to create article.";
            StateChanged?.Invoke();
        }
    }

    public async Task UpdateAsync(Guid objectId, KnowledgeArticleUpdateRequestDto request, CancellationToken cancellationToken = default)
    {
        try
        {
            ErrorMessage = null;
            var updated = await _repository.UpdateAsync(objectId, request, cancellationToken);
            var idx = Articles.FindIndex(a => a.ObjectId == objectId);
            if (idx >= 0) Articles[idx] = updated;
            StateChanged?.Invoke();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to update KB article {ObjectId}", objectId);
            ErrorMessage = "Failed to update article.";
            StateChanged?.Invoke();
        }
    }

    public async Task DeleteAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        try
        {
            ErrorMessage = null;
            await _repository.DeleteAsync(objectId, cancellationToken);
            Articles.RemoveAll(a => a.ObjectId == objectId);
            StateChanged?.Invoke();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete KB article {ObjectId}", objectId);
            ErrorMessage = "Failed to delete article.";
            StateChanged?.Invoke();
        }
    }

    public async Task UploadDocumentAsync(Stream fileStream, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        IsUploadingDocument = true;
        ErrorMessage = null;
        LastUploadedDocument = null;
        StateChanged?.Invoke();

        try
        {
            _logger.LogInformation("Uploading KB document: {FileName}", fileName);
            LastUploadedDocument = await _documentRepository.UploadAsync(fileStream, fileName, contentType, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upload KB document '{FileName}'", fileName);
            ErrorMessage = $"Failed to upload {fileName}.";
        }
        finally
        {
            IsUploadingDocument = false;
            StateChanged?.Invoke();
        }
    }
}
