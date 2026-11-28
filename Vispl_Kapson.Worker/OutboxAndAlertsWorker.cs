using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.Worker;

/// <summary>
/// Modular background worker (aligned with Vispl.HRManagement.Worker).
/// Drains Retail Core ERP accounting outbox events (Procurement GRN + 0.1% TCS, Own-Brand Direct Bills,
/// Store POS Settlements + FIFO COGS, and kapson.com Online Orders) into VISPL FinSys without blocking web threads,
/// coordinated across horizontally scaled replicas via SQL Server sp_getapplock.
/// </summary>
public sealed class OutboxAndAlertsWorker(
    IServiceScopeFactory scopeFactory,
    ILogger<OutboxAndAlertsWorker> logger,
    IDistributedWorkerLock? distributedLock = null,
    IConfiguration? configuration = null) : BackgroundService
{
    public const string LockName = "vispl.kapson.worker.erp-outbox";

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (configuration?.GetValue("Workers:Enabled", true) == false)
        {
            logger.LogInformation("Vispl_Kapson.Worker disabled via Workers:Enabled=false.");
            return;
        }

        logger.LogInformation("Vispl_Kapson.Worker started (Retail Core ERP -> FinSys Outbox processor).");
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(TimeSpan.FromSeconds(15), stoppingToken);
                await RunCycleAsync(stoppingToken);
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

    public async Task<bool> RunCycleAsync(CancellationToken stoppingToken)
    {
        IAsyncDisposable? lease = null;
        if (distributedLock is not null)
        {
            lease = await distributedLock.TryAcquireAsync(LockName, stoppingToken);
            if (lease is null)
            {
                logger.LogDebug("Vispl_Kapson.Worker skipped cycle; lock '{LockName}' held by another replica.", LockName);
                return false;
            }
        }

        await using var _ = lease;
        await using var scope = scopeFactory.CreateAsyncScope();
        var portal = scope.ServiceProvider.GetRequiredService<IEnterprisePortalManager>();
        var result = await portal.DispatchErpOutboxToFinSysAsync(stoppingToken);
        if (result.Processed > 0 || result.Failed > 0)
        {
            logger.LogInformation("Vispl_Kapson.Worker: {Message}", result.Message);
        }

        return true;
    }
}
