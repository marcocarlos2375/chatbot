using System.ComponentModel.DataAnnotations;

namespace WS.Schatbot.Interface.DTO.Auth;

public class UpdateProfileRequestDto
{
    [Required, MaxLength(200)]
    public string Name { get; set; } = string.Empty;

    [MaxLength(100)]
    public string? Role { get; set; }

    [MaxLength(100)]
    public string? Department { get; set; }

    [MaxLength(1000)]
    public string? Bio { get; set; }

    [MaxLength(8)]
    public string? Language { get; set; }
}
