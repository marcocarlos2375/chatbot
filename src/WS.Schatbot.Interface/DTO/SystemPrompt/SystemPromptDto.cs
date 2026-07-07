namespace WS.Schatbot.Interface.DTO.SystemPrompt;

public class SystemPromptDto
{
    public Guid ObjectId { get; set; }
    public long Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Content { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? ModifiedAt { get; set; }
}
