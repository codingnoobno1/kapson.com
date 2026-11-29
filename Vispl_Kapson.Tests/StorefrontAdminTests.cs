using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Vispl_Kapson.Contracts.Storefront;
using Vispl_Kapson.DL.Enterprise;
using Xunit;

namespace Vispl_Kapson.Tests;

public sealed class StorefrontAdminTests
{
    private static async Task<ErpDbContext> CreateSeededDbAsync()
    {
        var opts = new DbContextOptionsBuilder<ErpDbContext>()
            .UseInMemoryDatabase($"storefront-admin-{Guid.NewGuid():N}")
            .Options;
        var db = new ErpDbContext(opts);
        var seeder = new ErpSeeder(db, NullLogger<ErpSeeder>.Instance);
        await seeder.InitializeAsync();
        return db;
    }

    [Fact]
    public async Task StoreVisibility_ExcludesWarehouses_AndTogglesIndependentOfErpIsActive()
    {
        await using var db = await CreateSeededDbAsync();
        var repo = new StorefrontAdminRepository(db);

        var dash = await repo.GetDashboardAsync();
        Assert.DoesNotContain(dash.StoreChannels, s => s.LocationCode == "WH-MOH-01");
        Assert.Contains(dash.StoreChannels, s => s.LocationCode == "STR-CHD-02" && s.ShowOnWebsite);

        // Attempting to show a Warehouse on kapson.com must be rejected
        var whRes = await repo.SaveStoreChannelConfigAsync(new StoreChannelConfigDto { LocationCode = "WH-MOH-01", ShowOnWebsite = true });
        Assert.False(whRes.Succeeded);
        Assert.Contains("Warehouse", whRes.Message);

        // Hiding STR-CHD-02 online keeps ERP Location IsActive = true
        var hideRes = await repo.SaveStoreChannelConfigAsync(new StoreChannelConfigDto { LocationCode = "STR-CHD-02", ShowOnWebsite = false, AllowClickAndCollect = false });
        Assert.True(hideRes.Succeeded);
        var erpLoc = await db.FinSysLocations.FirstAsync(l => l.LocationCode == "STR-CHD-02");
        Assert.True(erpLoc.IsActive);

        var after = await repo.GetDashboardAsync();
        Assert.All(after.StoreSkuAvailability.Where(a => a.LocationCode == "STR-CHD-02"), a => Assert.Equal(0, a.ComputedOnlineQty));
    }

    [Fact]
    public async Task StoreBrandMatrix_AndSafetyBuffer_ControlRealPerStoreAvailability()
    {
        await using var db = await CreateSeededDbAsync();
        var repo = new StorefrontAdminRepository(db);

        // STR-CHD-02 has KPS-TH-10001-NVY-M: OnHand=14, Reserved=2, default buffer=1 -> 11 live online
        var before = await repo.GetDashboardAsync();
        var row = before.StoreSkuAvailability.Single(a => a.LocationCode == "STR-CHD-02" && a.SkuCode == "KPS-TH-10001-NVY-M");
        Assert.Equal(11, row.ComputedOnlineQty);

        // Increase safety buffer to 5 -> online qty becomes 14 - 2 - 5 = 7
        var bufRes = await repo.SaveStoreSkuRuleAsync("STR-CHD-02", "KPS-TH-10001-NVY-M", true, false, 5);
        Assert.True(bufRes.Succeeded);
        var afterBuf = await repo.GetDashboardAsync();
        Assert.Equal(7, afterBuf.StoreSkuAvailability.Single(a => a.LocationCode == "STR-CHD-02" && a.SkuCode == "KPS-TH-10001-NVY-M").ComputedOnlineQty);

        // Hide TH-US brand at STR-CHD-02 -> online qty drops to 0 at STR-CHD-02 without affecting STR-CHD-01
        var toggleRes = await repo.ToggleStoreBrandAsync("STR-CHD-02", "TH-US", false);
        Assert.True(toggleRes.Succeeded);
        var afterBrandOff = await repo.GetDashboardAsync();
        Assert.Equal(0, afterBrandOff.StoreSkuAvailability.Single(a => a.LocationCode == "STR-CHD-02" && a.SkuCode == "KPS-TH-10001-NVY-M").ComputedOnlineQty);
        Assert.True(afterBrandOff.StoreSkuAvailability.Single(a => a.LocationCode == "STR-CHD-01" && a.SkuCode == "KPS-TH-10002-WHT-L").ComputedOnlineQty > 0);
    }

    [Fact]
    public async Task OnlinePricing_EnforcesMrpCeiling_Pm04DiscountCaps_AndKapsonsNowStoreOverride()
    {
        await using var db = await CreateSeededDbAsync();
        var repo = new StorefrontAdminRepository(db);

        // Above MRP (6499) -> blocked
        var aboveMrp = await repo.SaveOnlinePriceRuleAsync(new OnlinePriceRuleDto { SkuCode = "KPS-TH-10001-NVY-M", OnlineSellingPrice = 7000m });
        Assert.False(aboveMrp.Succeeded);
        Assert.Contains("MRP ceiling", aboveMrp.Message);

        // Core item > 15% discount (e.g. 5000 on 6499 = 23%) -> blocked by Scope PM-04
        var overCoreCap = await repo.SaveOnlinePriceRuleAsync(new OnlinePriceRuleDto { SkuCode = "KPS-TH-10001-NVY-M", OnlineSellingPrice = 5000m });
        Assert.False(overCoreCap.Succeeded);
        Assert.Contains("15%", overCoreCap.Message);

        // Valid KAPSONS NOW store-specific price on STR-CHD-02 (5699 on 6499 = 12.3% <= 15%) -> succeeds and overrides chain-wide 5849
        var storeOverride = await repo.SaveOnlinePriceRuleAsync(new OnlinePriceRuleDto { SkuCode = "KPS-TH-10001-NVY-M", LocationCode = "STR-CHD-02", OnlineSellingPrice = 5699m });
        Assert.True(storeOverride.Succeeded);

        var dash = await repo.GetDashboardAsync();
        var chd02 = dash.StoreSkuAvailability.Single(a => a.LocationCode == "STR-CHD-02" && a.SkuCode == "KPS-TH-10001-NVY-M");
        Assert.Equal(5699m, chd02.EffectiveOnlinePrice);
        Assert.Contains("KAPSONS NOW", chd02.PriceSource);
    }

    [Fact]
    public async Task LivePromoResolution_AndFifoSaleDeduction_WorkEndToEnd()
    {
        await using var db = await CreateSeededDbAsync();
        var repo = new StorefrontAdminRepository(db);

        // Live CRM campaign AWFASHION25 (25% off) resolves dynamically from SQL Campaigns
        var promo = await repo.ResolvePromoDiscountAsync("AWFASHION25", 10000m);
        Assert.True(promo.Matched);
        Assert.Equal(25m, promo.DiscountPercent);
        Assert.Equal(2500m, promo.DiscountAmount);

        // Deduct 3 pcs via FIFO at STR-CHD-02 (CostRate 3100 -> COGS 9300)
        var sale = await repo.DeductFifoStockForSaleAsync("STR-CHD-02", "KPS-TH-10001-NVY-M", 3, "PosSale", "POS-2611-01", "KPS-POS-0301");
        Assert.True(sale.Succeeded);
        Assert.Equal(9300m, sale.TotalCogs);

        var lot = await db.FinSysStockLots.SingleAsync(l => l.LotCode == "LOT-2611-014");
        Assert.Equal(11, lot.OnHandQty); // 14 - 3
    }
}
