namespace WS.Schatbot.Service.Web.Config;

public class AppSettings
{
    public const string SectionName = "App";

    public string ApplicationName { get; set; } = "WS.Schatbot";
    public string[] AllowedCorsOrigins { get; set; } = Array.Empty<string>();
    public string[] InitialAdmins { get; set; } = Array.Empty<string>();
}
