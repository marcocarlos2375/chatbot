namespace WS.Schatbot.Service.Web.Config;

public class OcqApiSettings
{
    public const string SectionName = "OcqApi";

    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 30;
}
