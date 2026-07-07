namespace WS.Schatbot.Client.Web.Areas.Chat.Model;

public class ChatMessageViewModel
{
    public Guid ObjectId { get; set; } = Guid.NewGuid();
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.Now;
    public bool IsStreaming { get; set; }

    // For tool-execution entries surfaced over SignalR (e.g. create_ticket result).
    public string? ToolName { get; set; }
    public object? ToolPayload { get; set; }

    public bool IsUser => Role == "user";
    public bool IsAssistant => Role == "assistant";
    public bool IsTool => Role == "tool";
}
