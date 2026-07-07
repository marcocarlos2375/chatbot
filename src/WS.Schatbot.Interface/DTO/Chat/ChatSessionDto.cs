namespace WS.Schatbot.Interface.DTO.Chat;

public class ChatSessionDto
{
    public Guid ObjectId { get; set; }
    public long Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }
    public List<ChatMessageDto> Messages { get; set; } = new();
}
