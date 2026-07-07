using System.Text.Json.Serialization;

namespace WS.Schatbot.Service.Web.Logic.Products;

/// <summary>One row of the Wallstabe &amp; Schneider product catalog.</summary>
public sealed class ProductEntry
{
    [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
    [JsonPropertyName("category")] public string Category { get; set; } = string.Empty;
    [JsonPropertyName("name_en")] public string NameEn { get; set; } = string.Empty;
    [JsonPropertyName("name_de")] public string NameDe { get; set; } = string.Empty;
    [JsonPropertyName("summary_en")] public string SummaryEn { get; set; } = string.Empty;
    [JsonPropertyName("summary_de")] public string SummaryDe { get; set; } = string.Empty;
    [JsonPropertyName("keywords")] public List<string> Keywords { get; set; } = new();
    [JsonPropertyName("industries")] public List<string> Industries { get; set; } = new();
}
