namespace WS.Schatbot.Interface.DTO.Chat;

public class ChatMessageDto
{
    public Guid ObjectId { get; set; }
    public long Id { get; set; }
    public long FK_ChatSessionId { get; set; }
    public string Role { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
