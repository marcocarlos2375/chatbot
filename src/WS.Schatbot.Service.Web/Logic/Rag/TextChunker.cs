namespace WS.Schatbot.Service.Web.Logic.Rag;

public class TextChunker : ITextChunker
{
    public IReadOnlyList<TextChunk> ChunkText(string text, int chunkSize, int overlap)
    {
        if (string.IsNullOrWhiteSpace(text))
            return Array.Empty<TextChunk>();

        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (words.Length == 0)
            return Array.Empty<TextChunk>();

        var chunks = new List<TextChunk>();
        var step = Math.Max(1, chunkSize - overlap);
        var index = 0;

        for (var i = 0; i < words.Length; i += step)
        {
            var chunkWords = words.Skip(i).Take(chunkSize).ToArray();
            var content = string.Join(' ', chunkWords);
            var tokenCount = (int)Math.Ceiling(chunkWords.Length * 1.3);

            chunks.Add(new TextChunk
            {
                Index = index++,
                Content = content,
                TokenCount = tokenCount
            });

            if (i + chunkSize >= words.Length)
                break;
        }

        return chunks;
    }
}
