namespace WS.Schatbot.Interface.Constants;

/// <summary>
/// Canonical list of IT-team departments. Used in the employee directory, on
/// user profiles, and as the assignment target on tickets. Kept here (shared
/// project) so both backend validation and frontend dropdowns reference the
/// same source of truth.
/// </summary>
public static class Departments
{
    public const string ItHelpdesk = "IT Helpdesk";
    public const string Hardware = "Hardware";
    public const string Software = "Software";
    public const string Networking = "Networking";
    public const string Security = "Security";
    public const string AccountManagement = "Account Management";
    public const string Other = "Other";

    public static readonly IReadOnlyList<string> All = new[]
    {
        ItHelpdesk,
        Hardware,
        Software,
        Networking,
        Security,
        AccountManagement,
        Other
    };

    public static bool IsValid(string? value) => value is not null && All.Contains(value);
}
