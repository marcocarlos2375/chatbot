using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using WS.Schatbot.Service.Web.Config;
using WS.Schatbot.Service.Web.Logic.Rag;
using WS.Schatbot.Service.Web.Repository.FileStorage;

namespace WS.Schatbot.Service.Web.Controller;

[ApiController]
[Route("api/rag")]
[Authorize]
public class RagDocumentController : ControllerBase
{
    private readonly IRagIngestionLogic _ingestionLogic;
    private readonly IRagSearchLogic _searchLogic;
    private readonly IFileStorageRepository _fileStorage;
    private readonly RagSettings _ragSettings;
    private readonly ILogger<RagDocumentController> _logger;

    public RagDocumentController(
        IRagIngestionLogic ingestionLogic,
        IRagSearchLogic searchLogic,
        IFileStorageRepository fileStorage,
        IOptions<RagSettings> ragOptions,
        ILogger<RagDocumentController> logger)
    {
        _ingestionLogic = ingestionLogic;
        _searchLogic = searchLogic;
        _fileStorage = fileStorage;
        _ragSettings = ragOptions.Value;
        _logger = logger;
    }

    [HttpGet("documents")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> GetAll([FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken cancellationToken)
    {
        if (page.HasValue)
        {
            var paged = await _ingestionLogic.GetAllDocumentsPagedAsync(page.Value, pageSize ?? 20, cancellationToken);
            return Ok(paged);
        }
        var documents = await _ingestionLogic.GetAllDocumentsAsync(cancellationToken);
        return Ok(documents);
    }

    [HttpPost("documents/upload")]
    [Authorize(Roles = "Admin")]
    [RequestSizeLimit(52_428_800)]
    public async Task<IActionResult> Upload(IFormFile file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
            return BadRequest("No file uploaded.");

        if (file.Length > _ragSettings.MaxFileSizeBytes)
            return BadRequest($"File exceeds maximum size of {_ragSettings.MaxFileSizeBytes / (1024 * 1024)} MB.");

        var allowedTypes = new[] { "application/pdf", "application/vnd.openxmlformats-officedocument.wordprocessingml.document", "text/plain", "text/markdown" };
        if (!allowedTypes.Contains(file.ContentType))
            return BadRequest($"Unsupported file type '{file.ContentType}'. Allowed: PDF, DOCX, TXT, MD.");

        var userName = User.Identity?.Name ?? string.Empty;
        _logger.LogInformation("Upload request for '{FileName}' by {UserName}", file.FileName, userName);

        using var stream = file.OpenReadStream();
        var document = await _ingestionLogic.UploadDocumentAsync(stream, file.FileName, file.ContentType, file.Length, userName, cancellationToken);
        return Ok(document);
    }

    [HttpDelete("documents/{objectId:guid}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(Guid objectId, CancellationToken cancellationToken)
    {
        var userName = User.Identity?.Name ?? string.Empty;
        await _ingestionLogic.DeleteDocumentAsync(objectId, userName, cancellationToken);
        return NoContent();
    }

    [HttpPost("documents/{objectId:guid}/reprocess")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Reprocess(Guid objectId, CancellationToken cancellationToken)
    {
        var userName = User.Identity?.Name ?? string.Empty;
        var document = await _ingestionLogic.ReprocessDocumentAsync(objectId, userName, cancellationToken);
        return Ok(document);
    }

    [HttpGet("documents/{objectId:guid}/download")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Download(Guid objectId, CancellationToken cancellationToken)
    {
        var document = await _ingestionLogic.GetDocumentAsync(objectId, cancellationToken);
        if (document is null)
            return NotFound();

        if (!document.HasFile)
            return NotFound("No file stored for this document.");

        var storagePath = $"{objectId}/{document.FileName}";
        var stream = await _fileStorage.GetFileStreamAsync(storagePath, cancellationToken);
        return File(stream, document.ContentType, document.FileName);
    }

    [HttpGet("search")]
    public async Task<IActionResult> Search([FromQuery] string q, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(q))
            return BadRequest("Query parameter 'q' is required.");

        _logger.LogInformation("RAG search request: {Query}", q);
        var results = await _searchLogic.SearchAsync(q, cancellationToken);
        return Ok(results);
    }
}
