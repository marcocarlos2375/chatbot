using System.Text.Json;
using WS.Schatbot.Interface.Constants;
using WS.Schatbot.Interface.DTO.Ticket;
using WS.Schatbot.Service.Web.Logic.Ticket;

namespace WS.Schatbot.Service.Web.Logic.Chat.Tools;

/// <summary>
/// Lets the chatbot edit an existing ticket on the user's behalf. Identifies the
/// ticket by id or title, applies any subset of (title, description, category,
/// priority, assigned_department, status), and authorizes via the existing
/// owner-or-admin check inside TicketLogic.
/// </summary>
public class UpdateTicketTool : IChatTool
{
    private static readonly string[] AllowedPriorities = { "Low", "Medium", "High", "Critical" };
    private static readonly string[] AllowedCategories =
        { "Hardware", "Software", "Network", "Account / Access", "Email", "Printer", "Other" };
    private static readonly string[] AllowedStatuses = { "Open", "In Progress", "Resolved", "Closed" };

    private readonly ITicketLogic _ticketLogic;
    private readonly ILogger<UpdateTicketTool> _logger;

    public UpdateTicketTool(ITicketLogic ticketLogic, ILogger<UpdateTicketTool> logger)
    {
        _ticketLogic = ticketLogic;
        _logger = logger;
    }

    public string Name => "update_ticket";

    public string Description =>
        "Edits an existing ticket the user owns: change title, description, category, priority, assigned department, or status (e.g. close it). Identify the ticket by `object_id` (preferred when known) or `title_query` (case-insensitive substring of the title). Only include the fields you want to change — omit the rest. For simple field changes (status, priority, department) act directly. For destructive changes (rewriting title or description), propose first and wait for confirmation.";

    public BinaryData ParametersJsonSchema { get; } = BinaryData.FromString($$"""
        {
          "type": "object",
          "properties": {
            "object_id": {
              "type": "string",
              "description": "Ticket ObjectId (GUID). Use when known."
            },
            "title_query": {
              "type": "string",
              "description": "Case-insensitive substring of the ticket title. Use when the user described the ticket by name."
            },
            "title": {
              "type": "string",
              "description": "New title (omit to keep current)."
            },
            "description": {
              "type": "string",
              "description": "New description (plain text or HTML). Omit to keep current."
            },
            "category": {
              "type": "string",
              "enum": ["Hardware", "Software", "Network", "Account / Access", "Email", "Printer", "Other"],
              "description": "New category. Omit to keep current."
            },
            "priority": {
              "type": "string",
              "enum": ["Low", "Medium", "High", "Critical"],
              "description": "New priority. Omit to keep current."
            },
            "status": {
              "type": "string",
              "enum": ["Open", "In Progress", "Resolved", "Closed"],
              "description": "New status. Set to \"Closed\" to close the ticket."
            },
            "assigned_department": {
              "type": "string",
              "enum": ["{{Departments.ItHelpdesk}}", "{{Departments.Hardware}}", "{{Departments.Software}}", "{{Departments.Networking}}", "{{Departments.Security}}", "{{Departments.AccountManagement}}", "{{Departments.Other}}"],
              "description": "Route the ticket to a different team. Omit to keep current."
            }
          },
          "additionalProperties": false
        }
        """);

