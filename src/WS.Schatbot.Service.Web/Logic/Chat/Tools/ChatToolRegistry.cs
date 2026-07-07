using System.Text.Json;
using OpenAI.Chat;

namespace WS.Schatbot.Service.Web.Logic.Chat.Tools;

public class ChatToolRegistry : IChatToolRegistry
{
    private readonly Dictionary<string, IChatTool> _tools;
    private readonly ILogger<ChatToolRegistry> _logger;

    public ChatToolRegistry(IEnumerable<IChatTool> tools, ILogger<ChatToolRegistry> logger)
    {
        _tools = tools.ToDictionary(t => t.Name, StringComparer.Ordinal);
        _logger = logger;
    }

    public IReadOnlyList<ChatTool> BuildOpenAiTools() =>
        _tools.Values
            .Select(t => ChatTool.CreateFunctionTool(t.Name, t.Description, t.ParametersJsonSchema))
            .ToArray();

    public async Task<ChatToolResult?> DispatchAsync(string name, JsonElement args, ToolContext ctx, CancellationToken ct)
    {
        if (!_tools.TryGetValue(name, out var tool))
        {
            _logger.LogWarning("Unknown tool requested by model: {Name}", name);
            return null;
        }

        try
        {
            return await tool.ExecuteAsync(args, ctx, ct);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Tool {Name} threw unexpectedly", name);
            return new ChatToolResult(
                ModelMessage: JsonSerializer.Serialize(new { ok = false, error = $"Tool '{name}' failed: {ex.Message}" }),
                UiSummary: $"{name} failed: {ex.Message}");
        }
    }
}
