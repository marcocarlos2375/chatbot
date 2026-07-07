using AutoMapper;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using WS.Schatbot.Service.Web.Config;
using WS.Schatbot.Service.Web.Logic.Rag;
using WS.Schatbot.Service.Web.Mapper;
using WS.Schatbot.Service.Web.Model.Rag;
using WS.Schatbot.Service.Web.Repository.Database;
using WS.Schatbot.Service.Web.Repository.OpenAI;
using WS.Schatbot.Service.Web.Repository.FileStorage;
using WS.Schatbot.Service.Web.Repository.VectorStore;

namespace WS.Schatbot.Service.Web.Tests;

public class RagIngestionLogicTests
{
    private readonly Mock<IRagDocumentRepository> _docRepo = new();
    private readonly Mock<IEmbeddingRepository> _embeddingRepo = new();
    private readonly Mock<IVectorStoreRepository> _vectorStoreRepo = new();
    private readonly Mock<IFileStorageRepository> _fileStorage = new();
    private readonly Mock<IDocumentParser> _parser = new();
    private readonly Mock<ITextChunker> _chunker = new();
    private readonly Mock<ILogger<RagIngestionLogic>> _logger = new();
    private readonly IMapper _mapper;
    private readonly RagIngestionLogic _sut;

    public RagIngestionLogicTests()
    {
        var config = new MapperConfiguration(cfg => cfg.AddProfile<MappingProfile>());
        _mapper = config.CreateMapper();

        var options = Options.Create(new RagSettings
        {
            ChunkSize = 500,
            ChunkOverlap = 50
        });

        _sut = new RagIngestionLogic(
            _docRepo.Object,
            _embeddingRepo.Object,
            _vectorStoreRepo.Object,
            _fileStorage.Object,
            _parser.Object,
            _chunker.Object,
            _mapper,
            options,
            _logger.Object);
    }

