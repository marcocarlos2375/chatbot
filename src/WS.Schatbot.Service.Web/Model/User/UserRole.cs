namespace WS.Schatbot.Service.Web.Model.User;

public class UserRole
{
    public long Id { get; set; }
    public Guid ObjectId { get; set; } = Guid.NewGuid();
    public string UserName { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? ModifiedBy { get; set; }
    public DateTime? ModifiedAt { get; set; }
    public string? DeletedBy { get; set; }
    public DateTime? DeletedAt { get; set; }
}
