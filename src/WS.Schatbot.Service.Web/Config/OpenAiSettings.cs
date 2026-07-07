namespace WS.Schatbot.Service.Web.Config;

public class OpenAiSettings
{
    public const string SectionName = "OpenAI";

    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "gpt-4o";
    public string SystemPromptDefault { get; set; } = "You are a helpful IT support assistant for Wallstabe & Schneider. Help employees resolve IT issues efficiently.";
    public int MaxTokens { get; set; } = 2000;
    public double Temperature { get; set; } = 0.7;

    /// <summary>
    /// Hard upper bound on how long a single chat turn (streaming + tool calls)
    /// can run before we cancel and surface an error to the client. Guards against
    /// stalled OpenAI streams and runaway tool loops.
    /// </summary>
    public int ResponseTimeoutSeconds { get; set; } = 120;
}
