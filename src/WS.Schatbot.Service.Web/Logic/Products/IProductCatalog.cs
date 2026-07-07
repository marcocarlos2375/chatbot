namespace WS.Schatbot.Service.Web.Logic.Products;

public interface IProductCatalog
{
    IReadOnlyList<ProductEntry> All { get; }
    IReadOnlyList<string> Categories { get; }
    IReadOnlyList<ProductEntry> Search(string? query, string? category, int limit);
}
