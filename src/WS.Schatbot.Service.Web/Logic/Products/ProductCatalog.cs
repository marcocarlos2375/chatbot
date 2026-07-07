using System.Text.Json;

namespace WS.Schatbot.Service.Web.Logic.Products;

/// <summary>
/// Loads <c>Data/products.json</c> from the application content root on first
/// construction and keeps it in memory. Registered as a Singleton in
/// <c>Program.cs</c> so the file is read once per process.
/// </summary>
public class ProductCatalog : IProductCatalog
{
    private readonly List<ProductEntry> _entries;
    private readonly List<string> _categories;

    public ProductCatalog(IHostEnvironment environment, ILogger<ProductCatalog> logger)
    {
        var path = Path.Combine(environment.ContentRootPath, "Data", "products.json");
        try
        {
            var json = File.ReadAllText(path);
            _entries = JsonSerializer.Deserialize<List<ProductEntry>>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            }) ?? new();
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to load product catalog from {Path} — proceeding empty", path);
            _entries = new();
        }

        _categories = _entries
            .Select(e => e.Category)
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Distinct(StringComparer.Ordinal)
            .ToList();

        logger.LogInformation("Product catalog loaded: {Count} entries across {Categories} categories",
            _entries.Count, _categories.Count);
    }

    public IReadOnlyList<ProductEntry> All => _entries;
    public IReadOnlyList<string> Categories => _categories;

    public IReadOnlyList<ProductEntry> Search(string? query, string? category, int limit)
    {
        IEnumerable<ProductEntry> q = _entries;

        if (!string.IsNullOrWhiteSpace(category))
            q = q.Where(e => string.Equals(e.Category, category, StringComparison.OrdinalIgnoreCase));

        if (!string.IsNullOrWhiteSpace(query))
        {
            var needle = query.Trim();
            q = q.Where(e =>
                Contains(e.NameEn, needle) ||
                Contains(e.NameDe, needle) ||
                Contains(e.SummaryEn, needle) ||
                Contains(e.SummaryDe, needle) ||
                e.Keywords.Any(k => Contains(k, needle)) ||
                e.Industries.Any(i => Contains(i, needle)));
        }

        return q.Take(Math.Max(1, limit)).ToList();
    }

    private static bool Contains(string haystack, string needle) =>
        haystack.Contains(needle, StringComparison.OrdinalIgnoreCase);
}
