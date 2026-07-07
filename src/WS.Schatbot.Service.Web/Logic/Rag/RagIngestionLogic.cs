using AutoMapper;
using Microsoft.Extensions.Options;
using WS.Schatbot.Interface.DTO.Common;
using WS.Schatbot.Interface.DTO.Rag;
using WS.Schatbot.Service.Web.Config;
using WS.Schatbot.Service.Web.Model.Rag;
using WS.Schatbot.Service.Web.Repository.Database;
using WS.Schatbot.Service.Web.Repository.OpenAI;
using WS.Schatbot.Service.Web.Repository.FileStorage;
using WS.Schatbot.Service.Web.Repository.VectorStore;

namespace WS.Schatbot.Service.Web.Logic.Rag;

public class RagIngestionLogic : IRagIngestionLogic
{
    private readonly IRagDocumentRepository _documentRepository;
    private readonly IEmbeddingRepository _embeddingRepository;
    private readonly IVectorStoreRepository _vectorStoreRepository;
    private readonly IFileStorageRepository _fileStorage;
    private readonly IDocumentParser _documentParser;
    private readonly ITextChunker _textChunker;
    private readonly IMapper _mapper;
    private readonly RagSettings _settings;
    private readonly ILogger<RagIngestionLogic> _logger;

    private const int EmbeddingBatchSize = 100;

    public RagIngestionLogic(
        IRagDocumentRepository documentRepository,
        IEmbeddingRepository embeddingRepository,
        IVectorStoreRepository vectorStoreRepository,
        IFileStorageRepository fileStorage,
        IDocumentParser documentParser,
        ITextChunker textChunker,
        IMapper mapper,
        IOptions<RagSettings> ragOptions,
        ILogger<RagIngestionLogic> logger)
    {
        _documentRepository = documentRepository;
        _embeddingRepository = embeddingRepository;
        _vectorStoreRepository = vectorStoreRepository;
        _fileStorage = fileStorage;
        _documentParser = documentParser;
        _textChunker = textChunker;
        _mapper = mapper;
        _settings = ragOptions.Value;
        _logger = logger;
    }

