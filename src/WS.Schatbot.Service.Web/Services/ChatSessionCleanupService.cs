using Microsoft.Extensions.Options;
using WS.Schatbot.Service.Web.Config;
using WS.Schatbot.Service.Web.Repository.Database;

namespace WS.Schatbot.Service.Web.Services;

public class ChatSessionCleanupService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly MaintenanceSettings _settings;
    private readonly ILogger<ChatSessionCleanupService> _logger;

    public ChatSessionCleanupService(
        IServiceScopeFactory scopeFactory,
        IOptions<MaintenanceSettings> options,
        ILogger<ChatSessionCleanupService> logger)
    {
        _scopeFactory = scopeFactory;
        _settings = options.Value;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation(
            "ChatSessionCleanupService started. Interval: {IntervalMinutes}min, IdleThreshold: {ThresholdDays} days",
            _settings.SessionCleanupIntervalMinutes, _settings.SessionIdleThresholdDays);

        while (!stoppingToken.IsCancellationRequested)
        {
            await Task.Delay(TimeSpan.FromMinutes(_settings.SessionCleanupIntervalMinutes), stoppingToken);
            if (stoppingToken.IsCancellationRequested) break;
            await RunCleanupAsync(stoppingToken);
        }
    }

    private async Task RunCleanupAsync(CancellationToken cancellationToken)
    {
        try
        {
            var idleThreshold = DateTime.UtcNow.AddDays(-_settings.SessionIdleThresholdDays);
            _logger.LogInformation("Running idle session cleanup. Threshold: {Threshold:u}", idleThreshold);

            using var scope = _scopeFactory.CreateScope();
            var chatRepository = scope.ServiceProvider.GetRequiredService<IChatRepository>();

            var deleted = await chatRepository.CleanupIdleSessionsAsync(idleThreshold, "system", cancellationToken);

            if (deleted > 0)
                _logger.LogInformation("Cleaned up {Count} idle chat sessions older than {Days} days", deleted, _settings.SessionIdleThresholdDays);
            else
                _logger.LogDebug("No idle sessions found to clean up");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error during idle session cleanup");
        }
    }
}
