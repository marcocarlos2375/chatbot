namespace WS.Schatbot.Service.Web.Config;

public class JwtSettings
{
    public const string SectionName = "Jwt";
    public string Secret { get; set; } = string.Empty;
    public string Issuer { get; set; } = "ws-schatbot";
    public string Audience { get; set; } = "ws-schatbot-clients";
    public int ExpiryDays { get; set; } = 7;
}
