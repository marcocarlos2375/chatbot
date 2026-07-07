using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Embeddings;
using WS.Schatbot.Service.Web.Config;
using WS.Schatbot.Service.Web.Helpers;

namespace WS.Schatbot.Service.Web.Repository.OpenAI;

public class EmbeddingRepository : IEmbeddingRepository
{
    private readonly EmbeddingClient _embeddingClient;
    private readonly RagSettings _ragSettings;
    private readonly ILogger<EmbeddingRepository> _logger;

    public EmbeddingRepository(
        IOptions<OpenAiSettings> openAiOptions,
        IOptions<RagSettings> ragOptions,
        ILogger<EmbeddingRepository> logger)
    {
        _ragSettings = ragOptions.Value;
        _logger = logger;
        var client = new OpenAIClient(openAiOptions.Value.ApiKey);
        _embeddingClient = client.GetEmbeddingClient(_ragSettings.EmbeddingModel);
    }

    public async Task<float[]> GetEmbeddingAsync(string text, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Generating embedding for text of length {Length}", text.Length);
        var options = new EmbeddingGenerationOptions { Dimensions = _ragSettings.EmbeddingDimensions };
        return await RetryHelper.ExecuteAsync(
            async ct =>
            {
                var result = await _embeddingClient.GenerateEmbeddingAsync(text, options, ct);
                return result.Value.ToFloats().ToArray();
            },
            _logger,
            "GetEmbedding",
            cancellationToken: cancellationToken);
    }

    public async Task<IReadOnlyList<float[]>> GetEmbeddingsBatchAsync(IReadOnlyList<string> texts, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Generating embeddings for batch of {Count} texts", texts.Count);
        var options = new EmbeddingGenerationOptions { Dimensions = _ragSettings.EmbeddingDimensions };
        return await RetryHelper.ExecuteAsync(
            async ct =>
            {
                var result = await _embeddingClient.GenerateEmbeddingsAsync(texts, options, ct);
                return (IReadOnlyList<float[]>)result.Value.Select(e => e.ToFloats().ToArray()).ToList();
            },
            _logger,
            "GetEmbeddingsBatch",
            cancellationToken: cancellationToken);
    }
}
