namespace WS.Schatbot.Service.Web.Logic.Auth;

public class RateLimitedException : Exception
{
    public TimeSpan RetryAfter { get; }

    public RateLimitedException(TimeSpan retryAfter)
        : base($"Too many requests. Try again in {(int)Math.Ceiling(retryAfter.TotalSeconds)}s.")
    {
        RetryAfter = retryAfter;
    }
}
