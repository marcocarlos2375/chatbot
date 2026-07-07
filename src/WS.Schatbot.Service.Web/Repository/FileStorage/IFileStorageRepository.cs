namespace WS.Schatbot.Service.Web.Repository.FileStorage;

public interface IFileStorageRepository
{
    Task SaveFileAsync(string objectPath, Stream stream, string contentType, CancellationToken cancellationToken = default);
    Task<Stream> GetFileStreamAsync(string objectPath, CancellationToken cancellationToken = default);
    Task DeleteFileAsync(string objectPath, CancellationToken cancellationToken = default);
    Task EnsureBucketExistsAsync(CancellationToken cancellationToken = default);
}
