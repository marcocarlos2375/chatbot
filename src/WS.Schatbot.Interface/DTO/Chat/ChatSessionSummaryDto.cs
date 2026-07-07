namespace WS.Schatbot.Interface.DTO.Chat;

public class ChatSessionSummaryDto
{
    public Guid ObjectId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }
}
