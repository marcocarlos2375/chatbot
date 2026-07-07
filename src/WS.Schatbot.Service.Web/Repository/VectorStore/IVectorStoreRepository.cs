namespace WS.Schatbot.Service.Web.Repository.VectorStore;

public interface IVectorStoreRepository
{
    Task EnsureCollectionExistsAsync(CancellationToken cancellationToken = default);
    Task UpsertAsync(IReadOnlyList<VectorPoint> points, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<VectorSearchResult>> SearchAsync(float[] queryVector, int topK, float minScore, CancellationToken cancellationToken = default);
    Task DeleteByChunkIdsAsync(IReadOnlyList<Guid> chunkObjectIds, CancellationToken cancellationToken = default);
}

public class VectorPoint
{
    public Guid Id { get; set; }
    public float[] Vector { get; set; } = Array.Empty<float>();
}

public class VectorSearchResult
{
    public Guid Id { get; set; }
    public float Score { get; set; }
}
