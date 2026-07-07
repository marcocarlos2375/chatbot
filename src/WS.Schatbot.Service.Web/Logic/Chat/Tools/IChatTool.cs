using System.Text.Json;

namespace WS.Schatbot.Service.Web.Logic.Chat.Tools;

public interface IChatTool
{
    /// <summary>Function name exposed to the model. Must be valid as an OpenAI tool name (snake_case).</summary>
    string Name { get; }

    /// <summary>Short description shown to the model so it knows when to call this tool.</summary>
    string Description { get; }

    /// <summary>JSON schema for the function arguments. UTF-8 BinaryData ready to pass to the OpenAI SDK.</summary>
    BinaryData ParametersJsonSchema { get; }

    /// <summary>
    /// Executes the tool. Returns a JSON-serializable result envelope. Implementations
    /// should catch their own exceptions and return an error envelope instead of throwing
    /// so the model can react gracefully.
    /// </summary>
    Task<ChatToolResult> ExecuteAsync(JsonElement args, ToolContext ctx, CancellationToken ct);
}

/// <summary>
/// Tool invocation result. <see cref="ModelMessage"/> is the JSON-serializable payload
/// sent back to the model as a "tool" role message. <see cref="UiSummary"/> + <see cref="UiPayload"/>
/// are surfaced to the frontend over SignalR for inline rendering (e.g. a "Ticket created" card).
/// </summary>
public sealed record ChatToolResult(string ModelMessage, string UiSummary, object? UiPayload = null);
