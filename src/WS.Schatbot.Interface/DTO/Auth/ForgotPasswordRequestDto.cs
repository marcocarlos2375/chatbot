using System.ComponentModel.DataAnnotations;

namespace WS.Schatbot.Interface.DTO.Auth;

public class ForgotPasswordRequestDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;
}
