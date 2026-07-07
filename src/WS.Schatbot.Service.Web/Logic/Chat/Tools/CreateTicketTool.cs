using System.Text.Json;
using WS.Schatbot.Interface.Constants;
using WS.Schatbot.Interface.DTO.Ticket;
using WS.Schatbot.Service.Web.Logic.Ticket;

namespace WS.Schatbot.Service.Web.Logic.Chat.Tools;

public class CreateTicketTool : IChatTool
{
    private static readonly string[] AllowedPriorities = { "Low", "Medium", "High", "Critical" };
    private static readonly string[] AllowedCategories =
        { "Hardware", "Software", "Network", "Account / Access", "Email", "Printer", "Other" };

    private readonly ITicketLogic _ticketLogic;
    private readonly ILogger<CreateTicketTool> _logger;

    public CreateTicketTool(ITicketLogic ticketLogic, ILogger<CreateTicketTool> logger)
    {
        _ticketLogic = ticketLogic;
        _logger = logger;
    }

    public string Name => "create_ticket";

    public string Description =>
        "Creates an IT support ticket on behalf of the current user. Only call this AFTER you have proposed the parameters in plain text and the user has explicitly confirmed (e.g. 'yes', 'create it'). The ticket is automatically linked to the current chat session. Pick assigned_department based on the issue category.";

    public BinaryData ParametersJsonSchema { get; } = BinaryData.FromString($$"""
        {
          "type": "object",
          "properties": {
            "title": {
              "type": "string",
              "description": "Short, specific title (max 500 chars)."
            },
            "description": {
              "type": "string",
              "description": "Detailed description of the issue, including reproduction steps if relevant."
            },
            "category": {
              "type": "string",
              "enum": ["Hardware", "Software", "Network", "Account / Access", "Email", "Printer", "Other"]
            },
            "priority": {
              "type": "string",
              "enum": ["Low", "Medium", "High", "Critical"]
            },
            "assigned_department": {
              "type": "string",
              "description": "Which IT team should handle this ticket. Pick the most appropriate one based on the issue: Hardware/Printer issues go to Hardware, Software to Software, Network/VPN/connectivity to Networking, security incidents to Security, email/account/access issues to Account Management, general IT questions to IT Helpdesk, anything else to Other.",
              "enum": ["{{Departments.ItHelpdesk}}", "{{Departments.Hardware}}", "{{Departments.Software}}", "{{Departments.Networking}}", "{{Departments.Security}}", "{{Departments.AccountManagement}}", "{{Departments.Other}}"]
            }
          },
          "required": ["title", "description", "category", "priority", "assigned_department"],
          "additionalProperties": false
        }
        """);

    public async Task<ChatToolResult> ExecuteAsync(JsonElement args, ToolContext ctx, CancellationToken ct)
    {
        var title = GetString(args, "title")?.Trim();
        var description = GetString(args, "description")?.Trim();
        var category = GetString(args, "category")?.Trim();
        var priority = GetString(args, "priority")?.Trim();
        var department = GetString(args, "assigned_department")?.Trim();

        var error = Validate(title, description, category, priority, department);
        if (error is not null)
        {
            _logger.LogWarning("create_ticket validation failed: {Error}", error);
            return Fail(error);
        }

        var dto = await _ticketLogic.CreateAsync(new TicketCreateRequestDto
        {
            Title = title!,
            Description = description!,
            Category = category!,
            Priority = priority!,
            AssignedDepartment = department,
            FK_ChatSessionId = ctx.ChatSessionId
        }, ctx.UserName, ct);

        var modelMessage = JsonSerializer.Serialize(new
        {
            ok = true,
            objectId = dto.ObjectId,
            title = dto.Title,
            category = dto.Category,
            priority = dto.Priority,
            assignedDepartment = dto.AssignedDepartment,
            status = dto.Status
        });

        var uiSummary = string.IsNullOrEmpty(dto.AssignedDepartment)
            ? $"Created ticket — {dto.Title}"
            : $"Created ticket — {dto.Title} (→ {dto.AssignedDepartment})";

        var uiPayload = new
        {
            objectId = dto.ObjectId,
            title = dto.Title,
            category = dto.Category,
            priority = dto.Priority,
            assignedDepartment = dto.AssignedDepartment,
            status = dto.Status
        };

        return new ChatToolResult(modelMessage, uiSummary, uiPayload);
    }

    private static string? Validate(string? title, string? description, string? category, string? priority, string? department)
    {
        if (string.IsNullOrWhiteSpace(title) || title.Length > 500) return "Invalid title.";
        if (string.IsNullOrWhiteSpace(description) || description.Length > 50_000) return "Invalid description.";
        if (string.IsNullOrWhiteSpace(category) || !AllowedCategories.Contains(category)) return $"Invalid category. Allowed: {string.Join(", ", AllowedCategories)}.";
        if (string.IsNullOrWhiteSpace(priority) || !AllowedPriorities.Contains(priority)) return $"Invalid priority. Allowed: {string.Join(", ", AllowedPriorities)}.";
        if (string.IsNullOrWhiteSpace(department) || !Departments.IsValid(department)) return $"Invalid department. Allowed: {string.Join(", ", Departments.All)}.";
        return null;
    }

    private static ChatToolResult Fail(string error) => new(
        ModelMessage: JsonSerializer.Serialize(new { ok = false, error }),
        UiSummary: $"Could not create ticket: {error}");

    private static string? GetString(JsonElement obj, string property) =>
        obj.ValueKind == JsonValueKind.Object && obj.TryGetProperty(property, out var v) && v.ValueKind == JsonValueKind.String
            ? v.GetString()
            : null;
}
