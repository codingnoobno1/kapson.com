using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Contracts.Enterprise;
using Vispl_Kapson.Contracts.Finance;
using Vispl_Kapson.DL.ITF;
using Vispl_Kapson.Worker;
using Xunit;

namespace Vispl_Kapson.Tests;

public sealed class EnterprisePhase5HardeningTests
{
    private sealed class StubLease : IAsyncDisposable
    {
        public bool Disposed { get; private set; }
        public ValueTask DisposeAsync()
        {
            Disposed = true;
            return ValueTask.CompletedTask;
        }
    }

    private sealed class StubDistributedLock(bool allowAcquire) : IDistributedWorkerLock
    {
        public string? LastLockName { get; private set; }
        public StubLease? LastLease { get; private set; }

        public Task<IAsyncDisposable?> TryAcquireAsync(string lockName, CancellationToken ct = default)
        {
            LastLockName = lockName;
            if (!allowAcquire) return Task.FromResult<IAsyncDisposable?>(null);
            LastLease = new StubLease();
            return Task.FromResult<IAsyncDisposable?>(LastLease);
        }
    }

    private sealed class CountingPortalManager : IEnterprisePortalManager
    {
        public int DispatchCalls { get; private set; }

        public Task<PortalWorkspaceSnapshotDto> GetWorkspaceSnapshotAsync(string? allowedBrandCodes = null, CancellationToken ct = default) =>
            Task.FromResult(new PortalWorkspaceSnapshotDto());
        public Task UpdateMannequinStatusAsync(long id, string status, CancellationToken ct = default) => Task.CompletedTask;
        public Task SavePspdAllocationAsync(string storeCode, string storeName, string brandSlug, string brandName, string category, decimal floorSqFt, decimal dailyProfitInr, CancellationToken ct = default) => Task.CompletedTask;
        public Task AdvanceStoreProjectStageAsync(long id, CancellationToken ct = default) => Task.CompletedTask;
        public Task ApproveProcurementGrnAsync(long id, CancellationToken ct = default) => Task.CompletedTask;
        public Task ExecuteReplenishmentActionAsync(long id, CancellationToken ct = default) => Task.CompletedTask;
        public Task PostFinanceVoucherAsync(string voucherType, string accountHead, string counterparty, decimal baseAmount, bool applyAutoTcs, CancellationToken ct = default) => Task.CompletedTask;
        public Task<(bool Succeeded, string Message)> CreateCampaignAsync(string name, string classification, decimal discountPercent, string promoCode, string channel, CancellationToken ct = default) =>
            Task.FromResult((true, "OK"));
        public Task ToggleAssetMaintenanceAsync(long id, string nextStatus, CancellationToken ct = default) => Task.CompletedTask;
        public Task<string> RouteDepartmentRequestAsync(string storeCode, string summary, string priority, CancellationToken ct = default) =>
            Task.FromResult("Operations");
        public Task UpdateFilingStatusAsync(long id, string status, CancellationToken ct = default) => Task.CompletedTask;
        public Task UpdateQualityDecisionAsync(long id, string decision, CancellationToken ct = default) => Task.CompletedTask;
        public Task<(string SkuSeries, string EanPrefix)> GenerateOwnBrandProductionBatchAsync(string brandName, string category, string manufacturerName, int quantity, decimal directBillAmount, CancellationToken ct = default) =>
            Task.FromResult(("SKU", "EAN"));
        public Task<string> RecordPosBillSettlementAsync(string storeCode, string posMode, decimal totalAmount, int itemCount, string billedBy, CancellationToken ct = default) =>
            Task.FromResult("POS-1");
        public Task EnqueueOnlineOrderSettlementAsync(string orderNumber, string? fulfillingStoreCode, string paymentMethod, decimal totalAmount, CancellationToken ct = default) =>
            Task.CompletedTask;

        public Task<ErpOutboxDispatchResultDto> DispatchErpOutboxToFinSysAsync(CancellationToken ct = default)
        {
            DispatchCalls++;
            return Task.FromResult(new ErpOutboxDispatchResultDto(1, 1, 0, DateTimeOffset.UtcNow, "Dispatched"));
        }
    }

    [Fact]
    public async Task OutboxAndAlertsWorker_Skips_Cycle_When_DistributedLock_Is_Held_And_Disposes_When_Acquired()
    {
        var mgr = new CountingPortalManager();
        var services = new ServiceCollection();
        services.AddScoped<IEnterprisePortalManager>(_ => mgr);
        using var provider = services.BuildServiceProvider();
        var scopeFactory = provider.GetRequiredService<IServiceScopeFactory>();

        // 1. Lock held by another replica -> worker skips cleanly without dispatching
        var busyLock = new StubDistributedLock(allowAcquire: false);
        var busyWorker = new OutboxAndAlertsWorker(scopeFactory, NullLogger<OutboxAndAlertsWorker>.Instance, busyLock);
        var ranWhileBusy = await busyWorker.RunCycleAsync(CancellationToken.None);
        Assert.False(ranWhileBusy);
        Assert.Equal(OutboxAndAlertsWorker.LockName, busyLock.LastLockName);
        Assert.Equal(0, mgr.DispatchCalls);

        // 2. Lock acquired -> dispatches outbox once and releases lease cleanly
        var freeLock = new StubDistributedLock(allowAcquire: true);
        var activeWorker = new OutboxAndAlertsWorker(scopeFactory, NullLogger<OutboxAndAlertsWorker>.Instance, freeLock);
        var ranWhenFree = await activeWorker.RunCycleAsync(CancellationToken.None);
        Assert.True(ranWhenFree);
        Assert.Equal(1, mgr.DispatchCalls);
        Assert.NotNull(freeLock.LastLease);
        Assert.True(freeLock.LastLease!.Disposed);
    }

    [Fact]
    public async Task OutboxAndAlertsWorker_Respects_WorkersEnabled_False()
    {
        var services = new ServiceCollection();
        using var provider = services.BuildServiceProvider();
        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Workers:Enabled"] = "false" })
            .Build();

        var worker = new OutboxAndAlertsWorker(
            provider.GetRequiredService<IServiceScopeFactory>(),
            NullLogger<OutboxAndAlertsWorker>.Instance,
            distributedLock: null,
            configuration: cfg);

        await worker.StartAsync(CancellationToken.None);
        Assert.NotNull(worker.ExecuteTask);
        await worker.ExecuteTask!;
        Assert.True(worker.ExecuteTask.IsCompletedSuccessfully);
    }
}
