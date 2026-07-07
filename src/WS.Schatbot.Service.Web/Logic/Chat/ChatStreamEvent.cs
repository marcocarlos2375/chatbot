using OpenAI.Chat;

namespace WS.Schatbot.Service.Web.Logic.Chat;

public enum ChatStreamEventKind
{
    TextDelta,
    ToolCallDelta,
    Finished
}

/// <summary>
/// One unit of a streaming OpenAI completion. Either a text token, a partial
/// tool-call update (id / name / arguments fragment), or the final finish reason.
/// </summary>
public sealed record ChatStreamEvent
{
    public required ChatStreamEventKind Kind { get; init; }

    // Kind == TextDelta
    public string? Text { get; init; }

    // Kind == ToolCallDelta. Tool calls stream in fragments, identified by Index
    // (the OpenAI SDK's stable per-call index across deltas within a single response).
    public int? ToolCallIndex { get; init; }
    public string? ToolCallId { get; init; }
    public string? ToolName { get; init; }
    public string? ArgumentsDelta { get; init; }

    // Kind == Finished
    public ChatFinishReason? FinishReason { get; init; }
}
