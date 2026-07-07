namespace WS.Schatbot.Service.Web.Config;

public class MaintenanceSettings
{
    public const string SectionName = "Maintenance";
    public int SessionCleanupIntervalMinutes { get; set; } = 60;
    public int SessionIdleThresholdDays { get; set; } = 30;
}
