using System.Text.Json;
using WS.Schatbot.Service.Web.Logic.Ticket;

namespace WS.Schatbot.Service.Web.Logic.Chat.Tools;

public class ListMyTicketsTool : IChatTool
{
    private const int MaxResults = 25;

    private readonly ITicketLogic _ticketLogic;

    public ListMyTicketsTool(ITicketLogic ticketLogic)
    {
        _ticketLogic = ticketLogic;
    }

    public string Name => "list_my_tickets";

    public string Description =>
        "Lists IT support tickets created by the current user, most recent first. Call this whenever the user asks about their existing tickets (e.g. 'what open tickets do I have', 'my last ticket', 'did I report this already').";

    public BinaryData ParametersJsonSchema { get; } = BinaryData.FromString("""
        {
          "type": "object",
          "properties": {
            "status": {
              "type": "string",
              "description": "Optional case-insensitive status filter (e.g. 'Open', 'Closed'). Omit to list all."
            }
          },
          "additionalProperties": false
        }
        """);

    public async Task<ChatToolResult> ExecuteAsync(JsonElement args, ToolContext ctx, CancellationToken ct)
    {
        string? statusFilter = null;
        if (args.ValueKind == JsonValueKind.Object &&
            args.TryGetProperty("status", out var s) && s.ValueKind == JsonValueKind.String)
        {
            statusFilter = s.GetString();
        }

        var tickets = await _ticketLogic.GetByUserAsync(ctx.UserName, ct);

        var filtered = tickets
            .Where(t => string.IsNullOrEmpty(statusFilter) ||
                        string.Equals(t.Status, statusFilter, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(t => t.CreatedAt)
            .Take(MaxResults)
            .Select(t => new
            {
                objectId = t.ObjectId,
                title = t.Title,
                category = t.Category,
                priority = t.Priority,
                status = t.Status,
                createdAt = t.CreatedAt
            })
            .ToList();

        var modelMessage = JsonSerializer.Serialize(new { ok = true, count = filtered.Count, tickets = filtered });
        var uiSummary = string.IsNullOrEmpty(statusFilter)
            ? $"Listed your tickets ({filtered.Count})"
            : $"Listed your {statusFilter} tickets ({filtered.Count})";

        return new ChatToolResult(modelMessage, uiSummary, new { tickets = filtered, statusFilter });
    }
}
