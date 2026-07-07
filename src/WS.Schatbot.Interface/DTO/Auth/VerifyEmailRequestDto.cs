using System.ComponentModel.DataAnnotations;

namespace WS.Schatbot.Interface.DTO.Auth;

public class VerifyEmailRequestDto
{
    [Required, EmailAddress]
    public string Email { get; set; } = string.Empty;

    [Required, StringLength(6, MinimumLength = 6)]
    public string Code { get; set; } = string.Empty;
}
