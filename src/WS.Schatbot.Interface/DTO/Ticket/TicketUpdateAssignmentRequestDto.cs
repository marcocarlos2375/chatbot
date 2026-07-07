using System.ComponentModel.DataAnnotations;

namespace WS.Schatbot.Interface.DTO.Ticket;

public class TicketUpdateAssignmentRequestDto
{
    [StringLength(100)]
    public string? AssignedDepartment { get; set; }

    [EmailAddress, StringLength(200)]
    public string? AssignedToEmail { get; set; }
}
