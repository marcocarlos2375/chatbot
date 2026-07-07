using WS.Schatbot.Service.Web.Logic.Rag;

namespace WS.Schatbot.Service.Web.Tests;

public class TextChunkerTests
{
    private readonly TextChunker _sut = new();

    [Fact]
    public void ChunkText_ReturnsEmpty_WhenTextIsEmpty()
    {
        var result = _sut.ChunkText("", 500, 50);
        Assert.Empty(result);
    }

    [Fact]
    public void ChunkText_ReturnsSingleChunk_WhenTextIsShorterThanChunkSize()
    {
        var text = "This is a short text with only a few words.";
        var result = _sut.ChunkText(text, 500, 50);

        Assert.Single(result);
        Assert.Equal(0, result[0].Index);
        Assert.Equal(text, result[0].Content);
    }

    [Fact]
    public void ChunkText_CreatesOverlappingChunks_WhenTextIsLong()
    {
        var words = Enumerable.Range(1, 100).Select(i => $"word{i}");
        var text = string.Join(' ', words);

        var result = _sut.ChunkText(text, 30, 10);

        Assert.True(result.Count > 1);
        Assert.Equal(0, result[0].Index);
        Assert.Equal(1, result[1].Index);

        var firstChunkWords = result[0].Content.Split(' ');
        var secondChunkWords = result[1].Content.Split(' ');
        Assert.Equal(30, firstChunkWords.Length);

        // Verify overlap: last 10 words of first chunk should appear at start of second
        var firstTail = firstChunkWords.TakeLast(10).ToArray();
        var secondHead = secondChunkWords.Take(10).ToArray();
        Assert.Equal(firstTail, secondHead);
    }
}
