using WS.Schatbot.Interface.DTO.Common;
using WS.Schatbot.Interface.DTO.Rag;

namespace WS.Schatbot.Service.Web.Logic.Rag;

public interface IRagIngestionLogic
{
    Task<RagDocumentDto> UploadDocumentAsync(Stream fileStream, string fileName, string contentType, long fileSizeBytes, string userName, CancellationToken cancellationToken = default);
    Task DeleteDocumentAsync(Guid objectId, string userName, CancellationToken cancellationToken = default);
    Task<IEnumerable<RagDocumentDto>> GetAllDocumentsAsync(CancellationToken cancellationToken = default);
    Task<PaginatedResultDto<RagDocumentDto>> GetAllDocumentsPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default);
    Task<RagDocumentDto?> GetDocumentAsync(Guid objectId, CancellationToken cancellationToken = default);
    Task<RagDocumentDto> ReprocessDocumentAsync(Guid objectId, string userName, CancellationToken cancellationToken = default);
}
