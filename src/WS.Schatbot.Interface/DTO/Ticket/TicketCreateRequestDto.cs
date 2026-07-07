using System.ComponentModel.DataAnnotations;

namespace WS.Schatbot.Interface.DTO.Ticket;

public class TicketCreateRequestDto
{
    [Required]
    [StringLength(500, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [Required]
    [StringLength(50_000, MinimumLength = 1)]
    public string Description { get; set; } = string.Empty;

    [Required]
    [StringLength(200, MinimumLength = 1)]
    public string Category { get; set; } = string.Empty;

    [Required]
    [AllowedValues("Low", "Medium", "High", "Critical")]
    public string Priority { get; set; } = string.Empty;

    [StringLength(100)]
    public string? AssignedDepartment { get; set; }

    [EmailAddress, StringLength(200)]
    public string? AssignedToEmail { get; set; }

    public long? FK_ChatSessionId { get; set; }
}
