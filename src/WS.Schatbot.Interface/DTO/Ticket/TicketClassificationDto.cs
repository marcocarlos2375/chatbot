namespace WS.Schatbot.Interface.DTO.Ticket;

public class TicketClassificationDto
{
    public string SuggestedCategory { get; set; } = string.Empty;
    public string SuggestedPriority { get; set; } = string.Empty;
    public string Reasoning { get; set; } = string.Empty;
}
