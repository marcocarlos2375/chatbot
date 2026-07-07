using System.Text.Json;
using WS.Schatbot.Interface.Constants;
using WS.Schatbot.Service.Web.Logic.User;

namespace WS.Schatbot.Service.Web.Logic.Chat.Tools;

public class FindEmployeesTool : IChatTool
{
    private const int MaxResults = 15;

    private readonly IUserLogic _userLogic;

    public FindEmployeesTool(IUserLogic userLogic)
    {
        _userLogic = userLogic;
    }

    public string Name => "find_employees";

    public string Description =>
        "Lists employees from the directory. Call this whenever the user wants to see employees — whether they ask for the FULL directory (\"list all employees\", \"who works here?\", \"show me the team\") or for a filtered subset (by department, by name, by role/job title). Both parameters are optional: call with no arguments to return everyone (capped at 15 results).";

    public BinaryData ParametersJsonSchema { get; } = BinaryData.FromString($$"""
        {
          "type": "object",
          "properties": {
            "department": {
              "type": "string",
              "description": "Optional department filter — narrows results to people in that team. Omit to include every department.",
              "enum": ["{{Departments.ItHelpdesk}}", "{{Departments.Hardware}}", "{{Departments.Software}}", "{{Departments.Networking}}", "{{Departments.Security}}", "{{Departments.AccountManagement}}", "{{Departments.Other}}"]
            },
            "query": {
              "type": "string",
              "description": "Optional free-text query matched (case-insensitive) against name, email, and role/job title. Omit to skip text filtering."
            }
          },
          "additionalProperties": false
        }
        """);

    public async Task<ChatToolResult> ExecuteAsync(JsonElement args, ToolContext ctx, CancellationToken ct)
    {
        string? department = null;
        string? query = null;

        if (args.ValueKind == JsonValueKind.Object)
        {
            if (args.TryGetProperty("department", out var d) && d.ValueKind == JsonValueKind.String)
                department = d.GetString();
            if (args.TryGetProperty("query", out var q) && q.ValueKind == JsonValueKind.String)
                query = q.GetString();
        }

        var employees = await _userLogic.GetEmployeesAsync(ct);

        var filtered = employees
            .Where(e => string.IsNullOrEmpty(department)
                        || string.Equals(e.Department, department, StringComparison.OrdinalIgnoreCase))
            .Where(e => string.IsNullOrWhiteSpace(query)
                        || e.Name.Contains(query, StringComparison.OrdinalIgnoreCase)
                        || e.Email.Contains(query, StringComparison.OrdinalIgnoreCase)
                        || (e.Role ?? string.Empty).Contains(query, StringComparison.OrdinalIgnoreCase))
            .Take(MaxResults)
            .Select(e => new
            {
                name = e.Name,
                email = e.Email,
                role = e.Role,
                department = e.Department,
                isAdmin = e.IsAdmin
            })
            .ToList();

        var modelMessage = JsonSerializer.Serialize(new
        {
            ok = true,
            count = filtered.Count,
            department,
            query,
            employees = filtered
        });

        string uiSummary;
        if (!string.IsNullOrEmpty(department) && !string.IsNullOrWhiteSpace(query))
            uiSummary = $"Found {filtered.Count} in {department} matching \"{Truncate(query, 40)}\"";
        else if (!string.IsNullOrEmpty(department))
            uiSummary = $"Found {filtered.Count} in {department}";
        else if (!string.IsNullOrWhiteSpace(query))
            uiSummary = $"Found {filtered.Count} matching \"{Truncate(query, 40)}\"";
        else
            uiSummary = $"Listed {filtered.Count} employees";

        return new ChatToolResult(modelMessage, uiSummary, new { employees = filtered });
    }

    private static string Truncate(string s, int max) =>
        s.Length <= max ? s : s.Substring(0, max) + "…";
}
