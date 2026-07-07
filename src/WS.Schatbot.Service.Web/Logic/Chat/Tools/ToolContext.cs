namespace WS.Schatbot.Service.Web.Logic.Chat.Tools;

/// <summary>
/// Per-invocation context passed to every tool. Carries the authenticated user
/// and the chat session the tool is acting on behalf of.
/// </summary>
public sealed record ToolContext(string UserName, long ChatSessionId, Guid ChatSessionObjectId, bool IsAdmin);
