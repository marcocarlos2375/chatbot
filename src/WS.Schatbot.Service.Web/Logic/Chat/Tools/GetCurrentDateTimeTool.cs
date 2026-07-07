using System.Text.Json;

namespace WS.Schatbot.Service.Web.Logic.Chat.Tools;

public class GetCurrentDateTimeTool : IChatTool
{
    public string Name => "get_current_datetime";

    public string Description =>
        "Returns the current date and time. Call this whenever you need to know what the current date is, what day of the week it is, the current time, or to reason about how recent something is (e.g. 'was this reported today?', 'how long ago…?'). Do not guess — always call this tool when the user asks about today's date / current time, or when accuracy of timing matters.";

    public BinaryData ParametersJsonSchema { get; } = BinaryData.FromString("""
        {
          "type": "object",
          "properties": {},
          "additionalProperties": false
        }
        """);

    public Task<ChatToolResult> ExecuteAsync(JsonElement args, ToolContext ctx, CancellationToken ct)
    {
        var nowUtc = DateTime.UtcNow;
        var nowLocal = DateTimeOffset.Now;

        var payload = new
        {
            utc = nowUtc.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            local = nowLocal.ToString("yyyy-MM-ddTHH:mm:sszzz"),
            timezone = TimeZoneInfo.Local.Id,
            dayOfWeek = nowLocal.DayOfWeek.ToString(),
            date = nowLocal.ToString("yyyy-MM-dd"),
            time = nowLocal.ToString("HH:mm"),
            humanReadable = nowLocal.ToString("dddd, d MMMM yyyy 'at' HH:mm")
        };

        var modelMessage = JsonSerializer.Serialize(new { ok = true, payload.utc, payload.local, payload.timezone, payload.dayOfWeek, payload.date, payload.time });
        var uiSummary = $"Checked the clock — {payload.humanReadable}";

        return Task.FromResult(new ChatToolResult(modelMessage, uiSummary, payload));
    }
}
