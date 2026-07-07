namespace WS.Schatbot.Service.Web.Logic.Rag;

public interface IDocumentParser
{
    Task<string> ExtractTextAsync(Stream stream, string contentType, CancellationToken cancellationToken = default);
}
