namespace WS.Schatbot.Service.Web.Logic.Rag;

public interface ITextChunker
{
    IReadOnlyList<TextChunk> ChunkText(string text, int chunkSize, int overlap);
}

public class TextChunk
{
    public int Index { get; set; }
    public string Content { get; set; } = string.Empty;
    public int TokenCount { get; set; }
}
