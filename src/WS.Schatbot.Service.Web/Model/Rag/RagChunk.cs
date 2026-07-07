namespace WS.Schatbot.Service.Web.Model.Rag;

public class RagChunk
{
    public long Id { get; set; }
    public Guid ObjectId { get; set; } = Guid.NewGuid();
    public long FK_RagDocumentId { get; set; }
    public int ChunkIndex { get; set; }
    public string Content { get; set; } = string.Empty;
    public int TokenCount { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public RagDocument RagDocument { get; set; } = null!;
}
