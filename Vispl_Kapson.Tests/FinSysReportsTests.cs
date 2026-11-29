using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Vispl_Kapson.Contracts.Finance;
using Vispl_Kapson.DL.Enterprise;
using Xunit;

namespace Vispl_Kapson.Tests;

public sealed class FinSysReportsTests
{
    private static async Task<ErpDbContext> CreateSeededDbAsync()
    {
        var opts = new DbContextOptionsBuilder<ErpDbContext>()
            .UseInMemoryDatabase($"finsys-reports-{Guid.NewGuid():N}")
            .Options;
        var db = new ErpDbContext(opts);
        var seeder = new ErpSeeder(db, NullLogger<ErpSeeder>.Instance);
        await seeder.InitializeAsync();
        return db;
    }

    [Fact]
    public async Task FinancialPack_ProducesBalancedTrialBalance_Pnl_AndBalanceSheet()
    {
        await using var db = await CreateSeededDbAsync();
        var repo = new FinSysReportsRepository(db);

        var pack = await repo.GetFinancialPackAsync();

        Assert.True(pack.IsTrialBalanceBalanced);
        Assert.Equal(pack.TotalTrialDebit, pack.TotalTrialCredit);
        Assert.Equal(pack.TotalAssets, pack.TotalLiabilitiesAndEquity);
        Assert.True(pack.RevenueYtd > 0);
        Assert.Equal(pack.RevenueYtd - pack.ExpensesYtd, pack.NetProfitYtd);
        Assert.True(pack.PendingApprovalCount >= 1); // Seeded PV/26-27/0213
    }

    [Fact]
    public async Task PostPurchaseVoucherWithAutoTcs_AndHighValuePaymentApproval_KeepLedgerBalanced()
    {
        await using var db = await CreateSeededDbAsync();
        var repo = new FinSysReportsRepository(db);

        var before = await repo.GetFinancialPackAsync();

        // 1. Purchase Invoice with auto 0.1% TCS -> posts immediately & balances Dr == Cr
        var pb = await repo.PostVoucherAsync(new PostFinSysVoucherRequest
        {
            VoucherType = "Purchase Invoice (Auto 0.1% TCS)",
            DebitAccountCode = "1310",
            CreditAccountCode = "2010",
            Counterparty = "Levi's India",
            BaseAmount = 200_000m,
            ApplyAutoTcs = true,
            Narration = "Denim season intake"
        }, "KPS-FIN-0801");

        Assert.True(pb.Succeeded);

        // 2. High-value Payment Voucher (>= 2,50,000) -> queues as PendingApproval
        var pv = await repo.PostVoucherAsync(new PostFinSysVoucherRequest
        {
            VoucherType = "Payment Voucher",
            DebitAccountCode = "5201",
            CreditAccountCode = "1010",
            Counterparty = "Pavilion Mall Ludhiana",
            BaseAmount = 300_000m,
            Narration = "Q3 Mall Rent"
        }, "KPS-FIN-0801");

        Assert.True(pv.Succeeded);
        Assert.Contains("queued for approval", pv.Message);

        var mid = await repo.GetFinancialPackAsync();
        Assert.True(mid.IsTrialBalanceBalanced);
        Assert.Equal(before.ExpensesYtd, mid.ExpensesYtd); // Not posted yet!

        // 3. Approve the high-value payment voucher -> now posts to GL & increases Expenses by 300,000
        var pendingEntity = await db.FinanceVouchers.SingleAsync(v => v.VoucherNumber == pv.VoucherNumber);
        var decision = await repo.DecideVoucherApprovalAsync(pendingEntity.Id, approve: true, "KPS-DIR-0701");
        Assert.True(decision.Succeeded);

        var after = await repo.GetFinancialPackAsync();
        Assert.True(after.IsTrialBalanceBalanced);
        Assert.Equal(after.TotalAssets, after.TotalLiabilitiesAndEquity);
        Assert.Equal(before.ExpensesYtd + 300_000m, after.ExpensesYtd);
    }
}
