namespace WS.Schatbot.Interface.DTO.Chat;

/// <summary>
/// Pushed over SignalR when the chatbot executes a tool (e.g. create_ticket).
/// The frontend uses it to render an inline action card next to the assistant's text.
/// </summary>
public class ChatToolExecutionDto
{
    public Guid SessionObjectId { get; set; }
    public string ToolName { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public object? Payload { get; set; }
}
