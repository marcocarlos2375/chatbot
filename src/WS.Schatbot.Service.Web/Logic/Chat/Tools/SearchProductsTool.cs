using System.Text.Json;
using WS.Schatbot.Service.Web.Logic.Products;

namespace WS.Schatbot.Service.Web.Logic.Chat.Tools;

/// <summary>
/// Lets the chatbot answer questions about what Wallstabe &amp; Schneider
/// actually sells. Reads from <see cref="IProductCatalog"/> (backed by
/// <c>Data/products.json</c>) and returns up to 10 matching entries.
/// </summary>
public class SearchProductsTool : IChatTool
{
    private const int MaxResults = 10;

    private readonly IProductCatalog _catalog;

    public SearchProductsTool(IProductCatalog catalog)
    {
        _catalog = catalog;
    }

    public string Name => "search_products";

    public string Description =>
        "Searches the Wallstabe & Schneider product catalog (sealing technology: O-rings, R-rings, frame seals, profile seals, precision moulded parts, composite parts, membranes, coatings). Call this whenever the user asks what the company makes, sells, or supports — by category, free-text query, or both. Call with no arguments to list everything (capped at 10).";

    public BinaryData ParametersJsonSchema { get; } = BinaryData.FromString("""
        {
          "type": "object",
          "properties": {
            "query": {
              "type": "string",
              "description": "Optional free-text query, matched (case-insensitive) against product name, summary, keywords and industries in both languages."
            },
            "category": {
              "type": "string",
              "description": "Optional exact category filter.",
              "enum": ["O-Ringe", "R-Ringe", "Rahmendichtungen", "Profildichtungen", "Präzisionsformteile", "Verbundteile", "Membranen", "Beschichtungen"]
            }
          },
          "additionalProperties": false
        }
        """);

    public Task<ChatToolResult> ExecuteAsync(JsonElement args, ToolContext ctx, CancellationToken ct)
    {
        string? query = null;
        string? category = null;

        if (args.ValueKind == JsonValueKind.Object)
        {
            if (args.TryGetProperty("query", out var qEl) && qEl.ValueKind == JsonValueKind.String)
                query = qEl.GetString();
            if (args.TryGetProperty("category", out var cEl) && cEl.ValueKind == JsonValueKind.String)
                category = cEl.GetString();
        }

        var hits = _catalog.Search(query, category, MaxResults);

        // Both EN + DE views ride along so the model picks the right language
        // and the UI can render the user's locale without another roundtrip.
        var products = hits.Select(h => new
        {
            id = h.Id,
            category = h.Category,
            nameEn = h.NameEn,
            nameDe = h.NameDe,
            summaryEn = h.SummaryEn,
            summaryDe = h.SummaryDe,
            keywords = h.Keywords,
            industries = h.Industries
        }).ToList();

        var modelMessage = JsonSerializer.Serialize(new
        {
            ok = true,
            count = products.Count,
            query,
            category,
            products
        });

        string uiSummary;
        if (!string.IsNullOrWhiteSpace(category) && !string.IsNullOrWhiteSpace(query))
            uiSummary = $"Found {products.Count} products in {category} matching \"{Truncate(query!, 40)}\"";
        else if (!string.IsNullOrWhiteSpace(category))
            uiSummary = $"Listed {products.Count} products in {category}";
        else if (!string.IsNullOrWhiteSpace(query))
            uiSummary = $"Found {products.Count} products matching \"{Truncate(query!, 40)}\"";
        else
            uiSummary = $"Listed {products.Count} products";

        return Task.FromResult(new ChatToolResult(modelMessage, uiSummary, new { products }));
    }

    private static string Truncate(string s, int max) =>
        s.Length <= max ? s : s.Substring(0, max) + "…";
}
