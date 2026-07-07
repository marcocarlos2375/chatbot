using System.Text.Json;
using OpenAI.Chat;

namespace WS.Schatbot.Service.Web.Logic.Chat.Tools;

public interface IChatToolRegistry
{
    /// <summary>Returns the list of registered tools formatted for the OpenAI SDK.</summary>
    IReadOnlyList<ChatTool> BuildOpenAiTools();

    /// <summary>Looks up a tool by name and runs it. Returns null if no such tool exists.</summary>
    Task<ChatToolResult?> DispatchAsync(string name, JsonElement args, ToolContext ctx, CancellationToken ct);
}
