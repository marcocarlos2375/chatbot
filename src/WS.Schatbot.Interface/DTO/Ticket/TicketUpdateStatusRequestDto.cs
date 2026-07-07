using System.ComponentModel.DataAnnotations;

namespace WS.Schatbot.Interface.DTO.Ticket;

public class TicketUpdateStatusRequestDto
{
    [Required]
    [AllowedValues("Open", "In Progress", "Resolved", "Closed")]
    public string Status { get; set; } = string.Empty;
}
