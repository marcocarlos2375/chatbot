using System.Text;
using System.Text.Json;
using AutoMapper;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Options;
using OpenAI.Chat;
using WS.Schatbot.Interface.DTO.Chat;
using WS.Schatbot.Interface.DTO.Common;
using WS.Schatbot.Interface.SignalR;
using WS.Schatbot.Service.Web.Config;
using WS.Schatbot.Service.Web.Hubs;
using WS.Schatbot.Service.Web.Logic.Chat.Tools;
using WS.Schatbot.Service.Web.Logic.Rag;
using WS.Schatbot.Service.Web.Repository.Database;
using WS.Schatbot.Service.Web.Repository.OpenAI;
using WS.Schatbot.Service.Web.Services;
using WS.Schatbot.Service.Web.Services.Localization;
using ChatMessageEntity = WS.Schatbot.Service.Web.Model.Chat.ChatMessage;

namespace WS.Schatbot.Service.Web.Logic.Chat;

public class ChatLogic : IChatLogic
{
    private const int MaxToolCallIterations = 4;

    private readonly IChatRepository _chatRepository;
    private readonly IOpenAiRepository _openAiRepository;
    private readonly IKnowledgeBaseRepository _knowledgeBaseRepository;
    private readonly ISystemPromptRepository _systemPromptRepository;
    private readonly IUserRepository _userRepository;
    private readonly IUserRoleRepository _userRoleRepository;
    private readonly IRagSearchLogic _ragSearchLogic;
    private readonly IChatToolRegistry _toolRegistry;
    private readonly IHubContext<ChatHub> _hubContext;
    private readonly StreamCancellationService _streamCancellation;
    private readonly IMapper _mapper;
    private readonly OpenAiSettings _openAiSettings;
    private readonly ILogger<ChatLogic> _logger;

    public ChatLogic(
        IChatRepository chatRepository,
        IOpenAiRepository openAiRepository,
        IKnowledgeBaseRepository knowledgeBaseRepository,
        ISystemPromptRepository systemPromptRepository,
        IUserRepository userRepository,
        IUserRoleRepository userRoleRepository,
        IRagSearchLogic ragSearchLogic,
        IChatToolRegistry toolRegistry,
        IHubContext<ChatHub> hubContext,
        StreamCancellationService streamCancellation,
        IMapper mapper,
        IOptions<OpenAiSettings> openAiOptions,
        ILogger<ChatLogic> logger)
    {
        _chatRepository = chatRepository;
        _openAiRepository = openAiRepository;
        _knowledgeBaseRepository = knowledgeBaseRepository;
        _systemPromptRepository = systemPromptRepository;
        _userRepository = userRepository;
        _userRoleRepository = userRoleRepository;
        _ragSearchLogic = ragSearchLogic;
        _toolRegistry = toolRegistry;
        _hubContext = hubContext;
        _streamCancellation = streamCancellation;
        _mapper = mapper;
        _openAiSettings = openAiOptions.Value;
        _logger = logger;
    }

    public async Task<ChatSessionDto> GetOrCreateSessionAsync(Guid? sessionObjectId, string userName, CancellationToken cancellationToken = default)
    {
        if (sessionObjectId.HasValue)
        {
            var existing = await _chatRepository.GetSessionByObjectIdAsync(sessionObjectId.Value, cancellationToken);
            if (existing is not null)
                return _mapper.Map<ChatSessionDto>(existing);
        }

        _logger.LogInformation("Creating new chat session for user {UserName}", userName);
        var session = new Model.Chat.ChatSession
        {
            Title = "New conversation",
            CreatedBy = userName
        };
        var created = await _chatRepository.CreateSessionAsync(session, cancellationToken);
        return _mapper.Map<ChatSessionDto>(created);
    }

    public async Task<ChatSessionDto?> GetSessionAsync(Guid sessionObjectId, CancellationToken cancellationToken = default)
    {
        var session = await _chatRepository.GetSessionByObjectIdAsync(sessionObjectId, cancellationToken);
        return session is null ? null : _mapper.Map<ChatSessionDto>(session);
    }

    public async Task<IEnumerable<ChatSessionSummaryDto>> GetSessionsByUserAsync(string userName, CancellationToken cancellationToken = default)
    {
        var sessions = await _chatRepository.GetSessionsByUserAsync(userName, cancellationToken);
        return _mapper.Map<IEnumerable<ChatSessionSummaryDto>>(sessions);
    }

