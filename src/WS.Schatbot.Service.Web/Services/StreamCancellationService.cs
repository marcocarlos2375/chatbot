using System.Collections.Concurrent;

namespace WS.Schatbot.Service.Web.Services;

public class StreamCancellationService
{
    private readonly ConcurrentDictionary<Guid, CancellationTokenSource> _activeStreams = new();

    public CancellationTokenSource Register(Guid sessionObjectId)
    {
        var cts = new CancellationTokenSource();
        _activeStreams[sessionObjectId] = cts;
        return cts;
    }

    public void Cancel(Guid sessionObjectId)
    {
        if (_activeStreams.TryRemove(sessionObjectId, out var cts))
        {
            cts.Cancel();
            cts.Dispose();
        }
    }

    public void Remove(Guid sessionObjectId)
    {
        if (_activeStreams.TryRemove(sessionObjectId, out var cts))
            cts.Dispose();
    }
}
