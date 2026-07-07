using OpenAI.Chat;
using WS.Schatbot.Service.Web.Logic.Chat;

namespace WS.Schatbot.Service.Web.Repository.OpenAI;

public interface IOpenAiRepository
{
    /// <summary>
    /// Streams a chat completion. Yields text-delta, tool-call-delta, and finish
    /// events. The caller is responsible for accumulating tool-call argument
    /// fragments and re-invoking after the tool runs.
    /// </summary>
    IAsyncEnumerable<ChatStreamEvent> StreamChatCompletionAsync(
        IEnumerable<ChatTurnMessage> history,
        string systemPrompt,
        IReadOnlyList<ChatTool>? tools,
        CancellationToken cancellationToken = default);

    Task<string> ClassifyTicketAsync(string description, CancellationToken cancellationToken = default);

    /// <summary>
    /// Generates a short, topical title (2–5 words) for a chat session based on the
    /// user's first message. Non-streaming, single round-trip. Falls back to throwing
    /// if the model is unreachable — callers should catch and use a placeholder.
    /// </summary>
    Task<string> GenerateChatTitleAsync(string firstMessage, CancellationToken cancellationToken = default);
}
