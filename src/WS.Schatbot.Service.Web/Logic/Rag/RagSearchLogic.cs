using Microsoft.Extensions.Options;
using WS.Schatbot.Interface.DTO.Rag;
using WS.Schatbot.Service.Web.Config;
using WS.Schatbot.Service.Web.Repository.Database;
using WS.Schatbot.Service.Web.Repository.OpenAI;
using WS.Schatbot.Service.Web.Repository.VectorStore;

namespace WS.Schatbot.Service.Web.Logic.Rag;

public class RagSearchLogic : IRagSearchLogic
{
    private readonly IEmbeddingRepository _embeddingRepository;
    private readonly IVectorStoreRepository _vectorStoreRepository;
    private readonly IRagDocumentRepository _documentRepository;
    private readonly RagSettings _settings;
    private readonly ILogger<RagSearchLogic> _logger;

    public RagSearchLogic(
        IEmbeddingRepository embeddingRepository,
        IVectorStoreRepository vectorStoreRepository,
        IRagDocumentRepository documentRepository,
        IOptions<RagSettings> ragOptions,
        ILogger<RagSearchLogic> logger)
    {
        _embeddingRepository = embeddingRepository;
        _vectorStoreRepository = vectorStoreRepository;
        _documentRepository = documentRepository;
        _settings = ragOptions.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyList<RagSearchResultDto>> SearchAsync(string query, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("RAG search for query: {Query}", query);

        var queryVector = await _embeddingRepository.GetEmbeddingAsync(query, cancellationToken);
        var vectorResults = await _vectorStoreRepository.SearchAsync(queryVector, _settings.TopK, _settings.MinScore, cancellationToken);

        if (vectorResults.Count == 0)
        {
            _logger.LogDebug("No RAG results found for query");
            return Array.Empty<RagSearchResultDto>();
        }

        var chunkObjectIds = vectorResults.Select(r => r.Id).ToList();
        var chunks = await _documentRepository.GetChunksByObjectIdsAsync(chunkObjectIds, cancellationToken);

        var scoreMap = vectorResults.ToDictionary(r => r.Id, r => r.Score);

        var results = chunks
            .Where(c => c.RagDocument.DeletedAt == null)
            .Select(c => new RagSearchResultDto
            {
                ChunkObjectId = c.ObjectId,
                Content = c.Content,
                SourceFileName = c.RagDocument.FileName,
                ChunkIndex = c.ChunkIndex,
                Score = scoreMap.GetValueOrDefault(c.ObjectId, 0f)
            })
            .OrderByDescending(r => r.Score)
            .ToList();

        _logger.LogInformation("RAG search returned {Count} results", results.Count);
        return results;
    }
}
