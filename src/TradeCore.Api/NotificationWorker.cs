using TradeCore.Infrastructure.Messaging;
namespace TradeCore.Api;
public sealed class NotificationWorker(IServiceScopeFactory scopes, ILogger<NotificationWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try {
                using var scope=scopes.CreateScope();
                var processor=scope.ServiceProvider.GetRequiredService<NotificationProcessor>();
                if (!await processor.ProcessNextAsync(stoppingToken)) await Task.Delay(TimeSpan.FromSeconds(5),stoppingToken);
            } catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested) { break; }
            catch (Exception) { logger.LogWarning("Notification processing failed; it will be retried."); await Task.Delay(TimeSpan.FromSeconds(5),stoppingToken); }
        }
    }
}
