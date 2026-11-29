using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Contracts.Auth;
using Vispl_Kapson.Contracts.Enterprise;
using Vispl_Kapson.Contracts.Finance;
using Vispl_Kapson.Contracts.Platform;
using Vispl_Kapson.DL.ITF;
using Vispl_Kapson.Identity.Enterprise;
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

    [Fact]
    public void PortalLandingResolver_Routes_Admins_To_Chooser_SinglePortals_Home_And_Enforces_Rbac_On_Chosen_Portal()
    {
        var routing = new PortalRoutingOptions { ManagementBasePath = "/kapmanage" };
        var policy = new TenantChannelPolicyEntity
        {
            TenantKey = "kapson",
            IsActive = true,
            FinancePortalEnabled = true,
            PosPortalEnabled = true,
            HrPortalEnabled = false
        };

        // 1. Platform Admin with auto-detect -> /kapmanage Portal Chooser
        Assert.Equal("/kapmanage", PortalLandingResolver.ResolvePostLoginRedirect(AccountPortal.Platform, null, "auto", policy, routing));

        // 2. Platform Admin choosing Finance -> straight to /kapmanage/finance
        Assert.Equal("/kapmanage/finance", PortalLandingResolver.ResolvePostLoginRedirect(AccountPortal.Platform, null, "Finance", policy, routing));

        // 3. Platform Admin choosing Platform Admin -> straight to /kapmanage/admin/dashboard
        Assert.Equal("/kapmanage/admin/dashboard", PortalLandingResolver.ResolvePostLoginRedirect(AccountPortal.Platform, null, "Platform", policy, routing));

        // 4. Platform Admin choosing a disabled portal (HR) -> safely falls back to /kapmanage
        Assert.Equal("/kapmanage", PortalLandingResolver.ResolvePostLoginRedirect(AccountPortal.Platform, null, "Hr", policy, routing));

        // 5. Single-portal Finance user with auto-detect -> straight to /kapmanage/finance (skips redundant hub)
        Assert.Equal("/kapmanage/finance", PortalLandingResolver.ResolvePostLoginRedirect(AccountPortal.Finance, null, "auto", policy, routing));

        // 6. Single-portal POS user choosing unauthorized Finance -> strictly routed to own /kapmanage/pos?notice=routed_home
        Assert.Equal("/kapmanage/pos?notice=routed_home", PortalLandingResolver.ResolvePostLoginRedirect(AccountPortal.Pos, null, "Finance", policy, routing));

        // 7. Safe deep-link returnUrl honored; open redirect //evil.example rejected
        Assert.Equal("/kapmanage/admin/infra", PortalLandingResolver.ResolvePostLoginRedirect(AccountPortal.Platform, "/kapmanage/admin/infra", "Finance", policy, routing));
        Assert.Equal("/kapmanage/finance", PortalLandingResolver.ResolvePostLoginRedirect(AccountPortal.Finance, "//evil.example/steal", "auto", policy, routing));

        // 8. HR user lands directly on VISPL HRMS SSO dashboard (same-tab handoff, skipping stub)
        var hrPolicy = new TenantChannelPolicyEntity { TenantKey = "kapson", IsActive = true, HrPortalEnabled = true };
        var expectedHrSso = routing.ResolveHrmsSsoUrl("kapson", "/hr/kapson/dashboard");
        Assert.Equal(expectedHrSso, PortalLandingResolver.ResolvePostLoginRedirect(AccountPortal.Hr, null, "auto", hrPolicy, routing, "kapson"));
        Assert.Equal(expectedHrSso, PortalLandingResolver.ResolvePostLoginRedirect(AccountPortal.Platform, null, "Hr", hrPolicy, routing, "kapson"));
    }
}
