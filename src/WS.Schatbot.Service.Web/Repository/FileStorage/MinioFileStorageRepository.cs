using Microsoft.Extensions.Options;
using Minio;
using Minio.DataModel.Args;
using WS.Schatbot.Service.Web.Config;

namespace WS.Schatbot.Service.Web.Repository.FileStorage;

public class MinioFileStorageRepository : IFileStorageRepository
{
    private readonly IMinioClient _minioClient;
    private readonly string _bucketName;
    private readonly ILogger<MinioFileStorageRepository> _logger;

    public MinioFileStorageRepository(IMinioClient minioClient, IOptions<RagSettings> ragOptions, ILogger<MinioFileStorageRepository> logger)
    {
        _minioClient = minioClient;
        _bucketName = ragOptions.Value.MinioBucketName;
        _logger = logger;
    }

    public async Task SaveFileAsync(string objectPath, Stream stream, string contentType, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Saving file to Minio: {ObjectPath}", objectPath);

        var putArgs = new PutObjectArgs()
            .WithBucket(_bucketName)
            .WithObject(objectPath)
            .WithStreamData(stream)
            .WithObjectSize(stream.Length)
            .WithContentType(contentType);

        await _minioClient.PutObjectAsync(putArgs, cancellationToken);
    }

    public async Task<Stream> GetFileStreamAsync(string objectPath, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Getting file from Minio: {ObjectPath}", objectPath);

        var memoryStream = new MemoryStream();

        var getArgs = new GetObjectArgs()
            .WithBucket(_bucketName)
            .WithObject(objectPath)
            .WithCallbackStream(stream => stream.CopyTo(memoryStream));

        await _minioClient.GetObjectAsync(getArgs, cancellationToken);

        memoryStream.Position = 0;
        return memoryStream;
    }

    public async Task DeleteFileAsync(string objectPath, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Deleting file from Minio: {ObjectPath}", objectPath);

        var removeArgs = new RemoveObjectArgs()
            .WithBucket(_bucketName)
            .WithObject(objectPath);

        await _minioClient.RemoveObjectAsync(removeArgs, cancellationToken);
    }

    public async Task EnsureBucketExistsAsync(CancellationToken cancellationToken = default)
    {
        var found = await _minioClient.BucketExistsAsync(
            new BucketExistsArgs().WithBucket(_bucketName), cancellationToken);

        if (!found)
        {
            _logger.LogInformation("Creating Minio bucket: {BucketName}", _bucketName);
            await _minioClient.MakeBucketAsync(
                new MakeBucketArgs().WithBucket(_bucketName), cancellationToken);
        }
    }
}
