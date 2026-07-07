namespace WS.Schatbot.Interface.DTO.Chat;

public class ChatStreamChunkDto
{
    public Guid SessionObjectId { get; set; }
    public string Token { get; set; } = string.Empty;
    public bool IsComplete { get; set; }
}
