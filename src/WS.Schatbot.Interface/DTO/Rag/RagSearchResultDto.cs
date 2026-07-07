namespace WS.Schatbot.Interface.DTO.Rag;

public class RagSearchResultDto
{
    public Guid ChunkObjectId { get; set; }
    public string Content { get; set; } = string.Empty;
    public string SourceFileName { get; set; } = string.Empty;
    public int ChunkIndex { get; set; }
    public float Score { get; set; }
}
