using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;
using OpenAI;
using OpenAI.Chat;
using WS.Schatbot.Service.Web.Config;
using WS.Schatbot.Service.Web.Helpers;
using WS.Schatbot.Service.Web.Logic.Chat;

namespace WS.Schatbot.Service.Web.Repository.OpenAI;

public class OpenAiRepository : IOpenAiRepository
{
    private readonly OpenAiSettings _settings;
    private readonly ILogger<OpenAiRepository> _logger;
    private readonly ChatClient _chatClient;

    public OpenAiRepository(IOptions<OpenAiSettings> options, ILogger<OpenAiRepository> logger)
    {
        _settings = options.Value;
        _logger = logger;
        var client = new OpenAIClient(_settings.ApiKey);
        _chatClient = client.GetChatClient(_settings.Model);
    }

    public async IAsyncEnumerable<ChatStreamEvent> StreamChatCompletionAsync(
        IEnumerable<ChatTurnMessage> history,
        string systemPrompt,
        IReadOnlyList<ChatTool>? tools,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Starting GPT-4 stream with model {Model}", _settings.Model);

        var messages = new List<ChatMessage> { new SystemChatMessage(systemPrompt) };
        foreach (var msg in history)
            messages.Add(ToSdkMessage(msg));

        var options = new ChatCompletionOptions
        {
            MaxOutputTokenCount = _settings.MaxTokens,
            Temperature = (float)_settings.Temperature
        };

        if (tools is { Count: > 0 })
        {
            foreach (var tool in tools)
                options.Tools.Add(tool);
        }

        await foreach (var update in _chatClient.CompleteChatStreamingAsync(messages, options, cancellationToken))
        {
            foreach (var part in update.ContentUpdate)
            {
                if (!string.IsNullOrEmpty(part.Text))
                {
                    yield return new ChatStreamEvent
                    {
                        Kind = ChatStreamEventKind.TextDelta,
                        Text = part.Text
                    };
                }
            }

            foreach (var toolUpdate in update.ToolCallUpdates)
            {
                yield return new ChatStreamEvent
                {
                    Kind = ChatStreamEventKind.ToolCallDelta,
                    ToolCallIndex = toolUpdate.Index,
                    ToolCallId = toolUpdate.ToolCallId,
                    ToolName = toolUpdate.FunctionName,
                    ArgumentsDelta = toolUpdate.FunctionArgumentsUpdate?.ToString()
                };
            }

            if (update.FinishReason is { } finish)
            {
                yield return new ChatStreamEvent
                {
                    Kind = ChatStreamEventKind.Finished,
                    FinishReason = finish
                };
            }
        }

        _logger.LogDebug("GPT-4 stream completed");
    }

    public async Task<string> ClassifyTicketAsync(string description, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Classifying ticket via GPT-4");

        var messages = new List<ChatMessage>
        {
            new SystemChatMessage("You are a ticket classification assistant. Return JSON with fields: category (string), priority (Low/Medium/High/Critical), reasoning (string)."),
            new UserChatMessage($"Classify this IT support ticket:\n\n{description}")
        };

        return await RetryHelper.ExecuteAsync(
            async ct =>
            {
                var completion = await _chatClient.CompleteChatAsync(messages, cancellationToken: ct);
                return completion.Value.Content[0].Text;
            },
            _logger,
            "ClassifyTicket",
            cancellationToken: cancellationToken);
    }

    public async Task<string> GenerateChatTitleAsync(string firstMessage, CancellationToken cancellationToken = default)
    {
        _logger.LogDebug("Generating chat title via GPT-4");

        var messages = new List<ChatMessage>
        {
            new SystemChatMessage(
                "You generate short titles for IT-support chat conversations. " +
                "Given the user's first message, return a 2 to 5 word title that " +
                "captures the topic. Plain text only — no quotes, no trailing " +
                "punctuation, no leading 'Re:' or similar prefixes, max 60 characters."),
            new UserChatMessage(firstMessage)
        };

        var options = new ChatCompletionOptions
        {
            MaxOutputTokenCount = 20,
            Temperature = 0.2f
        };

        var raw = await RetryHelper.ExecuteAsync(
            async ct =>
            {
                var completion = await _chatClient.CompleteChatAsync(messages, options, cancellationToken: ct);
                return completion.Value.Content[0].Text;
            },
            _logger,
            "GenerateChatTitle",
            cancellationToken: cancellationToken);

        return SanitizeTitle(raw);
    }

    /// <summary>
    /// Cleans up an LLM-generated title: trims, strips surrounding quotes, strips a
    /// trailing period, and caps length at 80 chars. Returns empty if the result
    /// would be unusable so the caller can skip the update.
    /// </summary>
    private static string SanitizeTitle(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return string.Empty;

        var title = raw.Trim();

        // Strip a matching pair of surrounding quotes (straight, smart, single).
        char[] quotes = { '"', '\'', '‘', '’', '“', '”' };
        while (title.Length >= 2 && quotes.Contains(title[0]) && quotes.Contains(title[^1]))
            title = title[1..^1].Trim();

        // Strip trailing punctuation (`.`, `…`, ';', ':').
        title = title.TrimEnd('.', '…', ';', ':').Trim();

        if (title.Length > 80) title = title[..80].TrimEnd() + "…";
        return title;
    }

    /// <summary>
    /// Maps our internal ChatTurnMessage to the OpenAI SDK's role-typed ChatMessage subclasses.
    /// </summary>
    private static ChatMessage ToSdkMessage(ChatTurnMessage msg)
    {
        switch (msg.Role)
        {
            case "user":
                return new UserChatMessage(msg.Content ?? string.Empty);

            case "assistant":
                if (msg.ToolCalls is { Count: > 0 })
                {
                    var sdkToolCalls = msg.ToolCalls
                        .Select(tc => ChatToolCall.CreateFunctionToolCall(tc.Id, tc.Name, BinaryData.FromString(tc.ArgumentsJson)))
                        .ToArray();
                    // Assistant content can be empty when only tool calls were issued.
                    var assistant = new AssistantChatMessage(sdkToolCalls);
                    if (!string.IsNullOrEmpty(msg.Content))
                        assistant.Content.Add(ChatMessageContentPart.CreateTextPart(msg.Content));
                    return assistant;
                }
                return new AssistantChatMessage(msg.Content ?? string.Empty);

            case "tool":
                return new ToolChatMessage(msg.ToolCallId ?? string.Empty, msg.Content ?? string.Empty);

            case "system":
                return new SystemChatMessage(msg.Content ?? string.Empty);

            default:
                // Treat unknown roles defensively as user messages.
                return new UserChatMessage(msg.Content ?? string.Empty);
        }
    }
}
