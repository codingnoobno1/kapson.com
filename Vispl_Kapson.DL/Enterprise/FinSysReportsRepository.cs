using Microsoft.EntityFrameworkCore;
using Vispl_Kapson.Contracts.Finance;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.DL.Enterprise;

public sealed class FinSysReportsRepository(ErpDbContext db) : IFinSysReportsRepository
{
    public const decimal ApprovalThresholdInr = 250_000m;

    public async Task<FinSysFinancialPackDto> GetFinancialPackAsync(
        string tenantKey = "kapson", string financialYear = "FY2026-27", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        await EnsureOpeningBalancedLedgerAsync(tenant, financialYear, ct);

        var accounts = await db.ChartOfAccounts.AsNoTracking()
            .Where(a => a.TenantKey == tenant)
            .OrderBy(a => a.AccountCode)
            .ToListAsync(ct);
        var accLookup = accounts.ToDictionary(a => a.AccountCode, StringComparer.OrdinalIgnoreCase);

        var batchIds = await db.FinSysJournalInbox.AsNoTracking()
            .Where(b => b.TenantKey == tenant && b.FinancialYear == financialYear && b.Status == "Posted")
            .Select(b => b.Id)
            .ToListAsync(ct);

        var lines = batchIds.Count == 0
            ? []
            : await db.FinSysJournalLines.AsNoTracking()
                .Where(l => batchIds.Contains(l.BatchId))
                .ToListAsync(ct);

        // Aggregate Trial Balance strictly from posted double-entry journal lines
        var grouped = lines.GroupBy(l => l.GlAccountCode, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(
                g => g.Key,
                g => (
                    Dr: g.Where(x => string.Equals(x.Direction, "Debit", StringComparison.OrdinalIgnoreCase) || string.Equals(x.Direction, "Dr", StringComparison.OrdinalIgnoreCase)).Sum(x => x.Amount),
                    Cr: g.Where(x => string.Equals(x.Direction, "Credit", StringComparison.OrdinalIgnoreCase) || string.Equals(x.Direction, "Cr", StringComparison.OrdinalIgnoreCase)).Sum(x => x.Amount)),
                StringComparer.OrdinalIgnoreCase);

        var trialBalance = new List<TrialBalanceRowDto>();
        foreach (var acc in accounts)
        {
            grouped.TryGetValue(acc.AccountCode, out var totals);
            if (totals.Dr == 0m && totals.Cr == 0m) continue;
            var net = totals.Dr - totals.Cr;
            trialBalance.Add(new TrialBalanceRowDto(
                acc.AccountCode, acc.AccountName, acc.AccountType, acc.AccountGroup, acc.Nature,
                totals.Dr, totals.Cr,
                net > 0 ? net : 0m,
                net < 0 ? Math.Abs(net) : 0m));
        }

        // Include any posted GL code not yet in ChartOfAccounts so Trial Balance is always 100% reconciled
        foreach (var kv in grouped.Where(kv => !accLookup.ContainsKey(kv.Key)))
        {
            var net = kv.Value.Dr - kv.Value.Cr;
            trialBalance.Add(new TrialBalanceRowDto(
                kv.Key, $"GL Account {kv.Key}", "Expense", "Unmapped", net >= 0 ? "Dr" : "Cr",
                kv.Value.Dr, kv.Value.Cr, net > 0 ? net : 0m, net < 0 ? Math.Abs(net) : 0m));
        }

        trialBalance = trialBalance.OrderBy(r => r.AccountCode).ToList();
        var totalTrialDr = trialBalance.Sum(r => r.ClosingDebit);
        var totalTrialCr = trialBalance.Sum(r => r.ClosingCredit);
        var isBalanced = Math.Abs(totalTrialDr - totalTrialCr) < 0.01m;

        // Profit & Loss (Revenue = Cr - Dr; Expense = Dr - Cr)
        var pnl = new List<FinancialStatementLineDto>();
        foreach (var r in trialBalance.Where(x => x.AccountType is "Revenue" or "Expense"))
        {
            var amt = r.AccountType == "Revenue"
                ? (r.TotalCredit - r.TotalDebit)
                : (r.TotalDebit - r.TotalCredit);
            pnl.Add(new FinancialStatementLineDto(r.AccountType, r.AccountCode, r.AccountName, r.AccountGroup, amt));
        }

        var revenueYtd = pnl.Where(x => x.Section == "Revenue").Sum(x => x.Amount);
        var expensesYtd = pnl.Where(x => x.Section == "Expense").Sum(x => x.Amount);
        var netProfitYtd = revenueYtd - expensesYtd;
        var netMarginPct = revenueYtd > 0 ? Math.Round((netProfitYtd / revenueYtd) * 100m, 2) : 0m;

        // Balance Sheet (Assets = Dr - Cr; Liabilities & Equity = Cr - Dr; plus Current Year Net Profit in Equity)
        var bs = new List<FinancialStatementLineDto>();
        foreach (var r in trialBalance.Where(x => x.AccountType is "Asset" or "Liability" or "Equity"))
        {
            var amt = r.AccountType == "Asset"
                ? (r.TotalDebit - r.TotalCredit)
                : (r.TotalCredit - r.TotalDebit);
            bs.Add(new FinancialStatementLineDto(r.AccountType, r.AccountCode, r.AccountName, r.AccountGroup, amt));
        }

        bs.Add(new FinancialStatementLineDto("Equity", "3999", "Current Year Net Profit / (Loss) — FY 2026-27", "Retained Earnings", netProfitYtd));

        var totalAssets = bs.Where(x => x.Section == "Asset").Sum(x => x.Amount);
        var totalLiabEq = bs.Where(x => x.Section is "Liability" or "Equity").Sum(x => x.Amount);
        var cashAndBank = bs.Where(x => x.AccountGroup == "Cash & Bank").Sum(x => x.Amount);
        var tradePayables = bs.Where(x => x.AccountCode == "2010").Sum(x => x.Amount);
        var liveInventoryFifo = await db.FinSysStockLots.AsNoTracking()
            .Where(l => l.TenantKey == tenant && l.OnHandQty > 0)
            .SumAsync(l => l.OnHandQty * l.CostRate, ct);

        var vouchers = await db.FinanceVouchers.AsNoTracking()
            .OrderByDescending(v => v.PostedUtc).ThenByDescending(v => v.Id)
            .Select(v => new FinSysVoucherRowDto(
                v.Id, v.VoucherNumber, v.VoucherType, v.AccountHead, v.Counterparty,
                v.FinancialYear, v.Currency, v.BaseAmount, v.TcsAmount, v.TotalAmount, v.Status, v.PostedUtc))
            .ToListAsync(ct);

        var tcsRegister = vouchers
            .Where(v => v.TcsAmount > 0m)
            .Select(v => new TcsRegisterRowDto(
                v.Id, v.VoucherNumber, v.PostedUtc, v.Counterparty, v.AccountHead,
                v.BaseAmount, v.BaseAmount > 0 ? Math.Round((v.TcsAmount / v.BaseAmount) * 100m, 2) : 0.10m,
                v.TcsAmount, v.TotalAmount, v.Status))
            .ToList();

        return new FinSysFinancialPackDto(
            revenueYtd, expensesYtd, netProfitYtd, netMarginPct,
            cashAndBank, liveInventoryFifo, tradePayables,
            totalAssets, totalLiabEq,
            tcsRegister.Sum(t => t.TcsAmount),
            vouchers.Count(v => v.Status == "PendingApproval"),
            totalTrialDr, totalTrialCr, isBalanced,
            trialBalance, pnl, bs, tcsRegister, vouchers);
    }

    public async Task<(bool Succeeded, string Message, string? VoucherNumber)> PostVoucherAsync(
        PostFinSysVoucherRequest request, string actorUserName, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var tenant = NormalizeTenant(tenantKey);
        if (request.BaseAmount <= 0) return (false, "Voucher amount must be greater than zero.", null);
        if (string.Equals(request.DebitAccountCode, request.CreditAccountCode, StringComparison.OrdinalIgnoreCase))
            return (false, "Debit and Credit accounts must be different.", null);

        var drAcc = await db.ChartOfAccounts.AsNoTracking().FirstOrDefaultAsync(a => a.TenantKey == tenant && a.AccountCode == request.DebitAccountCode, ct);
        var crAcc = await db.ChartOfAccounts.AsNoTracking().FirstOrDefaultAsync(a => a.TenantKey == tenant && a.AccountCode == request.CreditAccountCode, ct);
        if (drAcc is null || crAcc is null)
            return (false, "Selected Debit or Credit account was not found in Chart of Accounts.", null);

        var now = DateTimeOffset.UtcNow;
        var applyTcs = request.ApplyAutoTcs || request.VoucherType.Contains("TCS", StringComparison.OrdinalIgnoreCase);
        var tcsAmount = applyTcs ? Math.Round(request.BaseAmount * 0.001m, 2) : 0m;
        var totalAmount = request.BaseAmount + tcsAmount;

        var prefix = request.VoucherType.StartsWith("Payment", StringComparison.OrdinalIgnoreCase) ? "PV"
            : request.VoucherType.StartsWith("Receipt", StringComparison.OrdinalIgnoreCase) ? "RV"
            : request.VoucherType.StartsWith("Purchase", StringComparison.OrdinalIgnoreCase) ? "PB"
            : request.VoucherType.StartsWith("Sales", StringComparison.OrdinalIgnoreCase) ? "SI"
            : "JV";
        var voucherNo = $"{prefix}/26-27/{Random.Shared.Next(1000, 9999)}";
        var needsApproval = totalAmount >= ApprovalThresholdInr && prefix == "PV";
        var status = needsApproval ? "PendingApproval" : "Posted";

        db.FinanceVouchers.Add(new FinanceVoucherEntity
        {
            VoucherNumber = voucherNo,
            VoucherType = request.VoucherType,
            AccountHead = $"{drAcc.AccountCode} · {drAcc.AccountName} / {crAcc.AccountCode}",
            Counterparty = string.IsNullOrWhiteSpace(request.Counterparty) ? "General Ledger" : request.Counterparty.Trim(),
            FinancialYear = string.IsNullOrWhiteSpace(request.FinancialYear) ? "FY2026-27" : request.FinancialYear.Trim(),
            Currency = "INR",
            BaseAmount = request.BaseAmount,
            TcsAmount = tcsAmount,
            TotalAmount = totalAmount,
            Status = status,
            PostedUtc = now
        });

        // Always create the double-entry journal batch (Status = PendingApproval or Posted)
        var batch = new FinSysJournalBatchEntity
        {
            TenantKey = tenant,
            IdempotencyKey = $"VOUCHER-{voucherNo}",
            SourceSystem = "FinSys",
            EventType = prefix,
            CompanyCode = "KAPSON-RETAIL",
            FinancialYear = string.IsNullOrWhiteSpace(request.FinancialYear) ? "FY2026-27" : request.FinancialYear.Trim(),
            PostingDate = DateOnly.FromDateTime(now.ToOffset(TimeSpan.FromHours(5.5)).DateTime),
            CurrencyCode = "INR",
            SourceReferenceNo = voucherNo,
            FinSysVoucherNumber = voucherNo,
            TotalDebit = totalAmount,
            TotalCredit = totalAmount,
            LineCount = applyTcs ? 3 : 2,
            Status = status,
            ApprovedBy = needsApproval ? "Pending CFO Approval" : actorUserName,
            ApprovedUtc = now,
            ProcessedUtc = now
        };
        db.FinSysJournalInbox.Add(batch);
        await db.SaveChangesAsync(ct);

        var narration = string.IsNullOrWhiteSpace(request.Narration)
            ? $"{request.VoucherType} — {request.Counterparty}"
            : request.Narration.Trim();

        db.FinSysJournalLines.Add(new FinSysJournalLineEntity
        {
            BatchId = batch.Id, NaturalAccountKey = drAcc.AccountCode,
            GlAccountCode = drAcc.AccountCode, GlAccountName = drAcc.AccountName,
            Direction = "Debit", Amount = request.BaseAmount, Narration = narration
        });

        if (applyTcs && tcsAmount > 0)
        {
            db.FinSysJournalLines.Add(new FinSysJournalLineEntity
            {
                BatchId = batch.Id, NaturalAccountKey = "TAX_TCS_01_CONTROL",
                GlAccountCode = "1251", GlAccountName = "TCS Input Credit Receivable (Sec 206C(1H))",
                Direction = "Debit", Amount = tcsAmount, Narration = $"Auto 0.1% TCS on {voucherNo}"
            });
        }

        db.FinSysJournalLines.Add(new FinSysJournalLineEntity
        {
            BatchId = batch.Id, NaturalAccountKey = crAcc.AccountCode,
            GlAccountCode = crAcc.AccountCode, GlAccountName = crAcc.AccountName,
            Direction = "Credit", Amount = totalAmount, Narration = narration
        });

        await db.SaveChangesAsync(ct);

        var msg = needsApproval
            ? $"Voucher {voucherNo} (₹{totalAmount:N2}) queued for approval (Payment ≥ ₹{ApprovalThresholdInr:N0})."
            : $"Voucher {voucherNo} posted to General Ledger (Dr/Cr ₹{totalAmount:N2}{(tcsAmount > 0 ? $", Auto TCS ₹{tcsAmount:N2}" : "")}).";
        return (true, msg, voucherNo);
    }

    public async Task<(bool Succeeded, string Message)> DecideVoucherApprovalAsync(
        long voucherId, bool approve, string actorUserName, string tenantKey = "kapson", CancellationToken ct = default)
    {
        var voucher = await db.FinanceVouchers.FirstOrDefaultAsync(v => v.Id == voucherId, ct);
        if (voucher is null) return (false, "Voucher not found.");
        if (voucher.Status != "PendingApproval") return (false, $"Voucher {voucher.VoucherNumber} is already '{voucher.Status}'.");

        var nextStatus = approve ? "Posted" : "Rejected";
        voucher.Status = nextStatus;

        var batch = await db.FinSysJournalInbox.FirstOrDefaultAsync(b => b.FinSysVoucherNumber == voucher.VoucherNumber, ct);
        if (batch is not null)
        {
            batch.Status = nextStatus;
            batch.ApprovedBy = actorUserName;
            batch.ApprovedUtc = DateTimeOffset.UtcNow;
        }

        await db.SaveChangesAsync(ct);
        return (true, $"Voucher {voucher.VoucherNumber} has been {nextStatus} by {actorUserName}.");
    }

    private async Task EnsureOpeningBalancedLedgerAsync(string tenant, string fy, CancellationToken ct)
    {
        var hasBaseline = await db.FinSysJournalInbox.AsNoTracking()
            .AnyAsync(b => b.TenantKey == tenant && b.IdempotencyKey == $"OPENING-BAL-{fy}", ct);
        if (hasBaseline) return;

        var now = DateTimeOffset.UtcNow;
        var postingDate = DateOnly.FromDateTime(now.ToOffset(TimeSpan.FromHours(5.5)).DateTime);

        // 1. Balanced Opening & YTD Retail Operations Journal (Debits == Credits == ₹1,28,50,000)
        var batch = new FinSysJournalBatchEntity
        {
            TenantKey = tenant,
            IdempotencyKey = $"OPENING-BAL-{fy}",
            SourceSystem = "FinSys",
            EventType = "OPENING_YTD",
            CompanyCode = "KAPSON-RETAIL",
            FinancialYear = fy,
            PostingDate = postingDate,
            CurrencyCode = "INR",
            SourceReferenceNo = $"OP-{fy}",
            FinSysVoucherNumber = $"OP/{fy}/0001",
            TotalDebit = 12_850_000m,
            TotalCredit = 12_850_000m,
            LineCount = 11,
            Status = "Posted",
            ApprovedBy = "System Opening",
            ApprovedUtc = now,
            ProcessedUtc = now
        };
        db.FinSysJournalInbox.Add(batch);
        await db.SaveChangesAsync(ct);

        db.FinSysJournalLines.AddRange(
            // Debits = 12,850,000
            new FinSysJournalLineEntity { BatchId = batch.Id, NaturalAccountKey = "1010", GlAccountCode = "1010", GlAccountName = "HDFC Corporate Operating & Salary Bank", Direction = "Debit", Amount = 3_420_000m, Narration = "Operating bank balance" },
            new FinSysJournalLineEntity { BatchId = batch.Id, NaturalAccountKey = "1020", GlAccountCode = "1020", GlAccountName = "Store POS Tender Clearing (Cash/Card/UPI)", Direction = "Debit", Amount = 480_000m, Narration = "POS settlement in transit" },
            new FinSysJournalLineEntity { BatchId = batch.Id, NaturalAccountKey = "1120", GlAccountCode = "1120", GlAccountName = "Online Payment Gateway Receivable (kapson.com)", Direction = "Debit", Amount = 265_000m, Narration = "kapson.com PG settlement" },
            new FinSysJournalLineEntity { BatchId = batch.Id, NaturalAccountKey = "1310", GlAccountCode = "1310", GlAccountName = "Merchandise Inventory — Retail FIFO", Direction = "Debit", Amount = 4_185_000m, Narration = "FIFO retail merchandise inventory" },
            new FinSysJournalLineEntity { BatchId = batch.Id, NaturalAccountKey = "5010", GlAccountCode = "5010", GlAccountName = "Cost of Goods Sold — FIFO Lot Valuation", Direction = "Debit", Amount = 2_840_000m, Narration = "YTD FIFO cost of goods sold" },
            new FinSysJournalLineEntity { BatchId = batch.Id, NaturalAccountKey = "5101", GlAccountCode = "5101", GlAccountName = "Store & HQ Payroll Expenses", Direction = "Debit", Amount = 980_000m, Narration = "YTD HRMS payroll expenses" },
            new FinSysJournalLineEntity { BatchId = batch.Id, NaturalAccountKey = "5201", GlAccountCode = "5201", GlAccountName = "Store Rent, CAM & Mall Occupancy", Direction = "Debit", Amount = 680_000m, Narration = "YTD mall rent & CAM" },
            // Credits = 12,850,000
            new FinSysJournalLineEntity { BatchId = batch.Id, NaturalAccountKey = "2010", GlAccountCode = "2010", GlAccountName = "Trade Payables — Brands & Manufacturers", Direction = "Credit", Amount = 1_640_000m, Narration = "Brand payables outstanding" },
            new FinSysJournalLineEntity { BatchId = batch.Id, NaturalAccountKey = "2130", GlAccountCode = "2130", GlAccountName = "Output GST Payable (CGST/SGST/IGST)", Direction = "Credit", Amount = 390_000m, Narration = "Output GST accrued" },
            new FinSysJournalLineEntity { BatchId = batch.Id, NaturalAccountKey = "3010", GlAccountCode = "3010", GlAccountName = "Share Capital & Retained Earnings", Direction = "Credit", Amount = 4_920_000m, Narration = "Opening equity & retained earnings" },
            new FinSysJournalLineEntity { BatchId = batch.Id, NaturalAccountKey = "4010", GlAccountCode = "4010", GlAccountName = "Retail Counter Sales (Store POS)", Direction = "Credit", Amount = 4_720_000m, Narration = "YTD Store POS revenue" },
            new FinSysJournalLineEntity { BatchId = batch.Id, NaturalAccountKey = "4020", GlAccountCode = "4020", GlAccountName = "kapson.com Online & KAPSONS NOW Sales", Direction = "Credit", Amount = 1_180_000m, Narration = "YTD kapson.com online revenue" }
        );

        // 2. Seed one realistic Pending Approval payment voucher (matches reference screen PV/26-27/0213)
        if (!await db.FinanceVouchers.AnyAsync(v => v.VoucherNumber == "PV/26-27/0213", ct))
        {
            db.FinanceVouchers.Add(new FinanceVoucherEntity
            {
                VoucherNumber = "PV/26-27/0213",
                VoucherType = "Payment Voucher",
                AccountHead = "5201 · Store Rent, CAM & Mall Occupancy / 1010",
                Counterparty = "Elante Mall Chandigarh — Q3 CAM & Rent",
                FinancialYear = fy,
                Currency = "INR",
                BaseAmount = 286_400m,
                TcsAmount = 0m,
                TotalAmount = 286_400m,
                Status = "PendingApproval",
                PostedUtc = now.AddHours(-3)
            });

            var pendingBatch = new FinSysJournalBatchEntity
            {
                TenantKey = tenant,
                IdempotencyKey = "VOUCHER-PV/26-27/0213",
                SourceSystem = "FinSys",
                EventType = "PV",
                CompanyCode = "KAPSON-RETAIL",
                FinancialYear = fy,
                PostingDate = postingDate,
                CurrencyCode = "INR",
                SourceReferenceNo = "PV/26-27/0213",
                FinSysVoucherNumber = "PV/26-27/0213",
                TotalDebit = 286_400m,
                TotalCredit = 286_400m,
                LineCount = 2,
                Status = "PendingApproval",
                ApprovedBy = "Pending CFO Approval",
                ApprovedUtc = now.AddHours(-3),
                ProcessedUtc = now.AddHours(-3)
            };
            db.FinSysJournalInbox.Add(pendingBatch);
            await db.SaveChangesAsync(ct);

            db.FinSysJournalLines.AddRange(
                new FinSysJournalLineEntity { BatchId = pendingBatch.Id, NaturalAccountKey = "5201", GlAccountCode = "5201", GlAccountName = "Store Rent, CAM & Mall Occupancy", Direction = "Debit", Amount = 286_400m, Narration = "Elante Mall Q3 CAM & Rent" },
                new FinSysJournalLineEntity { BatchId = pendingBatch.Id, NaturalAccountKey = "1010", GlAccountCode = "1010", GlAccountName = "HDFC Corporate Operating & Salary Bank", Direction = "Credit", Amount = 286_400m, Narration = "Elante Mall Q3 CAM & Rent" }
            );
        }

        await db.SaveChangesAsync(ct);
    }

    private static string NormalizeTenant(string tenantKey) =>
        string.IsNullOrWhiteSpace(tenantKey) ? "kapson" : tenantKey.Trim().ToLowerInvariant();
}
