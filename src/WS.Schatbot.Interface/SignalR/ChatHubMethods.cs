namespace WS.Schatbot.Interface.SignalR;

public static class ChatHubMethods
{
    // Client → Server
    public const string JoinSession = nameof(JoinSession);
    public const string LeaveSession = nameof(LeaveSession);
    public const string StopStream = nameof(StopStream);

    // Server → Client
    public const string ReceiveStreamChunk = nameof(ReceiveStreamChunk);
    public const string StreamCompleted = nameof(StreamCompleted);
    public const string StreamError = nameof(StreamError);
    public const string ToolExecuted = nameof(ToolExecuted);
}
