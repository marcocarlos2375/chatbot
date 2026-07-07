using WS.Schatbot.Interface.DTO.Rag;

namespace WS.Schatbot.Client.Web.Areas.Admin.Repository;

public interface IRagDocumentRepository
{
    Task<IEnumerable<RagDocumentDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<RagDocumentDto> UploadAsync(Stream fileStream, string fileName, string contentType, CancellationToken cancellationToken = default);
    Task DeleteAsync(Guid objectId, CancellationToken cancellationToken = default);
    Task<RagDocumentDto> ReprocessAsync(Guid objectId, CancellationToken cancellationToken = default);
    string GetDownloadUrl(Guid objectId);
}
