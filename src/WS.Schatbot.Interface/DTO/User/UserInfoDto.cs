namespace WS.Schatbot.Interface.DTO.User;

public class UserInfoDto
{
    public string UserName { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Department { get; set; }
    public bool IsEmailVerified { get; set; }
    public bool IsAdmin { get; set; }
}
