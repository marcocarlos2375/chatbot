namespace WS.Schatbot.Client.Web.Areas.Ticket.Model;

public class TicketViewModel
{
    public Guid ObjectId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Priority { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public string? AssignedDepartment { get; set; }
    public string? AssignedToEmail { get; set; }
    public string? OcqTicketId { get; set; }
    public string CreatedBy { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}