    public async Task<RagDocumentDto> UploadDocumentAsync(Stream fileStream, string fileName, string contentType, long fileSizeBytes, string userName, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Uploading document '{FileName}' ({Size} bytes) by {UserName}", fileName, fileSizeBytes, userName);

        var document = new RagDocument
        {
            FileName = fileName,
            ContentType = contentType,
            FileSizeBytes = fileSizeBytes,
            Status = RagDocumentStatus.Pending,
            CreatedBy = userName
        };
        document = await _documentRepository.CreateAsync(document, cancellationToken);

        try
        {
            document.Status = RagDocumentStatus.Processing;
            await _documentRepository.UpdateAsync(document, cancellationToken);

            // Save original file to Minio
            var storagePath = $"{document.ObjectId}/{fileName}";
            using var buffer = new MemoryStream();
            await fileStream.CopyToAsync(buffer, cancellationToken);
            buffer.Position = 0;

            try
            {
                await _fileStorage.SaveFileAsync(storagePath, buffer, contentType, cancellationToken);
                document.StoragePath = storagePath;
                await _documentRepository.UpdateAsync(document, cancellationToken);
                _logger.LogInformation("Saved file to Minio: {StoragePath}", storagePath);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to save file to Minio for document {ObjectId} — continuing without file storage", document.ObjectId);
            }

            buffer.Position = 0;
            var text = await _documentParser.ExtractTextAsync(buffer, contentType, cancellationToken);
            if (string.IsNullOrWhiteSpace(text))
                throw new InvalidOperationException("No text could be extracted from the document.");

            var chunks = _textChunker.ChunkText(text, _settings.ChunkSize, _settings.ChunkOverlap);
            _logger.LogInformation("Document '{FileName}' split into {ChunkCount} chunks", fileName, chunks.Count);

            var ragChunks = chunks.Select(c => new RagChunk
            {
                FK_RagDocumentId = document.Id,
                ChunkIndex = c.Index,
                Content = c.Content,
                TokenCount = c.TokenCount
            }).ToList();

            document.Chunks = ragChunks;
            document.ChunkCount = ragChunks.Count;
            await _documentRepository.UpdateAsync(document, cancellationToken);

            for (var i = 0; i < ragChunks.Count; i += EmbeddingBatchSize)
            {
                var batch = ragChunks.Skip(i).Take(EmbeddingBatchSize).ToList();
                var texts = batch.Select(c => c.Content).ToList();
                var embeddings = await _embeddingRepository.GetEmbeddingsBatchAsync(texts, cancellationToken);

                var points = batch.Zip(embeddings, (chunk, embedding) => new VectorPoint
                {
                    Id = chunk.ObjectId,
                    Vector = embedding
                }).ToList();

                await _vectorStoreRepository.UpsertAsync(points, cancellationToken);
            }

            document.Status = RagDocumentStatus.Ready;
            await _documentRepository.UpdateAsync(document, cancellationToken);

            _logger.LogInformation("Document '{FileName}' processed successfully with {ChunkCount} chunks", fileName, ragChunks.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process document '{FileName}'", fileName);
            document.Status = RagDocumentStatus.Failed;
            document.ErrorMessage = ex.Message;
            await _documentRepository.UpdateAsync(document, cancellationToken);
        }

        return _mapper.Map<RagDocumentDto>(document);
    }

    public async Task DeleteDocumentAsync(Guid objectId, string userName, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Deleting document {ObjectId} by {UserName}", objectId, userName);

        var document = await _documentRepository.GetByObjectIdAsync(objectId, cancellationToken)
            ?? throw new KeyNotFoundException($"RAG document {objectId} not found.");

        if (document.Chunks.Count > 0)
        {
            var chunkIds = document.Chunks.Select(c => c.ObjectId).ToList();
            try
            {
                await _vectorStoreRepository.DeleteByChunkIdsAsync(chunkIds, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete vectors from Qdrant for document {ObjectId}", objectId);
            }
        }

        if (!string.IsNullOrEmpty(document.StoragePath))
        {
            try
            {
                await _fileStorage.DeleteFileAsync(document.StoragePath, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete file from Minio for document {ObjectId}", objectId);
            }
        }

        await _documentRepository.DeleteAsync(document, userName, cancellationToken);
    }

    public async Task<IEnumerable<RagDocumentDto>> GetAllDocumentsAsync(CancellationToken cancellationToken = default)
    {
        var documents = await _documentRepository.GetAllAsync(cancellationToken);
        return _mapper.Map<IEnumerable<RagDocumentDto>>(documents);
    }

    public async Task<PaginatedResultDto<RagDocumentDto>> GetAllDocumentsPagedAsync(int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _documentRepository.GetAllPagedAsync(page, pageSize, cancellationToken);
        return new PaginatedResultDto<RagDocumentDto>
        {
            Items = _mapper.Map<IReadOnlyList<RagDocumentDto>>(items),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task<RagDocumentDto?> GetDocumentAsync(Guid objectId, CancellationToken cancellationToken = default)
    {
        var document = await _documentRepository.GetByObjectIdAsync(objectId, cancellationToken);
        return document is null ? null : _mapper.Map<RagDocumentDto>(document);
    }

    public async Task<RagDocumentDto> ReprocessDocumentAsync(Guid objectId, string userName, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Reprocessing document {ObjectId} by {UserName}", objectId, userName);

        var document = await _documentRepository.GetByObjectIdAsync(objectId, cancellationToken)
            ?? throw new KeyNotFoundException($"RAG document {objectId} not found.");

        if (document.Chunks.Count > 0)
        {
            var chunkIds = document.Chunks.Select(c => c.ObjectId).ToList();
            try
            {
                await _vectorStoreRepository.DeleteByChunkIdsAsync(chunkIds, cancellationToken);
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Failed to delete old vectors for document {ObjectId}", objectId);
            }
        }

        document.Status = RagDocumentStatus.Processing;
        document.ErrorMessage = null;
        document.ModifiedBy = userName;
        await _documentRepository.UpdateAsync(document, cancellationToken);

        try
        {
            if (string.IsNullOrEmpty(document.StoragePath))
                throw new InvalidOperationException("No stored file to reprocess from; delete and re-upload the document instead.");

            // Re-parse and re-chunk from the original file (not the existing chunk rows) so
            // reprocessing can actually fix bad extraction/chunking, not just re-embed it.
            using var fileStream = await _fileStorage.GetFileStreamAsync(document.StoragePath, cancellationToken);
            var text = await _documentParser.ExtractTextAsync(fileStream, document.ContentType, cancellationToken);
            if (string.IsNullOrWhiteSpace(text))
                throw new InvalidOperationException("No text could be extracted from the document.");

            var chunks = _textChunker.ChunkText(text, _settings.ChunkSize, _settings.ChunkOverlap);
            _logger.LogInformation("Document '{FileName}' re-parsed into {ChunkCount} chunks", document.FileName, chunks.Count);

            document.Chunks.Clear();
            var ragChunks = chunks.Select(c => new RagChunk
            {
                FK_RagDocumentId = document.Id,
                ChunkIndex = c.Index,
                Content = c.Content,
                TokenCount = c.TokenCount
            }).ToList();
            document.Chunks.AddRange(ragChunks);
            document.ChunkCount = ragChunks.Count;

            for (var i = 0; i < ragChunks.Count; i += EmbeddingBatchSize)
            {
                var batch = ragChunks.Skip(i).Take(EmbeddingBatchSize).ToList();
                var texts = batch.Select(c => c.Content).ToList();
                var embeddings = await _embeddingRepository.GetEmbeddingsBatchAsync(texts, cancellationToken);

                var points = batch.Zip(embeddings, (chunk, embedding) => new VectorPoint
                {
                    Id = chunk.ObjectId,
                    Vector = embedding
                }).ToList();

                await _vectorStoreRepository.UpsertAsync(points, cancellationToken);
            }

            document.Status = RagDocumentStatus.Ready;
            await _documentRepository.UpdateAsync(document, cancellationToken);

            _logger.LogInformation("Document '{FileName}' reprocessed successfully with {ChunkCount} chunks", document.FileName, ragChunks.Count);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to reprocess document {ObjectId}", objectId);
            document.Status = RagDocumentStatus.Failed;
            document.ErrorMessage = ex.Message;
            await _documentRepository.UpdateAsync(document, cancellationToken);
        }

        return _mapper.Map<RagDocumentDto>(document);
    }
}
