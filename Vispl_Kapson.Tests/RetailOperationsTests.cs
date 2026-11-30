using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Vispl_Kapson.Contracts.Enterprise;
using Vispl_Kapson.DL.Enterprise;
using Xunit;

namespace Vispl_Kapson.Tests;

public sealed class RetailOperationsTests
{
    private static async Task<ErpDbContext> CreateSeededDbAsync()
    {
        var opts = new DbContextOptionsBuilder<ErpDbContext>()
            .UseInMemoryDatabase($"retail-ops-{Guid.NewGuid():N}")
            .Options;
        var db = new ErpDbContext(opts);
        var seeder = new ErpSeeder(db, NullLogger<ErpSeeder>.Instance);
        await seeder.InitializeAsync();
        return db;
    }

    [Fact]
    public async Task PosBilling_EnforcesPm04Cap_DeductsFifo_PostsBalancedGl_AndRestoresOnReturn()
    {
        await using var db = await CreateSeededDbAsync();
        var ecom = new StorefrontAdminRepository(db);
        var reports = new FinSysReportsRepository(db);
        var ops = new RetailOperationsRepository(db, ecom);

        // Baseline balanced ledger
        var before = await reports.GetFinancialPackAsync();
        Assert.True(before.IsTrialBalanceBalanced);

        // 1. Core item KPS-TH-10001-NVY-M with 25% discount must be BLOCKED (PM-04 Core cap = 15%)
        var blocked = await ops.PostPosBillAsync(new PostPosBillRequest
        {
            StoreCode = "STR-CHD-02",
            TenderMode = "UPI",
            Lines = [new PostPosBillLineRequest { SkuCode = "KPS-TH-10001-NVY-M", Quantity = 1, LineDiscountPercent = 25m }]
        }, "KPS-POS-0301");
        Assert.False(blocked.Succeeded);
        Assert.Contains("PM-04", blocked.Message);

        // 2. Valid bill (2 pcs, 10% discount) deducts FIFO stock & posts balanced GL journal
        var ok = await ops.PostPosBillAsync(new PostPosBillRequest
        {
            StoreCode = "STR-CHD-02",
            CustomerName = "Aarav Sharma",
            TenderMode = "Card",
            Lines = [new PostPosBillLineRequest { SkuCode = "KPS-TH-10001-NVY-M", Quantity = 2, LineDiscountPercent = 10m }]
        }, "KPS-POS-0301");
        Assert.True(ok.Succeeded);
        Assert.NotNull(ok.Bill);
        Assert.Equal(6200m, ok.Bill!.TotalFifoCogs); // 2 * 3100

        var lotAfterSale = await db.FinSysStockLots.SingleAsync(l => l.LotCode == "LOT-2611-014");
        Assert.Equal(12, lotAfterSale.OnHandQty); // 14 - 2

        var afterSale = await reports.GetFinancialPackAsync();
        Assert.True(afterSale.IsTrialBalanceBalanced);
        Assert.Equal(afterSale.TotalAssets, afterSale.TotalLiabilitiesAndEquity);
        Assert.True(afterSale.RevenueYtd > before.RevenueYtd);

        // 3. Return the POS bill -> restores FIFO lot to 14 & keeps GL balanced!
        var ret = await ops.ReturnPosBillAsync(ok.Bill.Id, "KPS-POS-0301");
        Assert.True(ret.Succeeded);
        var lotAfterReturn = await db.FinSysStockLots.SingleAsync(l => l.LotCode == "LOT-2611-014");
        Assert.Equal(14, lotAfterReturn.OnHandQty);

        var afterReturn = await reports.GetFinancialPackAsync();
        Assert.True(afterReturn.IsTrialBalanceBalanced);
        Assert.Equal(before.RevenueYtd, afterReturn.RevenueYtd);
    }

    [Fact]
    public async Task ReplenishmentEngine_Detects45DayAgeingIst_AndVendorPortalAcknowledgesPo()
    {
        await using var db = await CreateSeededDbAsync();
        var ecom = new StorefrontAdminRepository(db);
        var ops = new RetailOperationsRepository(db, ecom);

        // Seeded LOT-2610-022 at STR-LDH-01 is 48 days old (>45d) -> must trigger IST_AGEING_REBALANCE
        var rep = await ops.GetReplenishmentDashboardAsync();
        Assert.True(rep.IstAgeingCount >= 1);
        Assert.Contains(rep.Recommendations, r => r.ActionType == "IST_AGEING_REBALANCE" && r.FromLocationCode == "STR-LDH-01");

        // Vendor B2B dashboard scoped to Tommy Hilfiger -> acknowledge PO
        var vnd = await ops.GetVendorDashboardAsync("tommy-hilfiger");
        Assert.NotEmpty(vnd.SellThrough);
        Assert.NotEmpty(vnd.PurchaseOrders);

        var firstPo = vnd.PurchaseOrders[0];
        var ack = await ops.AcknowledgeVendorPoAsync(firstPo.Id, "TH-SO-2026-8841", "KPS-VND-0401");
        Assert.True(ack.Succeeded);
        var updatedPo = await db.ProcurementOrders.SingleAsync(p => p.Id == firstPo.Id);
        Assert.Equal("TH-SO-2026-8841", updatedPo.BrandSoNumber);
    }
}