    [Fact]
    public async Task UploadDocumentAsync_CreatesDocumentAndChunks()
    {
        var stream = new MemoryStream();
        _docRepo.Setup(r => r.CreateAsync(It.IsAny<RagDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RagDocument d, CancellationToken _) => { d.Id = 1; return d; });
        _docRepo.Setup(r => r.UpdateAsync(It.IsAny<RagDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RagDocument d, CancellationToken _) => d);
        _parser.Setup(p => p.ExtractTextAsync(It.IsAny<Stream>(), "text/plain", It.IsAny<CancellationToken>()))
            .ReturnsAsync("This is the document content for testing.");
        _chunker.Setup(c => c.ChunkText(It.IsAny<string>(), 500, 50))
            .Returns(new List<TextChunk>
            {
                new() { Index = 0, Content = "This is the document content for testing.", TokenCount = 10 }
            });
        _embeddingRepo.Setup(r => r.GetEmbeddingsBatchAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<float[]> { new float[] { 0.1f, 0.2f } });
        _vectorStoreRepo.Setup(r => r.UpsertAsync(It.IsAny<IReadOnlyList<VectorPoint>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await _sut.UploadDocumentAsync(stream, "test.txt", "text/plain", 100, "admin");

        Assert.Equal("Ready", result.Status);
        Assert.Equal("test.txt", result.FileName);
        _vectorStoreRepo.Verify(r => r.UpsertAsync(It.IsAny<IReadOnlyList<VectorPoint>>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task UploadDocumentAsync_SetsFailedStatus_WhenParsingFails()
    {
        var stream = new MemoryStream();
        _docRepo.Setup(r => r.CreateAsync(It.IsAny<RagDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RagDocument d, CancellationToken _) => { d.Id = 1; return d; });
        _docRepo.Setup(r => r.UpdateAsync(It.IsAny<RagDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RagDocument d, CancellationToken _) => d);
        _parser.Setup(p => p.ExtractTextAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Parse error"));

        var result = await _sut.UploadDocumentAsync(stream, "bad.pdf", "application/pdf", 100, "admin");

        Assert.Equal("Failed", result.Status);
        Assert.Contains("Parse error", result.ErrorMessage);
    }

    [Fact]
    public async Task DeleteDocumentAsync_DeletesVectorsAndSoftDeletes()
    {
        var docId = Guid.NewGuid();
        var chunkId = Guid.NewGuid();
        var document = new RagDocument
        {
            Id = 1,
            ObjectId = docId,
            FileName = "test.pdf",
            Chunks = new List<RagChunk>
            {
                new() { ObjectId = chunkId, Content = "chunk content" }
            }
        };

        _docRepo.Setup(r => r.GetByObjectIdAsync(docId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(document);
        _vectorStoreRepo.Setup(r => r.DeleteByChunkIdsAsync(It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _docRepo.Setup(r => r.DeleteAsync(document, "admin", It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        await _sut.DeleteDocumentAsync(docId, "admin");

        _vectorStoreRepo.Verify(r => r.DeleteByChunkIdsAsync(
            It.Is<IReadOnlyList<Guid>>(ids => ids.Contains(chunkId)),
            It.IsAny<CancellationToken>()), Times.Once);
        _docRepo.Verify(r => r.DeleteAsync(document, "admin", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task DeleteDocumentAsync_ThrowsWhenNotFound()
    {
        _docRepo.Setup(r => r.GetByObjectIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RagDocument?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _sut.DeleteDocumentAsync(Guid.NewGuid(), "admin"));
    }

    [Fact]
    public async Task ReprocessDocumentAsync_ReParsesOriginalFile_ReplacingOldChunks()
    {
        var docId = Guid.NewGuid();
        var oldChunkId = Guid.NewGuid();
        var document = new RagDocument
        {
            Id = 1,
            ObjectId = docId,
            FileName = "test.pdf",
            ContentType = "application/pdf",
            StoragePath = $"{docId}/test.pdf",
            Chunks = new List<RagChunk>
            {
                new() { ObjectId = oldChunkId, ChunkIndex = 0, Content = "stale garbled text" }
            }
        };

        _docRepo.Setup(r => r.GetByObjectIdAsync(docId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(document);
        _docRepo.Setup(r => r.UpdateAsync(It.IsAny<RagDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RagDocument d, CancellationToken _) => d);
        _vectorStoreRepo.Setup(r => r.DeleteByChunkIdsAsync(It.IsAny<IReadOnlyList<Guid>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);
        _fileStorage.Setup(r => r.GetFileStreamAsync(document.StoragePath, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new MemoryStream());
        _parser.Setup(p => p.ExtractTextAsync(It.IsAny<Stream>(), "application/pdf", It.IsAny<CancellationToken>()))
            .ReturnsAsync("freshly re-extracted text");
        _chunker.Setup(c => c.ChunkText("freshly re-extracted text", 500, 50))
            .Returns(new List<TextChunk>
            {
                new() { Index = 0, Content = "freshly re-extracted text", TokenCount = 5 }
            });
        _embeddingRepo.Setup(r => r.GetEmbeddingsBatchAsync(It.IsAny<IReadOnlyList<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<float[]> { new float[] { 0.3f, 0.4f } });
        _vectorStoreRepo.Setup(r => r.UpsertAsync(It.IsAny<IReadOnlyList<VectorPoint>>(), It.IsAny<CancellationToken>()))
            .Returns(Task.CompletedTask);

        var result = await _sut.ReprocessDocumentAsync(docId, "admin");

        Assert.Equal("Ready", result.Status);
        Assert.Single(document.Chunks);
        Assert.Equal("freshly re-extracted text", document.Chunks[0].Content);
        Assert.DoesNotContain(document.Chunks, c => c.ObjectId == oldChunkId);
        _parser.Verify(p => p.ExtractTextAsync(It.IsAny<Stream>(), "application/pdf", It.IsAny<CancellationToken>()), Times.Once);
        _chunker.Verify(c => c.ChunkText("freshly re-extracted text", 500, 50), Times.Once);
        _vectorStoreRepo.Verify(r => r.DeleteByChunkIdsAsync(
            It.Is<IReadOnlyList<Guid>>(ids => ids.Contains(oldChunkId)),
            It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ReprocessDocumentAsync_SetsFailedStatus_WhenNoStoredFile()
    {
        var docId = Guid.NewGuid();
        var document = new RagDocument
        {
            Id = 1,
            ObjectId = docId,
            FileName = "test.pdf",
            ContentType = "application/pdf",
            StoragePath = null,
            Chunks = new List<RagChunk>()
        };

        _docRepo.Setup(r => r.GetByObjectIdAsync(docId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(document);
        _docRepo.Setup(r => r.UpdateAsync(It.IsAny<RagDocument>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RagDocument d, CancellationToken _) => d);

        var result = await _sut.ReprocessDocumentAsync(docId, "admin");

        Assert.Equal("Failed", result.Status);
        Assert.Contains("No stored file", result.ErrorMessage);
        _parser.Verify(p => p.ExtractTextAsync(It.IsAny<Stream>(), It.IsAny<string>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task ReprocessDocumentAsync_ThrowsWhenNotFound()
    {
        _docRepo.Setup(r => r.GetByObjectIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((RagDocument?)null);

        await Assert.ThrowsAsync<KeyNotFoundException>(() =>
            _sut.ReprocessDocumentAsync(Guid.NewGuid(), "admin"));
    }
}
