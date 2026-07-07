namespace WS.Schatbot.Service.Web.Model.Rag;

public class RagDocument
{
    public long Id { get; set; }
    public Guid ObjectId { get; set; } = Guid.NewGuid();
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public RagDocumentStatus Status { get; set; } = RagDocumentStatus.Pending;
    public string? ErrorMessage { get; set; }
    public int ChunkCount { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? ModifiedBy { get; set; }
    public DateTime? ModifiedAt { get; set; }
    public string? StoragePath { get; set; }
    public string? DeletedBy { get; set; }
    public DateTime? DeletedAt { get; set; }

    public List<RagChunk> Chunks { get; set; } = new();
}

public enum RagDocumentStatus
{
    Pending,
    Processing,
    Ready,
    Failed
}
