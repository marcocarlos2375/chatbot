using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;
using WS.Schatbot.Service.Web.Logic.Ticket;

namespace WS.Schatbot.Service.Web.Logic.Chat.Tools;

/// <summary>
/// Fetches a single ticket (full content, including the description) so the model
/// can answer "what is the description of …", "what's the status of …", etc.
/// Scoped to the current user's own tickets unless they're an admin.
/// </summary>
public class GetTicketTool : IChatTool
{
    private const int MaxDescriptionChars = 4000;

    private readonly ITicketLogic _ticketLogic;
    private readonly ILogger<GetTicketTool> _logger;

    public GetTicketTool(ITicketLogic ticketLogic, ILogger<GetTicketTool> logger)
    {
        _ticketLogic = ticketLogic;
        _logger = logger;
    }

    public string Name => "get_ticket";

    public string Description =>
        "Returns one ticket with its full content (title, description, category, priority, status, assigned department, creation time). Call this whenever the user asks about a SPECIFIC ticket they own — by id (\"ticket abc123\") or by title (\"the monitor ticket\", \"my VPN ticket\"). Use this when list_my_tickets isn't enough because you need the description or other detail.";

    public BinaryData ParametersJsonSchema { get; } = BinaryData.FromString("""
        {
          "type": "object",
          "properties": {
            "object_id": {
              "type": "string",
              "description": "The ticket's ObjectId (GUID). Use this when the user gave you an id."
            },
            "title_query": {
              "type": "string",
              "description": "A case-insensitive substring of the ticket title to match. Use this when the user described the ticket by name (e.g. 'the monitor ticket')."
            }
          },
          "additionalProperties": false
        }
        """);

    public async Task<ChatToolResult> ExecuteAsync(JsonElement args, ToolContext ctx, CancellationToken ct)
    {
        string? objectIdString = null;
        string? titleQuery = null;

        if (args.ValueKind == JsonValueKind.Object)
        {
            if (args.TryGetProperty("object_id", out var idEl) && idEl.ValueKind == JsonValueKind.String)
                objectIdString = idEl.GetString();
            if (args.TryGetProperty("title_query", out var qEl) && qEl.ValueKind == JsonValueKind.String)
                titleQuery = qEl.GetString();
        }

        if (string.IsNullOrWhiteSpace(objectIdString) && string.IsNullOrWhiteSpace(titleQuery))
            return Fail("Provide either object_id or title_query.");

        // Always restrict to the chatting user's own tickets — keeps scope simple
        // and avoids leaking other users' descriptions through the bot.
        var userTickets = (await _ticketLogic.GetByUserAsync(ctx.UserName, ct)).ToList();

        Interface.DTO.Ticket.TicketDto? ticket = null;

        if (!string.IsNullOrWhiteSpace(objectIdString) && Guid.TryParse(objectIdString, out var oid))
            ticket = userTickets.FirstOrDefault(t => t.ObjectId == oid);

        if (ticket is null && !string.IsNullOrWhiteSpace(titleQuery))
        {
            ticket = userTickets
                .Where(t => t.Title.Contains(titleQuery, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(t => t.CreatedAt)
                .FirstOrDefault();
        }

        if (ticket is null)
            return Fail("No matching ticket found for the current user.");

        var descriptionPlain = StripHtmlForModel(ticket.Description);

        var modelMessage = JsonSerializer.Serialize(new
        {
            ok = true,
            objectId = ticket.ObjectId,
            title = ticket.Title,
            description = descriptionPlain,
            category = ticket.Category,
            priority = ticket.Priority,
            status = ticket.Status,
            assignedDepartment = ticket.AssignedDepartment,
            assignedToEmail = ticket.AssignedToEmail,
            createdAt = ticket.CreatedAt,
            createdBy = ticket.CreatedBy
        });

        var uiSummary = $"Loaded ticket — {ticket.Title}";
        var uiPayload = new
        {
            objectId = ticket.ObjectId,
            title = ticket.Title,
            status = ticket.Status,
            category = ticket.Category,
            priority = ticket.Priority,
            assignedDepartment = ticket.AssignedDepartment
        };

        return new ChatToolResult(modelMessage, uiSummary, uiPayload);
    }

    private static ChatToolResult Fail(string error) => new(
        ModelMessage: JsonSerializer.Serialize(new { ok = false, error }),
        UiSummary: error);

    /// <summary>
    /// Tiptap stores descriptions as HTML. Strip tags + decode entities so the model
    /// reasons over the readable text, not markup. Cap at MaxDescriptionChars to
    /// keep token usage bounded.
    /// </summary>
    private static string StripHtmlForModel(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;

        // Treat block boundaries as line breaks before stripping inline tags.
        var withBreaks = Regex.Replace(raw, @"<\s*(br|/p|/div|/li|/h[1-6])\s*/?\s*>", "\n", RegexOptions.IgnoreCase);
        var stripped = Regex.Replace(withBreaks, "<[^>]+>", string.Empty);
        var decoded = WebUtility.HtmlDecode(stripped).Trim();

        // Collapse 3+ consecutive newlines to 2.
        decoded = Regex.Replace(decoded, @"\n{3,}", "\n\n");

        return decoded.Length <= MaxDescriptionChars
            ? decoded
            : decoded.Substring(0, MaxDescriptionChars) + "…";
    }
}
