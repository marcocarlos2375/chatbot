using System.Text.Json;
using WS.Schatbot.Service.Web.Logic.Rag;
using WS.Schatbot.Service.Web.Repository.Database;

namespace WS.Schatbot.Service.Web.Logic.Chat.Tools;

public class SearchKnowledgeBaseTool : IChatTool
{
    private const int MaxResults = 5;
    private const int SnippetChars = 400;

    private readonly IKnowledgeBaseRepository _kbRepository;
    private readonly IRagSearchLogic _ragSearch;
    private readonly ILogger<SearchKnowledgeBaseTool> _logger;

    public SearchKnowledgeBaseTool(
        IKnowledgeBaseRepository kbRepository,
        IRagSearchLogic ragSearch,
        ILogger<SearchKnowledgeBaseTool> logger)
    {
        _kbRepository = kbRepository;
        _ragSearch = ragSearch;
        _logger = logger;
    }

    public string Name => "search_kb";

    public string Description =>
        "Searches the internal knowledge base and uploaded documents for content relevant to a query. Call this before proposing a new ticket to see if a self-service answer already exists.";

    public BinaryData ParametersJsonSchema { get; } = BinaryData.FromString("""
        {
          "type": "object",
          "properties": {
            "query": {
              "type": "string",
              "description": "The natural-language search query."
            }
          },
          "required": ["query"],
          "additionalProperties": false
        }
        """);

    public async Task<ChatToolResult> ExecuteAsync(JsonElement args, ToolContext ctx, CancellationToken ct)
    {
        var query = args.ValueKind == JsonValueKind.Object && args.TryGetProperty("query", out var q) && q.ValueKind == JsonValueKind.String
            ? q.GetString()
            : null;

        if (string.IsNullOrWhiteSpace(query))
        {
            return new ChatToolResult(
                ModelMessage: JsonSerializer.Serialize(new { ok = false, error = "query is required" }),
                UiSummary: "Search query was empty");
        }

        var hits = new List<object>();

        var kbResults = await _kbRepository.SearchAsync(query, ct);
        foreach (var article in kbResults.Take(MaxResults))
        {
            hits.Add(new
            {
                kind = "kb",
                title = article.Title,
                snippet = Truncate(article.Content, SnippetChars),
                objectId = (Guid?)article.ObjectId
            });
        }

        try
        {
            var ragResults = await _ragSearch.SearchAsync(query, ct);
            foreach (var r in ragResults.Take(MaxResults - hits.Count))
            {
                hits.Add(new
                {
                    kind = "rag",
                    title = r.SourceFileName,
                    snippet = Truncate(r.Content, SnippetChars),
                    score = r.Score
                });
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "RAG search failed inside search_kb; falling back to KB only");
        }

        var modelMessage = JsonSerializer.Serialize(new { ok = true, query, count = hits.Count, hits });
        var uiSummary = hits.Count == 0
            ? $"No KB results for \"{Truncate(query, 80)}\""
            : $"Searched KB for \"{Truncate(query, 80)}\" ({hits.Count})";

        return new ChatToolResult(modelMessage, uiSummary, new { query, hits });
    }

    private static string Truncate(string? s, int max)
    {
        if (string.IsNullOrEmpty(s)) return string.Empty;
        return s.Length <= max ? s : s.Substring(0, max) + "…";
    }
}
