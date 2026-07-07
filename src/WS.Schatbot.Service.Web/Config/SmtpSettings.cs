namespace WS.Schatbot.Service.Web.Config;

public class SmtpSettings
{
    public const string SectionName = "Smtp";
    public string Host { get; set; } = "localhost";
    public int Port { get; set; } = 1025;
    public bool UseSsl { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromAddress { get; set; } = "noreply@localhost";
    public string FromName { get; set; } = "WS IT Support";
}
