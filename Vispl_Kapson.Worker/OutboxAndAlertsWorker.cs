using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.Worker;

/// <summary>
/// Modular background worker (aligned with Vispl.HRManagement.Worker).
/// Processes asynchronous ERP → Storefront outbox messages and periodic retail alerts
/// without blocking web request threads. Extractable into a dedicated K8s/VMSS worker pod later.
/// </summary>
public sealed class OutboxAndAlertsWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxAndAlertsWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Vispl_Kapson.Worker started (Outbox & Retail Alerts processor).");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(45), stoppingToken);
                await using var scope = scopeFactory.CreateAsyncScope();
                var repo = scope.ServiceProvider.GetRequiredService<IEnterprisePortalRepository>();
                var processed = await repo.ProcessPendingOutboxAsync(stoppingToken);
                if (processed > 0)
                {
                    logger.LogInformation("Vispl_Kapson.Worker processed {Count} ERP outbox event(s).", processed);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Vispl_Kapson.Worker cycle encountered a transient error; retrying next interval.");
            }
        }
    }
}
