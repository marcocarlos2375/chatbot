namespace WS.Schatbot.Service.Web.Helpers;

internal static class RetryHelper
{
    public static async Task<T> ExecuteAsync<T>(
        Func<CancellationToken, Task<T>> operation,
        ILogger logger,
        string operationName,
        int maxAttempts = 3,
        CancellationToken cancellationToken = default)
    {
        var delay = TimeSpan.FromSeconds(1);
        Exception? lastException = null;

        for (var attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                return await operation(cancellationToken);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception ex) when (attempt < maxAttempts && IsTransient(ex))
            {
                lastException = ex;
                logger.LogWarning(ex,
                    "{Operation} transient error on attempt {Attempt}/{MaxAttempts}, retrying in {DelayMs}ms",
                    operationName, attempt, maxAttempts, (int)delay.TotalMilliseconds);
                await Task.Delay(delay, cancellationToken);
                delay = TimeSpan.FromMilliseconds(delay.TotalMilliseconds * 2);
            }
        }

        throw lastException!;
    }

    private static bool IsTransient(Exception ex) =>
        ex is HttpRequestException or TimeoutException ||
        (ex is TaskCanceledException tce && tce.InnerException is TimeoutException);
}
