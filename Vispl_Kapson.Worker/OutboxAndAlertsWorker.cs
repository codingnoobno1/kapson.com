using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Vispl_Kapson.BM.ITF;

namespace Vispl_Kapson.Worker;

/// <summary>
/// Modular background worker (aligned with Vispl.HRManagement.Worker).
/// Drains Retail Core ERP accounting outbox events (Procurement GRN + 0.1% TCS, Own-Brand Direct Bills,
/// Store POS Settlements + FIFO COGS, and kapson.com Online Orders) into VISPL FinSys without blocking web threads.
/// </summary>
public sealed class OutboxAndAlertsWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxAndAlertsWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("Vispl_Kapson.Worker started (Retail Core ERP -> FinSys Outbox processor).");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
                await using var scope = scopeFactory.CreateAsyncScope();
                var portal = scope.ServiceProvider.GetRequiredService<IEnterprisePortalManager>();
                var result = await portal.DispatchErpOutboxToFinSysAsync(stoppingToken);
                if (result.Processed > 0 || result.Failed > 0)
                {
                    logger.LogInformation("Vispl_Kapson.Worker: {Message}", result.Message);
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
