using System.ComponentModel.DataAnnotations;

namespace WS.Schatbot.Interface.DTO.Ticket;

/// <summary>Edit the user-facing ticket fields. Status, assignment, and audit
/// fields are intentionally NOT here — they use their own endpoints.</summary>
public class TicketUpdateRequestDto
{
    [Required, StringLength(500, MinimumLength = 1)]
    public string Title { get; set; } = string.Empty;

    [Required, StringLength(50_000, MinimumLength = 1)]
    public string Description { get; set; } = string.Empty;

    [Required, StringLength(200, MinimumLength = 1)]
    public string Category { get; set; } = string.Empty;

    [Required, AllowedValues("Low", "Medium", "High", "Critical")]
    public string Priority { get; set; } = string.Empty;

    /// <summary>Routing department. Anyone who can edit the ticket can change this.
    /// Assignee email is intentionally NOT here — it stays on the admin-only
    /// /assignment endpoint.</summary>
    [StringLength(100)]
    public string? AssignedDepartment { get; set; }
}
