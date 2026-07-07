using Microsoft.Extensions.Options;
using Qdrant.Client;
using Qdrant.Client.Grpc;
using WS.Schatbot.Service.Web.Config;

namespace WS.Schatbot.Service.Web.Repository.VectorStore;

public class QdrantVectorStoreRepository : IVectorStoreRepository
{
    private readonly QdrantClient _client;
    private readonly RagSettings _settings;
    private readonly ILogger<QdrantVectorStoreRepository> _logger;

    public QdrantVectorStoreRepository(
        QdrantClient client,
        IOptions<RagSettings> ragOptions,
        ILogger<QdrantVectorStoreRepository> logger)
    {
        _client = client;
        _settings = ragOptions.Value;
        _logger = logger;
    }

    public async Task EnsureCollectionExistsAsync(CancellationToken cancellationToken = default)
    {
        var collections = await _client.ListCollectionsAsync(cancellationToken);
        if (collections.Any(c => c == _settings.CollectionName))
        {
            _logger.LogDebug("Qdrant collection '{Collection}' already exists", _settings.CollectionName);
            return;
        }

        _logger.LogInformation("Creating Qdrant collection '{Collection}' with {Dimensions} dimensions",
            _settings.CollectionName, _settings.EmbeddingDimensions);

        await _client.CreateCollectionAsync(
            _settings.CollectionName,
            new VectorParams
            {
                Size = (ulong)_settings.EmbeddingDimensions,
                Distance = Distance.Cosine
            },
            cancellationToken: cancellationToken);
    }

    public async Task UpsertAsync(IReadOnlyList<VectorPoint> points, CancellationToken cancellationToken = default)
    {
        if (points.Count == 0) return;

        _logger.LogDebug("Upserting {Count} vectors to Qdrant", points.Count);

        var qdrantPoints = points.Select(p => new PointStruct
        {
            Id = new PointId { Uuid = p.Id.ToString() },
            Vectors = p.Vector
        }).ToList();

        await _client.UpsertAsync(_settings.CollectionName, qdrantPoints, cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<VectorSearchResult>> SearchAsync(float[] queryVector, int topK, float minScore, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Searching Qdrant for top {TopK} with min score {MinScore}", topK, minScore);

        var results = await _client.SearchAsync(
            _settings.CollectionName,
            queryVector,
            limit: (ulong)topK,
            scoreThreshold: minScore,
            cancellationToken: cancellationToken);

        return results.Select(r => new VectorSearchResult
        {
            Id = Guid.Parse(r.Id.Uuid),
            Score = r.Score
        }).ToList();
    }

    public async Task DeleteByChunkIdsAsync(IReadOnlyList<Guid> chunkObjectIds, CancellationToken cancellationToken = default)
    {
        if (chunkObjectIds.Count == 0) return;

        _logger.LogDebug("Deleting {Count} vectors from Qdrant", chunkObjectIds.Count);

        var pointIds = chunkObjectIds.Select(id => new PointId { Uuid = id.ToString() }).ToList();
        await _client.DeleteAsync(_settings.CollectionName, pointIds, cancellationToken: cancellationToken);
    }
}
