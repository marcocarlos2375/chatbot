namespace WS.Schatbot.Service.Web.Config;

public class RateLimitSettings
{
    public const string SectionName = "RateLimit";
    public int ChatMessagePermitsPerMinute { get; set; } = 20;
    public int TicketCreatePermitsPerMinute { get; set; } = 10;
    public int ClassifyPermitsPerMinute { get; set; } = 5;
}
