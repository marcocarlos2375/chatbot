using WS.Schatbot.Client.Web.Areas.Admin.Repository;
using WS.Schatbot.Interface.DTO.Rag;

namespace WS.Schatbot.Client.Web.Areas.Admin.Logic;

public class RagDocumentPageLogic
{
    private readonly IRagDocumentRepository _repository;
    private readonly ILogger<RagDocumentPageLogic> _logger;

    public List<RagDocumentDto> Documents { get; } = new();
    public bool IsLoading { get; private set; }
    public bool IsUploading { get; private set; }
    public string? ErrorMessage { get; private set; }
    public event Action? StateChanged;

    public RagDocumentPageLogic(IRagDocumentRepository repository, ILogger<RagDocumentPageLogic> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        IsLoading = true;
        ErrorMessage = null;
        StateChanged?.Invoke();

        try
        {
            var docs = await _repository.GetAllAsync(cancellationToken);
            Documents.Clear();
            Documents.AddRange(docs);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load RAG documents");
            ErrorMessage = "Failed to load documents.";
        }
        finally
        {
            IsLoading = false;
            StateChanged?.Invoke();
        }
    }

    public async Task UploadAsync(Stream fileStream, string fileName, string contentType, CancellationToken cancellationToken = default)
    {
        IsUploading = true;
        ErrorMessage = null;
        StateChanged?.Invoke();

        try
        {
            var doc = await _repository.UploadAsync(fileStream, fileName, contentType, cancellationToken);
            Documents.Insert(0, doc);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upload document '{FileName}'", fileName);
            ErrorMessage = $"Failed to upload {fileName}.";
        }
        finally
        {
            IsUploading = false;
            StateChanged?.Invoke();
        }
    }

    public async Task DeleteAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        try
        {
            await _repository.DeleteAsync(objectId, cancellationToken);
            Documents.RemoveAll(d => d.ObjectId == objectId);
            StateChanged?.Invoke();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to delete document {ObjectId}", objectId);
            ErrorMessage = "Failed to delete document.";
            StateChanged?.Invoke();
        }
    }

    public string GetDownloadUrl(Guid objectId) => _repository.GetDownloadUrl(objectId);

    public async Task ReprocessAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        try
        {
            var updated = await _repository.ReprocessAsync(objectId, cancellationToken);
            var idx = Documents.FindIndex(d => d.ObjectId == objectId);
            if (idx >= 0) Documents[idx] = updated;
            StateChanged?.Invoke();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reprocess document {ObjectId}", objectId);
            ErrorMessage = "Failed to reprocess document.";
            StateChanged?.Invoke();
        }
    }
}
