using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Vispl_Kapson.BM.Excel;
using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Contracts.Finance;
using Vispl_Kapson.DL.Enterprise;
using Xunit;

namespace Vispl_Kapson.Tests;

public sealed class FinSysCoreAndExcelTests
{
    private static async Task<ErpDbContext> CreateSeededDbAsync()
    {
        var opts = new DbContextOptionsBuilder<ErpDbContext>()
            .UseInMemoryDatabase($"finsys-core-{Guid.NewGuid():N}")
            .Options;
        var db = new ErpDbContext(opts);
        var seeder = new ErpSeeder(db, NullLogger<ErpSeeder>.Instance);
        await seeder.InitializeAsync();
        return db;
    }

    [Fact]
    public async Task SaveItem_AutoGenerates_ProductNo_Style_Sku_OwnBrandEan_And_LocksFifo()
    {
        await using var db = await CreateSeededDbAsync();
        var repo = new FinSysCoreRepository(db);

        var saved = await repo.SaveItemAsync(new FinSysItemDto
        {
            ItemName = "Kap Men Signature Bandhgala",
            BrandCode = "KM-IN",
            Category = "Tailoring",
            Colour = "Charcoal",
            Size = "L",
            HsnCode = "6203",
            BasicRate = 3200m,
            Mrp = 7999m,
            Classification = "Fashion",
            ValuationMethod = "WeightedAverage" // must be overridden to FIFO for Garment
        });

        Assert.True(saved.ProductNumber > 10008);
        Assert.Equal($"GS-{saved.ProductNumber}", saved.StyleCode);
        Assert.StartsWith($"KPS-KM-{saved.ProductNumber}-", saved.SkuCode);
        Assert.Equal(13, saved.EanBarcode.Length);
        Assert.StartsWith("8904120", saved.EanBarcode);
        Assert.Equal(12m, saved.GstRatePercent);
        Assert.Equal("FIFO", saved.ValuationMethod);
    }

    [Fact]
    public async Task PostGrn_BlocksUnmappedBrandSize_And_PostsAutoTcsWhenMapped()
    {
        await using var db = await CreateSeededDbAsync();
        var repo = new FinSysCoreRepository(db);

        // Unmapped brand size '99' must BLOCK GRN per Scope Table 16
        var blocked = await repo.PostStockReceiptAsync(new PostStockReceiptRequest
        {
            MovementType = "GRN",
            LocationCode = "WH-MOH-01",
            SkuCode = "KPS-TH-10001-NVY-M",
            Quantity = 10,
            CostRate = 3100m,
            Mrp = 6499m,
            BrandSizeInput = "99"
        }, "KPS-FIN-0201");

        Assert.False(blocked.Succeeded);
        Assert.Contains("GRN Blocked", blocked.Message);

        // Mapped brand size '06' + colour 'DW5' must succeed and post 0.1% TCS voucher
        var ok = await repo.PostStockReceiptAsync(new PostStockReceiptRequest
        {
            MovementType = "GRN",
            LocationCode = "WH-MOH-01",
            SkuCode = "KPS-TH-10001-NVY-M",
            PurchaseBillNo = "TH-INV-999",
            Quantity = 10,
            CostRate = 3100m,
            Mrp = 6499m,
            BrandSizeInput = "06",
            BrandColourInput = "DW5"
        }, "KPS-FIN-0201");

        Assert.True(ok.Succeeded);
        var voucher = await db.FinanceVouchers.FirstOrDefaultAsync(v => v.VoucherNumber == $"FIN-{ok.DocumentNo}");
        Assert.NotNull(voucher);
        Assert.Equal(31000m, voucher.BaseAmount);
        Assert.Equal(31.00m, voucher.TcsAmount); // 0.1% auto TCS
    }