    public async Task<PaginatedResultDto<ChatSessionSummaryDto>> GetSessionsByUserPagedAsync(string userName, int page, int pageSize, CancellationToken cancellationToken = default)
    {
        var (items, totalCount) = await _chatRepository.GetSessionsByUserPagedAsync(userName, page, pageSize, cancellationToken);
        return new PaginatedResultDto<ChatSessionSummaryDto>
        {
            Items = _mapper.Map<IReadOnlyList<ChatSessionSummaryDto>>(items),
            Page = page,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    public async Task DeleteSessionAsync(Guid sessionObjectId, string userName, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Soft-deleting session {SessionObjectId} by user {UserName}", sessionObjectId, userName);
        await _chatRepository.SoftDeleteSessionAsync(sessionObjectId, userName, cancellationToken);
    }

    public async Task ProcessMessageAsync(Guid sessionObjectId, string userMessage, string userName, CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Processing message for session {SessionObjectId} from user {UserName}", sessionObjectId, userName);

        var session = await _chatRepository.GetSessionByObjectIdAsync(sessionObjectId, cancellationToken)
            ?? throw new KeyNotFoundException($"Chat session {sessionObjectId} not found.");

        // Detect "this is the first user message of the session" BEFORE we save it,
        // so we can kick off background title generation only on session opening.
        var isFirstUserMessage = !session.Messages.Any(m => m.DeletedAt == null);

        // Persist the user message immediately so subsequent retries can see it.
        var userMsg = new ChatMessageEntity
        {
            FK_ChatSessionId = session.Id,
            Role = "user",
            Content = userMessage,
            CreatedBy = userName
        };
        await _chatRepository.AddMessageAsync(userMsg, cancellationToken);

        if (isFirstUserMessage)
        {
            _ = GenerateAndSaveTitleAsync(session.Id, userMessage);
        }

        // Build the system prompt: base prompt + tool-usage guidance + KB + RAG context.
        var kbArticles = await _knowledgeBaseRepository.SearchAsync(userMessage, cancellationToken);
        var kbContext = BuildKnowledgeBaseContext(kbArticles);

        var ragContext = string.Empty;
        try
        {
            var ragResults = await _ragSearchLogic.SearchAsync(userMessage, cancellationToken);
            ragContext = BuildRagContext(ragResults);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "RAG search failed, continuing without document context");
        }

        var activePrompt = await _systemPromptRepository.GetActiveAsync(cancellationToken);
        var basePrompt = activePrompt?.Content ?? _openAiSettings.SystemPromptDefault;

        // Look up the user's language so the bot replies in DE / EN to match the UI.
        var userRecord = await _userRepository.GetByEmailAsync(userName, cancellationToken);
        var userLanguage = ServerStrings.Normalize(userRecord?.Language);
        var languageDirective = ServerStrings.Get("bot.language_directive", userLanguage);

        var systemPrompt = BuildSystemPrompt(basePrompt, kbContext, ragContext, languageDirective);

        // Build the initial turn history from persisted DB messages + this user message.
        // (userMsg was already saved above, so it's included via session.Messages reload.)
        var refreshed = await _chatRepository.GetSessionByObjectIdAsync(sessionObjectId, cancellationToken);
        var turns = (refreshed?.Messages ?? session.Messages)
            .Where(m => m.DeletedAt == null)
            .OrderBy(m => m.Id)
            .Select(m => new ChatTurnMessage { Role = m.Role, Content = m.Content })
            .ToList();

        var openAiTools = _toolRegistry.BuildOpenAiTools();
        var isAdmin = await _userRoleRepository.IsAdminAsync(userName, cancellationToken);
        var toolCtx = new ToolContext(userName, session.Id, sessionObjectId, isAdmin);
        var groupName = $"session_{sessionObjectId}";

        using var streamCts = _streamCancellation.Register(sessionObjectId);
        using var timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(Math.Max(15, _openAiSettings.ResponseTimeoutSeconds)));
        using var linkedCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, streamCts.Token, timeoutCts.Token);
        var streamToken = linkedCts.Token;

        var aggregateAssistantText = new StringBuilder();

