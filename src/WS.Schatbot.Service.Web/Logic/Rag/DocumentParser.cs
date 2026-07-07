using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using UglyToad.PdfPig;

namespace WS.Schatbot.Service.Web.Logic.Rag;

public class DocumentParser : IDocumentParser
{
    private readonly ILogger<DocumentParser> _logger;

    public DocumentParser(ILogger<DocumentParser> logger)
    {
        _logger = logger;
    }

    public async Task<string> ExtractTextAsync(Stream stream, string contentType, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Extracting text from content type: {ContentType}", contentType);

        return contentType switch
        {
            "application/pdf" => ExtractFromPdf(stream),
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document" => ExtractFromDocx(stream),
            "text/plain" or "text/markdown" => await ExtractFromTextAsync(stream, cancellationToken),
            _ => throw new NotSupportedException($"Content type '{contentType}' is not supported.")
        };
    }

    private static string ExtractFromPdf(Stream stream)
    {
        var sb = new StringBuilder();
        using var document = PdfDocument.Open(stream);
        foreach (var page in document.GetPages())
        {
            sb.AppendLine(page.Text);
        }
        return sb.ToString();
    }

    private static string ExtractFromDocx(Stream stream)
    {
        using var document = WordprocessingDocument.Open(stream, false);
        var body = document.MainDocumentPart?.Document?.Body;
        if (body is null) return string.Empty;

        var sb = new StringBuilder();
        foreach (var paragraph in body.Elements<Paragraph>())
        {
            sb.AppendLine(paragraph.InnerText);
        }
        return sb.ToString();
    }

    private static async Task<string> ExtractFromTextAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new StreamReader(stream);
        return await reader.ReadToEndAsync(cancellationToken);
    }
}
