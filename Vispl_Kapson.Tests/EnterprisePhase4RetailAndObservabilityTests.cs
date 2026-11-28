using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using Vispl_Kapson.Api.Middleware;
using Vispl_Kapson.BM.Enterprise;
using Vispl_Kapson.Contracts.Enterprise;
using Vispl_Kapson.Contracts.Finance;
using Vispl_Kapson.DL.ITF;
using Vispl_Kapson.Identity.Shared;
using Xunit;

namespace Vispl_Kapson.Tests;

public sealed class EnterprisePhase4RetailAndObservabilityTests
{
    private sealed class StubEnterprisePortalRepo : IEnterprisePortalRepository
    {
        private long _seq;
        public List<(long Id, string EventType, string PayloadJson, bool Processed)> Outbox { get; } = [];

        public Task<PortalWorkspaceSnapshotDto> GetWorkspaceSnapshotAsync(string? allowedBrandCodes = null, CancellationToken ct = default) =>
            Task.FromResult(new PortalWorkspaceSnapshotDto());

        public Task UpdateMannequinStatusAsync(long id, string status, CancellationToken ct = default) => Task.CompletedTask;
        public Task AddOrUpdatePspdAsync(string storeCode, string storeName, string brandSlug, string brandName, string category, decimal floorSqFt, decimal dailyProfitInr, CancellationToken ct = default) => Task.CompletedTask;
        public Task AdvanceStoreProjectStageAsync(long id, CancellationToken ct = default) => Task.CompletedTask;
        public Task<ProcurementOrderDto?> ApproveProcurementGrnAsync(long id, CancellationToken ct = default) =>
            Task.FromResult<ProcurementOrderDto?>(new ProcurementOrderDto(
                id, "PO-2026-8801", "SO-TH-901", "tommy-hilfiger", "Tommy Hilfiger", "STR-CHD-01",
                "TH-OXF-01", 100, 100, 12m, 2500m, 5999m, "LOT-2026-01", "GRN Posted", false, 250m, DateTimeOffset.UtcNow));
        public Task ExecuteReplenishmentActionAsync(long id, CancellationToken ct = default) => Task.CompletedTask;
        public Task PostFinanceVoucherAsync(string voucherType, string accountHead, string counterparty, decimal baseAmount, bool applyAutoTcs, CancellationToken ct = default) => Task.CompletedTask;
        public Task CreateCampaignAsync(string name, string classification, decimal discountPercent, string promoCode, string channel, CancellationToken ct = default) => Task.CompletedTask;
        public Task ToggleAssetMaintenanceAsync(long id, string nextStatus, CancellationToken ct = default) => Task.CompletedTask;
        public Task CreateRoutedTicketAsync(string storeCode, string summary, string routedDepartment, string priority, CancellationToken ct = default) => Task.CompletedTask;
        public Task UpdateFilingStatusAsync(long id, string status, CancellationToken ct = default) => Task.CompletedTask;
        public Task UpdateQualityDecisionAsync(long id, string decision, CancellationToken ct = default) => Task.CompletedTask;
        public Task<string> CreateOwnBrandBatchAsync(string brandName, string category, string manufacturerName, string skuSeries, string eanPrefix, int quantity, decimal directBillAmount, CancellationToken ct = default) =>
            Task.FromResult("OB-2026-501");