    [Fact]
    public async Task StockTransfer_DeductsStrictlyOldestFifoLotFirst_AndPreservesBillDateAndCost()
    {
        await using var db = await CreateSeededDbAsync();
        var repo = new FinSysCoreRepository(db);

        // WH-MOH-01 already has LOT-2610-001 (52d old, OnHand=26, Cost=3050, Bill=TH-INV-26-0812)
        // Add a newer lot at WH-MOH-01 with higher cost 3300
        await repo.PostStockReceiptAsync(new PostStockReceiptRequest
        {
            MovementType = "OpeningStock",
            LocationCode = "WH-MOH-01",
            SkuCode = "KPS-TH-10001-NVY-M",
            PurchaseBillNo = "NEWER-BILL-01",
            BillDate = DateOnly.FromDateTime(DateTime.UtcNow),
            Quantity = 10,
            CostRate = 3300m,
            Mrp = 6699m
        }, "KPS-SCM-0301");

        // Transfer 28 pcs -> must exhaust all 26 from oldest lot (3050) + take 2 from newer lot (3300)
        var xfer = await repo.PostStockTransferAsync(new PostStockTransferRequest
        {
            FromLocationCode = "WH-MOH-01",
            ToLocationCode = "STR-ASR-01",
            SkuCode = "KPS-TH-10001-NVY-M",
            Quantity = 28
        }, "KPS-SCM-0301");

        Assert.True(xfer.Succeeded);
        var oldestLot = await db.FinSysStockLots.FirstAsync(l => l.LotCode == "LOT-2610-001");
        Assert.Equal(0, oldestLot.OnHandQty);
        Assert.Equal("Exhausted", oldestLot.Status);

        var destLots = await db.FinSysStockLots.Where(l => l.LocationCode == "STR-ASR-01" && l.SkuCode == "KPS-TH-10001-NVY-M").ToListAsync();
        Assert.Equal(2, destLots.Count);
        Assert.Equal(28, destLots.Sum(l => l.OnHandQty));
        Assert.Contains(destLots, l => l.PurchaseBillNo == "TH-INV-26-0812" && l.OnHandQty == 26 && l.CostRate == 3050m);
        Assert.Contains(destLots, l => l.PurchaseBillNo == "NEWER-BILL-01" && l.OnHandQty == 2 && l.CostRate == 3300m);
    }

    [Fact]
    public async Task ExcelWorkbookService_BuildsValidXlsx_AndRoundTripsIntoIdempotentImport()
    {
        await using var db = await CreateSeededDbAsync();
        var repo = new FinSysCoreRepository(db);
        var excel = new ExcelWorkbookService();

        var sheet = new ExcelSheetRequest(
            "I-01 Items",
            "Brand Upload",
            "Tester",
            [new("BrandCode"), new("ProductName"), new("Category"), new("Colour"), new("Size"), new("BasicRate", true), new("MRP", true), new("HSN"), new("Core/Fashion")],
            [
                ["TH-US", "Tommy Slim Chino", "Trousers", "Beige", "32", 2500m, 5499m, "6203", "Core"],
                ["BAD-BRAND", "Invalid Brand Row", "Shirts", "Red", "M", 1000m, 2499m, "6205", "Fashion"]
            ],
            IncludeTotalsRow: false);

        var xlsxBytes = excel.BuildXlsx(sheet);
        Assert.True(xlsxBytes.Length > 500);
        Assert.Equal((byte)'P', xlsxBytes[0]); // PK zip signature
        Assert.Equal((byte)'K', xlsxBytes[1]);

        using var ms = new MemoryStream(xlsxBytes);
        var parsed = excel.ParseTabularFile(ms, "upload.xlsx");
        Assert.Equal(2, parsed.Count);

        var preview = await repo.PreviewImportAsync("brand-items", parsed);
        Assert.Equal(1, preview.ValidCount);
        Assert.Equal(1, preview.ErrorCount);

        var commit = await repo.CommitImportAsync("brand-items", parsed, "KPS-ERP-0101");
        Assert.True(commit.Succeeded);
        Assert.Equal(1, commit.ImportedCount);
        Assert.Equal(1, commit.SkippedCount);
    }
}
