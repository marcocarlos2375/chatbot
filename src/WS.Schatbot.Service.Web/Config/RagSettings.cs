namespace WS.Schatbot.Service.Web.Config;

public class RagSettings
{
    public const string SectionName = "Rag";

    public string QdrantHost { get; set; } = "localhost";
    public int QdrantPort { get; set; } = 6334;
    public string CollectionName { get; set; } = "schatbot_documents";
    public string EmbeddingModel { get; set; } = "text-embedding-3-small";
    public int EmbeddingDimensions { get; set; } = 1536;
    public int ChunkSize { get; set; } = 500;
    public int ChunkOverlap { get; set; } = 50;
    public int TopK { get; set; } = 5;
    public float MinScore { get; set; } = 0.3f;
    public long MaxFileSizeBytes { get; set; } = 50 * 1024 * 1024;

    // Minio
    public string MinioEndpoint { get; set; } = "localhost:9000";
    public string MinioAccessKey { get; set; } = "minioadmin";
    public string MinioSecretKey { get; set; } = "minioadmin";
    public string MinioBucketName { get; set; } = "schatbot-documents";
    public bool MinioUseSsl { get; set; } = false;
}
