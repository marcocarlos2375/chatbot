using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using WS.Schatbot.Service.Web.Config;
using WS.Schatbot.Service.Web.Logic.Rag;
using WS.Schatbot.Service.Web.Model.Rag;
using WS.Schatbot.Service.Web.Repository.Database;
using WS.Schatbot.Service.Web.Repository.OpenAI;
using WS.Schatbot.Service.Web.Repository.VectorStore;

namespace WS.Schatbot.Service.Web.Tests;

public class RagSearchLogicTests
{
    private readonly Mock<IEmbeddingRepository> _embeddingRepo = new();
    private readonly Mock<IVectorStoreRepository> _vectorStoreRepo = new();
    private readonly Mock<IRagDocumentRepository> _docRepo = new();
    private readonly Mock<ILogger<RagSearchLogic>> _logger = new();
    private readonly RagSearchLogic _sut;

    public RagSearchLogicTests()
    {
        var options = Options.Create(new RagSettings
        {
            TopK = 5,
            MinScore = 0.3f
        });

        _sut = new RagSearchLogic(
            _embeddingRepo.Object,
            _vectorStoreRepo.Object,
            _docRepo.Object,
            options,
            _logger.Object);
    }

    [Fact]
    public async Task SearchAsync_ReturnsEmpty_WhenNoVectorResults()
    {
        _embeddingRepo.Setup(r => r.GetEmbeddingAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new float[] { 0.1f, 0.2f });
        _vectorStoreRepo.Setup(r => r.SearchAsync(It.IsAny<float[]>(), It.IsAny<int>(), It.IsAny<float>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<VectorSearchResult>());

        var results = await _sut.SearchAsync("test query");

        Assert.Empty(results);
    }

    [Fact]
    public async Task SearchAsync_ReturnsResults_WhenMatchesFound()
    {
        var chunkId = Guid.NewGuid();
        var embedding = new float[] { 0.1f, 0.2f };

        _embeddingRepo.Setup(r => r.GetEmbeddingAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(embedding);
        _vectorStoreRepo.Setup(r => r.SearchAsync(embedding, 5, 0.3f, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VectorSearchResult>
            {
                new() { Id = chunkId, Score = 0.85f }
            });
        _docRepo.Setup(r => r.GetChunksByObjectIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RagChunk>
            {
                new()
                {
                    ObjectId = chunkId,
                    Content = "VPN setup instructions",
                    ChunkIndex = 0,
                    RagDocument = new RagDocument { FileName = "vpn-guide.pdf", DeletedAt = null }
                }
            });

        var results = await _sut.SearchAsync("how to setup vpn");

        Assert.Single(results);
        Assert.Equal("vpn-guide.pdf", results[0].SourceFileName);
        Assert.Equal(0.85f, results[0].Score);
    }

    [Fact]
    public async Task SearchAsync_ExcludesDeletedDocuments()
    {
        var chunkId = Guid.NewGuid();

        _embeddingRepo.Setup(r => r.GetEmbeddingAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new float[] { 0.1f });
        _vectorStoreRepo.Setup(r => r.SearchAsync(It.IsAny<float[]>(), It.IsAny<int>(), It.IsAny<float>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<VectorSearchResult>
            {
                new() { Id = chunkId, Score = 0.9f }
            });
        _docRepo.Setup(r => r.GetChunksByObjectIdsAsync(It.IsAny<IEnumerable<Guid>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<RagChunk>
            {
                new()
                {
                    ObjectId = chunkId,
                    Content = "Deleted content",
                    ChunkIndex = 0,
                    RagDocument = new RagDocument { FileName = "old.pdf", DeletedAt = DateTime.UtcNow }
                }
            });

        var results = await _sut.SearchAsync("test");

        Assert.Empty(results);
    }
}