        public Task EnqueueOutboxJournalAsync(JournalBatchEnvelope envelope, CancellationToken ct = default)
        {
            Outbox.Add((++_seq, RetailAccountingEventTypes.OutboxEnvelopeEventType, JsonSerializer.Serialize(envelope), false));
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<(long Id, string EventType, string PayloadJson)>> TakePendingOutboxAsync(int take = 25, CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<(long, string, string)>>(
                Outbox.Where(x => !x.Processed).Take(take).Select(x => (x.Id, x.EventType, x.PayloadJson)).ToList());

        public Task MarkOutboxProcessedAsync(long id, CancellationToken ct = default)
        {
            var idx = Outbox.FindIndex(x => x.Id == id);
            if (idx >= 0)
            {
                var item = Outbox[idx];
                Outbox[idx] = (item.Id, item.EventType, item.PayloadJson, true);
            }
            return Task.CompletedTask;
        }

        public Task<int> ProcessPendingOutboxAsync(CancellationToken ct = default) => Task.FromResult(0);
    }

    private sealed class RecordingFinSysRepo(string status = "Accepted") : IFinSysJournalRepository
    {
        public List<JournalBatchEnvelope> Ingested { get; } = [];

        public Task<JournalSubmissionReceipt> IngestBalancedBatchAsync(
            JournalBatchEnvelope envelope, decimal totalDebit, decimal totalCredit, CancellationToken ct = default)
        {
            Ingested.Add(envelope);
            return Task.FromResult(new JournalSubmissionReceipt(
                envelope.IdempotencyKey, status, $"JV-ERP-{Ingested.Count:D6}", totalDebit, totalCredit, DateTimeOffset.UtcNow, []));
        }

        public Task<JournalSubmissionReceipt?> GetReceiptAsync(string tenantKey, string idempotencyKey, CancellationToken ct = default) =>
            Task.FromResult<JournalSubmissionReceipt?>(null);

        public Task<FinSysReconciliationSummaryDto> GetReconciliationSummaryAsync(
            string tenantKey = "kapson", string? sourceSystem = null, string? financialYear = null, int take = 25, CancellationToken ct = default) =>
            Task.FromResult(new FinSysReconciliationSummaryDto(tenantKey, sourceSystem ?? "ALL", financialYear ?? "FY2026-27", 0, 0m, 0m, true, []));
    }

    private sealed class CapturingInnerHandler : HttpMessageHandler
    {
        public HttpRequestMessage? CapturedRequest { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CapturedRequest = request;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    [Fact]
    public void RetailAccountingJournalBuilder_Builds_Balanced_ProcurementGrn_OwnBrand_Pos_And_OnlineOrder_Journals()
    {
        var postingDate = new DateOnly(2026, 11, 28);

        // 1. Procurement GRN with Auto 0.1% TCS
        var grn = RetailAccountingJournalBuilder.BuildProcurementGrnWithTcs(
            "kapson", "PO-2026-1001", "tommy-hilfiger", "Tommy Hilfiger", "STR-CHD-01", "LOT-2026-01",
            baseAmount: 250000m, tcsAmount: 250m, postingDate: postingDate);
        Assert.Equal("KAPSON_ERP", grn.SourceSystem);
        Assert.Equal(RetailAccountingEventTypes.PurchaseBill, grn.EventType);
        Assert.Equal("FY2026-27", grn.FinancialYear);
        Assert.Equal(250250m, grn.Lines.Where(l => l.Direction == "DR").Sum(l => l.Amount));
        Assert.Equal(250250m, grn.Lines.Where(l => l.Direction == "CR").Sum(l => l.Amount));
        Assert.Contains(grn.Lines, l => l.NaturalAccountKey == RetailAccountingNaturalKeys.TaxTcs01Control && l.Amount == 250m);

        // 2. Own-Brand Direct Bill (AU-05)
        var ownBrand = RetailAccountingJournalBuilder.BuildOwnBrandDirectBill(
            "kapson", "OB-2026-701", "Kapsons Men", "Ludhiana Knitwear Co.", 180000m, 300, postingDate);
        Assert.Equal(RetailAccountingEventTypes.OwnBrandDirectBill, ownBrand.EventType);
        Assert.Equal(180000m, ownBrand.Lines.Where(l => l.Direction == "DR").Sum(l => l.Amount));
        Assert.Equal(180000m, ownBrand.Lines.Where(l => l.Direction == "CR").Sum(l => l.Amount));

        // 3. Store POS Settlement (+ 12% Output GST + 55% FIFO COGS)
        var pos = RetailAccountingJournalBuilder.BuildPosBillSettlement(
            "kapson", "STR-CHD-01", "POS-261128-100001", "Card / UPI", 11200m, 2, postingDate, "KPS-POS-0301");
        Assert.Equal(RetailAccountingEventTypes.PosSettlement, pos.EventType);
        Assert.Equal(5, pos.Lines.Count);
        Assert.Equal(10000m, pos.Lines.Single(l => l.NaturalAccountKey == RetailAccountingNaturalKeys.RevRetailPosSales).Amount);
        Assert.Equal(1200m, pos.Lines.Single(l => l.NaturalAccountKey == RetailAccountingNaturalKeys.TaxOutputGst).Amount);
        Assert.Equal(5500m, pos.Lines.Single(l => l.NaturalAccountKey == RetailAccountingNaturalKeys.ExpCogsFifo).Amount);
        Assert.Equal(pos.Lines.Where(l => l.Direction == "DR").Sum(l => l.Amount),
            pos.Lines.Where(l => l.Direction == "CR").Sum(l => l.Amount));

        // 4. Online Storefront Settlement (kapson.com)
        var online = RetailAccountingJournalBuilder.BuildOnlineOrderSettlement(
            "kapson", "KPS-20261128-4411", "STR-CHD-02", "UPI", 5600m, new DateOnly(2027, 2, 15));
        Assert.Equal("FY2026-27", online.FinancialYear); // Feb 2027 still belongs to Indian FY2026-27!
        Assert.Equal(RetailAccountingEventTypes.OnlineOrderSettlement, online.EventType);
        Assert.Equal(5000m, online.Lines.Single(l => l.NaturalAccountKey == RetailAccountingNaturalKeys.RevOnlineStoreSales).Amount);
        Assert.Equal(600m, online.Lines.Single(l => l.NaturalAccountKey == RetailAccountingNaturalKeys.TaxOutputGst).Amount);
        Assert.Equal(5600m, online.Lines.Where(l => l.Direction == "DR").Sum(l => l.Amount));
        Assert.Equal(5600m, online.Lines.Where(l => l.Direction == "CR").Sum(l => l.Amount));
    }

    [Fact]
    public async Task EnterprisePortalManager_Dispatches_Erp_Outbox_Journals_Into_FinSys_And_Marks_Processed()
    {
        var repo = new StubEnterprisePortalRepo();
        var finRepo = new RecordingFinSysRepo(status: "Accepted");
        var mgr = new EnterprisePortalManager(repo, new FinSysJournalManager(finRepo), NullLogger<EnterprisePortalManager>.Instance);

        await mgr.ApproveProcurementGrnAsync(10);
        await mgr.GenerateOwnBrandProductionBatchAsync("Kapsons Men", "Shirts", "Apex Mills", 200, 120000m);
        var billNo = await mgr.RecordPosBillSettlementAsync("STR-CHD-01", "UPI", 5600m, 2, "KPS-POS-0301");
        await mgr.EnqueueOnlineOrderSettlementAsync("KPS-ORD-9911", "STR-CHD-02", "Card", 8960m);

        Assert.StartsWith("POS-", billNo);
        // Online order was enqueued (waiting for worker/manual dispatch); first 3 already dispatched
        Assert.Equal(3, finRepo.Ingested.Count);
        Assert.Single(repo.Outbox, x => !x.Processed);

        var dispatch = await mgr.DispatchErpOutboxToFinSysAsync();
        Assert.Equal(1, dispatch.Processed);
        Assert.Equal(1, dispatch.PostedToFinSys);
        Assert.Equal(0, dispatch.Failed);
        Assert.Equal(4, finRepo.Ingested.Count);
        Assert.All(repo.Outbox, item => Assert.True(item.Processed));

        // DuplicateIgnored from FinSys must also mark outbox processed (idempotent replay safety)
        var dupFinRepo = new RecordingFinSysRepo(status: "DuplicateIgnored");
        var dupMgr = new EnterprisePortalManager(repo, new FinSysJournalManager(dupFinRepo), NullLogger<EnterprisePortalManager>.Instance);
        await dupMgr.EnqueueOnlineOrderSettlementAsync("KPS-ORD-9912", "STR-CHD-02", "UPI", 2240m);
        var dupRes = await dupMgr.DispatchErpOutboxToFinSysAsync();
        Assert.Equal(1, dupRes.PostedToFinSys);
        Assert.Equal(0, dupRes.Failed);
        Assert.All(repo.Outbox, item => Assert.True(item.Processed));
    }

    [Fact]
    public async Task CorrelationIdMiddleware_Preserves_Safe_Header_And_Replaces_Unsafe_Or_Missing_Header()
    {
        var middleware = new CorrelationIdMiddleware(_ => Task.CompletedTask, NullLogger<CorrelationIdMiddleware>.Instance);

        // Safe caller header preserved verbatim
        var safeCtx = new DefaultHttpContext();
        safeCtx.Request.Headers[CorrelationIdMiddleware.HeaderName] = "trace-phase4_e2e.001";
        await middleware.InvokeAsync(safeCtx);
        Assert.Equal("trace-phase4_e2e.001", safeCtx.TraceIdentifier);
        Assert.Equal("trace-phase4_e2e.001", safeCtx.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString());

        // Unsafe XSS/space header replaced with generated kps-* ID
        var unsafeCtx = new DefaultHttpContext();
        unsafeCtx.Request.Headers[CorrelationIdMiddleware.HeaderName] = "bad header <script>alert(1)</script>";
        await middleware.InvokeAsync(unsafeCtx);
        Assert.StartsWith("kps-", unsafeCtx.TraceIdentifier);
        Assert.Equal(unsafeCtx.TraceIdentifier, unsafeCtx.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString());

        // Missing header generates kps-* ID
        var missingCtx = new DefaultHttpContext();
        await middleware.InvokeAsync(missingCtx);
        Assert.StartsWith("kps-", missingCtx.TraceIdentifier);
        Assert.Equal(missingCtx.TraceIdentifier, missingCtx.Response.Headers[CorrelationIdMiddleware.HeaderName].ToString());
    }

    [Fact]
    public async Task CorrelationIdDelegatingHandler_Forwards_Active_HttpContext_TraceIdentifier()
    {
        var accessor = new HttpContextAccessor
        {
            HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-outbound-9988" }
        };
        var inner = new CapturingInnerHandler();
        var handler = new CorrelationIdDelegatingHandler(accessor) { InnerHandler = inner };
        using var client = new HttpClient(handler);

        await client.GetAsync("http://localhost:7000/api/internal/v1/kapmanage/summary");
        Assert.NotNull(inner.CapturedRequest);
        Assert.True(inner.CapturedRequest!.Headers.TryGetValues(CorrelationIdDelegatingHandler.HeaderName, out var vals));
        Assert.Equal("trace-outbound-9988", vals.Single());
    }
}