        try
        {
            for (var iteration = 0; iteration < MaxToolCallIterations; iteration++)
            {
                var iterationText = new StringBuilder();
                var pendingCalls = new Dictionary<int, PendingToolCall>();
                ChatFinishReason? finishReason = null;

                await foreach (var ev in _openAiRepository.StreamChatCompletionAsync(turns, systemPrompt, openAiTools, streamToken))
                {
                    switch (ev.Kind)
                    {
                        case ChatStreamEventKind.TextDelta:
                            if (!string.IsNullOrEmpty(ev.Text))
                            {
                                iterationText.Append(ev.Text);
                                aggregateAssistantText.Append(ev.Text);
                                await _hubContext.Clients.Group(groupName)
                                    .SendAsync(ChatHubMethods.ReceiveStreamChunk, new ChatStreamChunkDto
                                    {
                                        SessionObjectId = sessionObjectId,
                                        Token = ev.Text,
                                        IsComplete = false
                                    }, CancellationToken.None);
                            }
                            break;

                        case ChatStreamEventKind.ToolCallDelta:
                            var index = ev.ToolCallIndex ?? 0;
                            if (!pendingCalls.TryGetValue(index, out var pending))
                            {
                                pending = new PendingToolCall();
                                pendingCalls[index] = pending;
                            }
                            if (!string.IsNullOrEmpty(ev.ToolCallId)) pending.Id = ev.ToolCallId;
                            if (!string.IsNullOrEmpty(ev.ToolName)) pending.Name = ev.ToolName;
                            if (!string.IsNullOrEmpty(ev.ArgumentsDelta)) pending.Arguments.Append(ev.ArgumentsDelta);
                            break;

                        case ChatStreamEventKind.Finished:
                            finishReason = ev.FinishReason;
                            break;
                    }
                }

                if (finishReason == ChatFinishReason.ToolCalls && pendingCalls.Count > 0)
                {
                    // Append the assistant's tool-call message to the running history so the
                    // model sees its own call when we re-invoke.
                    var assistantCalls = pendingCalls.Values
                        .Where(p => !string.IsNullOrEmpty(p.Id) && !string.IsNullOrEmpty(p.Name))
                        .Select(p => new ChatTurnToolCall(p.Id!, p.Name!, p.Arguments.Length == 0 ? "{}" : p.Arguments.ToString()))
                        .ToList();

                    turns.Add(new ChatTurnMessage
                    {
                        Role = "assistant",
                        Content = iterationText.Length > 0 ? iterationText.ToString() : null,
                        ToolCalls = assistantCalls
                    });

                    foreach (var call in assistantCalls)
                    {
                        var (modelMessage, summary, payload) = await ExecuteToolAsync(call, toolCtx, streamToken);
                        turns.Add(new ChatTurnMessage
                        {
                            Role = "tool",
                            Content = modelMessage,
                            ToolCallId = call.Id
                        });

                        await _hubContext.Clients.Group(groupName)
                            .SendAsync(ChatHubMethods.ToolExecuted, new ChatToolExecutionDto
                            {
                                SessionObjectId = sessionObjectId,
                                ToolName = call.Name,
                                Summary = summary,
                                Payload = payload
                            }, CancellationToken.None);
                    }

                    // Loop again — the model will now produce its natural-language response.
                    continue;
                }

                // Stop / Length / ContentFilter — end of conversation turn.
                if (finishReason != ChatFinishReason.Stop)
                    _logger.LogInformation("Stream ended with finish reason {Reason} for session {SessionObjectId}", finishReason, sessionObjectId);
                break;
            }

            // Persist the final assistant text (concatenation of any text emitted across iterations).
            if (aggregateAssistantText.Length > 0)
            {
                var assistantMsg = new ChatMessageEntity
                {
                    FK_ChatSessionId = session.Id,
                    Role = "assistant",
                    Content = aggregateAssistantText.ToString(),
                    CreatedBy = "assistant"
                };
                await _chatRepository.AddMessageAsync(assistantMsg, CancellationToken.None);
            }

            await _hubContext.Clients.Group(groupName)
                .SendAsync(ChatHubMethods.StreamCompleted, new ChatStreamChunkDto
                {
                    SessionObjectId = sessionObjectId,
                    Token = string.Empty,
                    IsComplete = true
                }, CancellationToken.None);

            _logger.LogInformation("Message processing completed for session {SessionObjectId}", sessionObjectId);
        }
        catch (OperationCanceledException) when (streamCts.IsCancellationRequested)
        {
            _logger.LogInformation("Stream cancelled by user for session {SessionObjectId}", sessionObjectId);

            if (aggregateAssistantText.Length > 0)
            {
                var partialMsg = new ChatMessageEntity
                {
                    FK_ChatSessionId = session.Id,
                    Role = "assistant",
                    Content = aggregateAssistantText.ToString(),
                    CreatedBy = "assistant"
                };
                await _chatRepository.AddMessageAsync(partialMsg, CancellationToken.None);
            }

            await _hubContext.Clients.Group(groupName)
                .SendAsync(ChatHubMethods.StreamCompleted, new ChatStreamChunkDto
                {
                    SessionObjectId = sessionObjectId,
                    Token = string.Empty,
                    IsComplete = true
                }, CancellationToken.None);
        }
        catch (OperationCanceledException) when (timeoutCts.IsCancellationRequested)
        {
            _logger.LogWarning("Stream timed out after {Seconds}s for session {SessionObjectId}",
                _openAiSettings.ResponseTimeoutSeconds, sessionObjectId);

            // Save whatever the model produced so far so the user doesn't lose context.
            if (aggregateAssistantText.Length > 0)
            {
                var partialMsg = new ChatMessageEntity
                {
                    FK_ChatSessionId = session.Id,
                    Role = "assistant",
                    Content = aggregateAssistantText.ToString(),
                    CreatedBy = "assistant"
                };
                await _chatRepository.AddMessageAsync(partialMsg, CancellationToken.None);
            }

            await _hubContext.Clients.Group(groupName)
                .SendAsync(ChatHubMethods.StreamError,
                    $"Response timed out after {_openAiSettings.ResponseTimeoutSeconds} seconds. Please try again.",
                    CancellationToken.None);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error during GPT-4 stream for session {SessionObjectId}", sessionObjectId);
            await _hubContext.Clients.Group(groupName)
                .SendAsync(ChatHubMethods.StreamError, "An error occurred while processing your request.", CancellationToken.None);
        }
        finally
        {
            _streamCancellation.Remove(sessionObjectId);
        }
    }

    /// <summary>
    /// Fire-and-forget: turns the user's first message into a 2–5 word title and
    /// updates TChatSession.Title. Failures are logged and swallowed — the
    /// placeholder title stays in place so the user simply sees "New conversation".
    /// </summary>
    private async Task GenerateAndSaveTitleAsync(long sessionId, string firstMessage)
    {
        try
        {
            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            var title = await _openAiRepository.GenerateChatTitleAsync(firstMessage, cts.Token);
            if (string.IsNullOrWhiteSpace(title)) return;

            await _chatRepository.UpdateSessionTitleAsync(sessionId, title, CancellationToken.None);
            _logger.LogInformation("Generated title for session {Id}: {Title}", sessionId, title);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to generate chat title for session {Id}", sessionId);
        }
    }

    private async Task<(string ModelMessage, string Summary, object? Payload)> ExecuteToolAsync(
        ChatTurnToolCall call, ToolContext ctx, CancellationToken ct)
    {
        JsonElement args;
        try
        {
            args = JsonDocument.Parse(call.ArgumentsJson).RootElement.Clone();
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "Tool {Name} arguments are not valid JSON: {Args}", call.Name, call.ArgumentsJson);
            var errMsg = JsonSerializer.Serialize(new { ok = false, error = "Invalid JSON arguments." });
            return (errMsg, $"{call.Name}: invalid arguments", null);
        }

        var result = await _toolRegistry.DispatchAsync(call.Name, args, ctx, ct);
        if (result is null)
        {
            var errMsg = JsonSerializer.Serialize(new { ok = false, error = $"Unknown tool '{call.Name}'." });
            return (errMsg, $"Unknown tool: {call.Name}", null);
        }

        return (result.ModelMessage, result.UiSummary, result.UiPayload);
    }

    private sealed class PendingToolCall
    {
        public string? Id { get; set; }
        public string? Name { get; set; }
        public StringBuilder Arguments { get; } = new();
    }

    private static string BuildSystemPrompt(string basePrompt, string kbContext, string ragContext = "", string languageDirective = "")
    {
        var prompt = basePrompt;

        if (!string.IsNullOrWhiteSpace(languageDirective))
            prompt = languageDirective + "\n\n" + prompt;

        prompt += """


            How to respond:
            1. ANSWER FIRST. Try to help the user directly using the knowledge base excerpts,
               document context, and your own knowledge. Walk them through troubleshooting
               steps when appropriate. Do NOT volunteer to create a ticket on the first turn
               of a new problem — attempt to resolve it first.
            2. OFFER A TICKET AS A FALLBACK. Only after you have tried to help and the user
               cannot resolve the issue (or you don't have enough information to solve it),
               ask: "Would you like me to open a support ticket for the IT team?" Wait for
               them to say yes before proposing parameters.
            3. HONOR EXPLICIT REQUESTS IMMEDIATELY. If the user clearly asks to create a
               ticket ("create a ticket", "open a support ticket", "log this", "report this
               issue"), skip the troubleshooting step and go straight to proposing the
               ticket parameters.
            4. ALWAYS PROPOSE AND CONFIRM BEFORE CALLING create_ticket. State the proposed
               title, category, priority, description, AND assigned department in plain
               text, then wait for the user to say "yes" / "confirm" / "create it" in their
               NEXT message. Only call the create_ticket tool after that explicit
               confirmation. Never call create_ticket unprompted.

            Tools available:
            - search_kb: search the internal knowledge base + uploaded documents. Use this
              proactively when troubleshooting to look up internal articles.
            - search_products: list Wallstabe & Schneider products from our catalog
              (sealing technology — O-Ringe, R-Ringe, Rahmendichtungen, Profildichtungen,
              Präzisionsformteile, Verbundteile, Membranen, Beschichtungen). Call this
              whenever the user asks what the company makes, sells, or supports
              ("do you make O-rings?", "what sealing products do you have?",
              "welche Membranen führt ihr?", "products for automotive"). Filter by
              category and/or free-text query; call with no args to list everything.
            - list_my_tickets: list the current user's existing tickets (titles +
              status only). Use when the user asks about their own tickets in general
              ("what's open?", "did I report this already?").
            - get_ticket: fetch ONE ticket with its full content, including the full
              description. Call this when the user asks about a SPECIFIC ticket — by
              id or by title ("what's the description of the monitor ticket?",
              "details on my VPN ticket"). list_my_tickets does NOT include
              descriptions, so use get_ticket whenever the user wants details.
            - update_ticket: edit a ticket — change its title, description, category,
              priority, status, or assigned department. Identify the ticket by id or
              title. Include ONLY the fields you want to change. For simple changes
              (status / priority / department) act directly. For destructive ones
              (rewriting title or description), propose the new value first and wait
              for confirmation. Examples: "close the monitor ticket" →
              update_ticket({title_query:"monitor", status:"Closed"}).
              "Move my VPN ticket to Networking" → update_ticket({title_query:"VPN",
              assigned_department:"Networking"}).
            - find_employees: look up people in the employee directory. Call this for
              BOTH narrow questions ("who handles VPN?", "who's in Networking?", "is
              there a sysadmin?") AND broad ones ("list all employees", "show me the
              team", "who works here?"). When the user asks for everyone, call this
              tool with no arguments — both `department` and `query` are optional.
            - get_current_datetime: returns the current date, time, day of week and
              timezone. Call this whenever you need to know the actual current date/time
              instead of guessing — for "what's today's date?", "is today Friday?", or
              when reasoning about how recent something is.
            - get_weather: returns current weather (temperature, condition, wind) for a
              named location. Call this whenever the user asks about the weather, the
              temperature, or sky conditions in a city.
            - create_ticket: open a ticket. Only call after the propose-and-confirm step.
              You must pick an assigned_department for routing.

            Ticket categories: Hardware, Software, Network, Account / Access, Email, Printer, Other.
            Ticket priorities: Low, Medium, High, Critical.
            Departments (used to route the ticket to the right team):
              - Hardware: hardware + printer issues
              - Software: application/OS issues
              - Networking: VPN, Wi-Fi, connectivity
              - Security: suspicious activity, phishing, lost devices
              - Account Management: email, password, access, account provisioning
              - IT Helpdesk: general questions, anything that doesn't fit elsewhere
              - Other: only when nothing above applies
            """;

        if (!string.IsNullOrEmpty(kbContext))
            prompt += $"\n\nRelevant knowledge base articles:\n{kbContext}";
        if (!string.IsNullOrEmpty(ragContext))
            prompt += $"\n\nRelevant document excerpts:\n{ragContext}";
        return prompt;
    }

    private static string BuildKnowledgeBaseContext(IEnumerable<Model.KnowledgeBase.KnowledgeArticle> articles)
    {
        var list = articles.Take(3).ToList();
        if (!list.Any()) return string.Empty;

        return string.Join("\n---\n", list.Select(a => $"Title: {a.Title}\n{a.Content}"));
    }

    private static string BuildRagContext(IReadOnlyList<Interface.DTO.Rag.RagSearchResultDto> results)
    {
        if (results.Count == 0) return string.Empty;

        return string.Join("\n---\n", results.Select(r =>
            $"Source: {r.SourceFileName} (relevance: {r.Score:F2})\n{r.Content}"));
    }
}
