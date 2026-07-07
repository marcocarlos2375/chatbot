namespace WS.Schatbot.Interface.DTO.Auth;

public class ProfileDto
{
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Role { get; set; }
    public string? Department { get; set; }
    public string? Bio { get; set; }
    public string? Language { get; set; }
    public bool IsEmailVerified { get; set; }
    public bool IsAdmin { get; set; }
}