    public async Task<ChatToolResult> ExecuteAsync(JsonElement args, ToolContext ctx, CancellationToken ct)
    {
        var objectIdString = GetString(args, "object_id");
        var titleQuery = GetString(args, "title_query");
        var newTitle = GetString(args, "title")?.Trim();
        var newDescription = GetString(args, "description");
        var newCategory = GetString(args, "category")?.Trim();
        var newPriority = GetString(args, "priority")?.Trim();
        var newStatus = GetString(args, "status")?.Trim();
        var newDepartment = GetString(args, "assigned_department")?.Trim();

        if (string.IsNullOrWhiteSpace(objectIdString) && string.IsNullOrWhiteSpace(titleQuery))
            return Fail("Provide either object_id or title_query.");

        // Validate enum values up-front so we don't half-update.
        if (newCategory is not null && !AllowedCategories.Contains(newCategory))
            return Fail($"Invalid category. Allowed: {string.Join(", ", AllowedCategories)}.");
        if (newPriority is not null && !AllowedPriorities.Contains(newPriority))
            return Fail($"Invalid priority. Allowed: {string.Join(", ", AllowedPriorities)}.");
        if (newStatus is not null && !AllowedStatuses.Contains(newStatus))
            return Fail($"Invalid status. Allowed: {string.Join(", ", AllowedStatuses)}.");
        if (newDepartment is not null && !Departments.IsValid(newDepartment))
            return Fail($"Invalid department. Allowed: {string.Join(", ", Departments.All)}.");

        // Resolve the ticket — scope to the user's own tickets (TicketLogic.UpdateAsync
        // will also re-authorize). Admins can target any ticket via id.
        Interface.DTO.Ticket.TicketDto? ticket = null;

        if (!string.IsNullOrWhiteSpace(objectIdString) && Guid.TryParse(objectIdString, out var oid))
        {
            ticket = await _ticketLogic.GetByObjectIdAsync(oid, ct);
            // Non-admin can only target their own ticket.
            if (ticket is not null && !ctx.IsAdmin &&
                !string.Equals(ticket.CreatedBy, ctx.UserName, StringComparison.OrdinalIgnoreCase))
            {
                ticket = null;
            }
        }

        if (ticket is null && !string.IsNullOrWhiteSpace(titleQuery))
        {
            var userTickets = await _ticketLogic.GetByUserAsync(ctx.UserName, ct);
            ticket = userTickets
                .Where(t => t.Title.Contains(titleQuery, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(t => t.CreatedAt)
                .FirstOrDefault();
        }

        if (ticket is null)
            return Fail("No matching ticket found.");

        var changed = new List<string>();

        // Apply main fields if any changed.
        var willChangeMain = newTitle is not null
                          || newDescription is not null
                          || newCategory is not null
                          || newPriority is not null
                          || newDepartment is not null;

        if (willChangeMain)
        {
            var dto = new TicketUpdateRequestDto
            {
                Title = newTitle ?? ticket.Title,
                Description = newDescription ?? ticket.Description,
                Category = newCategory ?? ticket.Category,
                Priority = newPriority ?? ticket.Priority,
                AssignedDepartment = newDepartment ?? ticket.AssignedDepartment
            };

            try
            {
                ticket = await _ticketLogic.UpdateAsync(ticket.ObjectId, dto, ctx.UserName, ctx.IsAdmin, ct);
            }
            catch (UnauthorizedAccessException)
            {
                return Fail("You can only edit your own tickets.");
            }

            if (newTitle is not null) changed.Add($"title=\"{ticket.Title}\"");
            if (newDescription is not null) changed.Add("description");
            if (newCategory is not null) changed.Add($"category={ticket.Category}");
            if (newPriority is not null) changed.Add($"priority={ticket.Priority}");
            if (newDepartment is not null) changed.Add($"department={ticket.AssignedDepartment}");
        }

        if (newStatus is not null && !string.Equals(newStatus, ticket.Status, StringComparison.Ordinal))
        {
            try
            {
                ticket = await _ticketLogic.UpdateStatusAsync(ticket.ObjectId, newStatus, ctx.UserName, ctx.IsAdmin, ct);
                changed.Add($"status={ticket.Status}");
            }
            catch (UnauthorizedAccessException)
            {
                return Fail("You can only change the status of your own tickets.");
            }
        }

        if (changed.Count == 0)
            return Fail("Nothing to change — provide at least one field to update.");

        _logger.LogInformation("update_ticket {ObjectId} by {User}: {Changes}", ticket.ObjectId, ctx.UserName, string.Join(", ", changed));

        var modelMessage = JsonSerializer.Serialize(new
        {
            ok = true,
            objectId = ticket.ObjectId,
            title = ticket.Title,
            category = ticket.Category,
            priority = ticket.Priority,
            status = ticket.Status,
            assignedDepartment = ticket.AssignedDepartment,
            changed
        });

        var uiSummary = $"Updated ticket — {ticket.Title} ({string.Join(", ", changed)})";
        var uiPayload = new
        {
            objectId = ticket.ObjectId,
            title = ticket.Title,
            status = ticket.Status,
            category = ticket.Category,
            priority = ticket.Priority,
            assignedDepartment = ticket.AssignedDepartment,
            changed
        };

        return new ChatToolResult(modelMessage, uiSummary, uiPayload);
    }

    private static ChatToolResult Fail(string error) => new(
        ModelMessage: JsonSerializer.Serialize(new { ok = false, error }),
        UiSummary: $"Could not update ticket: {error}");

    private static string? GetString(JsonElement obj, string property) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(property, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;
}
