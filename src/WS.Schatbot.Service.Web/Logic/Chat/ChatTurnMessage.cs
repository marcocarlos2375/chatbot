namespace WS.Schatbot.Service.Web.Logic.Chat;

/// <summary>
/// Internal Logic↔Repository message representation. Richer than the persisted
/// ChatMessage entity / wire-level ChatMessageDto because it has to carry the
/// tool-call metadata that OpenAI needs in subsequent turns.
/// </summary>
public sealed record ChatTurnMessage
{
    public required string Role { get; init; } // "system" | "user" | "assistant" | "tool"
    public string? Content { get; init; }

    // Only when Role == "tool": ties the response back to the assistant's tool_call entry.
    public string? ToolCallId { get; init; }

    // Only when Role == "assistant" and the model issued tool calls in this turn.
    public IReadOnlyList<ChatTurnToolCall>? ToolCalls { get; init; }
}

public sealed record ChatTurnToolCall(string Id, string Name, string ArgumentsJson);
