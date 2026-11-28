using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Vispl_Kapson.Contracts.Finance;
using Vispl_Kapson.DL.ITF;

namespace Vispl_Kapson.DL.Enterprise;

/// <summary>
/// Transactional SQL Journal Inbox and General Ledger posting engine for VISPL FinSys (KapsonErpDb).
/// Enforces UNIQUE(TenantKey, IdempotencyKey), maps semantic NaturalAccountKeys via fin.AccountMappingRules,
/// persists detailed GL lines, and posts summary ledger vouchers atomically.
/// </summary>
public sealed class FinSysJournalRepository(ErpDbContext db) : IFinSysJournalRepository
{
    public async Task<JournalSubmissionReceipt> IngestBalancedBatchAsync(
        JournalBatchEnvelope envelope,
        decimal totalDebit,
        decimal totalCredit,
        CancellationToken ct = default)
    {
        var tenant = envelope.TenantKey.Trim().ToLowerInvariant();
        var key = envelope.IdempotencyKey.Trim();

        var existing = await db.FinSysJournalInbox.AsNoTracking()
            .SingleOrDefaultAsync(x => x.TenantKey == tenant && x.IdempotencyKey == key, ct);
        if (existing is not null)
        {
            return new JournalSubmissionReceipt(
                existing.IdempotencyKey,
                Status: "DuplicateIgnored",
                FinSysVoucherNumber: existing.FinSysVoucherNumber,
                TotalDebit: existing.TotalDebit,
                TotalCredit: existing.TotalCredit,
                ProcessedUtc: existing.ProcessedUtc,
                Errors: []);
        }

        var mappingRules = await db.FinSysAccountMappings.AsNoTracking()
            .Where(r => r.TenantKey == tenant && r.IsActive)
            .ToDictionaryAsync(r => r.NaturalAccountKey, StringComparer.OrdinalIgnoreCase, ct);

        var now = DateTimeOffset.UtcNow;
        var sourcePrefix = envelope.SourceSystem.Contains("HRMS", StringComparison.OrdinalIgnoreCase) ? "HRMS" : "ERP";
        var voucherNo = $"JV-{sourcePrefix}-{now:yyMMdd}-{RandomNumberGenerator.GetInt32(100000, 999999)}";

        JournalSubmissionReceipt? receipt = null;

        try
        {
            var strategy = db.Database.CreateExecutionStrategy();
            await strategy.ExecuteAsync(async () =>
            {
                await using var tx = await db.Database.BeginTransactionAsync(ct);

                var doubleCheck = await db.FinSysJournalInbox.AsNoTracking()
                    .SingleOrDefaultAsync(x => x.TenantKey == tenant && x.IdempotencyKey == key, ct);
                if (doubleCheck is not null)
                {
                    receipt = new JournalSubmissionReceipt(
                        doubleCheck.IdempotencyKey,
                        Status: "DuplicateIgnored",
                        FinSysVoucherNumber: doubleCheck.FinSysVoucherNumber,
                        TotalDebit: doubleCheck.TotalDebit,
                        TotalCredit: doubleCheck.TotalCredit,
                        ProcessedUtc: doubleCheck.ProcessedUtc,
                        Errors: []);
                    return;
                }

                var batchEntity = new FinSysJournalBatchEntity
                {
                    TenantKey = tenant,
                    IdempotencyKey = key,
                    SourceSystem = envelope.SourceSystem.Trim(),
                    EventType = envelope.EventType.Trim(),
                    CompanyCode = string.IsNullOrWhiteSpace(envelope.CompanyCode) ? "KAPSON-RETAIL" : envelope.CompanyCode.Trim(),
                    FinancialYear = envelope.FinancialYear.Trim(),
                    PostingDate = envelope.PostingDate,
                    CurrencyCode = string.IsNullOrWhiteSpace(envelope.CurrencyCode) ? "INR" : envelope.CurrencyCode.Trim().ToUpperInvariant(),
                    SourceReferenceNo = envelope.SourceReferenceNo.Trim(),
                    FinSysVoucherNumber = voucherNo,
                    TotalDebit = totalDebit,
                    TotalCredit = totalCredit,
                    LineCount = envelope.Lines.Count,
                    Status = "Accepted",
                    ApprovedBy = string.IsNullOrWhiteSpace(envelope.ApprovedBy) ? "System" : envelope.ApprovedBy.Trim(),
                    ApprovedUtc = envelope.ApprovedUtc,
                    ProcessedUtc = now
                };

                db.FinSysJournalInbox.Add(batchEntity);
                await db.SaveChangesAsync(ct);

                var lineEntities = envelope.Lines.Select(line =>
                {
                    mappingRules.TryGetValue(line.NaturalAccountKey.Trim(), out var rule);
                    return new FinSysJournalLineEntity
                    {
                        BatchId = batchEntity.Id,
                        NaturalAccountKey = line.NaturalAccountKey.Trim().ToUpperInvariant(),
                        GlAccountCode = rule?.GlAccountCode ?? "9999",
                        GlAccountName = rule?.GlAccountName ?? $"Unmapped Account ({line.NaturalAccountKey})",
                        Direction = line.Direction.Trim().ToUpperInvariant(),
                        Amount = Math.Round(line.Amount, 2, MidpointRounding.AwayFromZero),
                        StoreOrLocationCode = line.StoreOrLocationCode,
                        DepartmentCode = line.DepartmentCode,
                        CostCentreCode = line.CostCentreCode,
                        SubLedgerPartyType = line.SubLedgerPartyType,
                        SubLedgerPartyCode = line.SubLedgerPartyCode,
                        Narration = line.Narration.Length > 300 ? line.Narration[..300] : line.Narration
                    };
                }).ToList();

                db.FinSysJournalLines.AddRange(lineEntities);

                var primaryDebitLine = lineEntities.FirstOrDefault(l => l.Direction == "DR");
                var voucherType = envelope.EventType switch
                {
                    "PayrollAccrual" => "HRMS Payroll Accrual",
                    "PayrollDisbursement" => "HRMS Salary Disbursement",
                    "LoanDisbursement" => "HRMS Employee Loan/Advance",
                    "LoanRecovery" => "HRMS Loan Recovery",
                    "PurchaseBill" => "ERP Purchase Bill (Auto 0.1% TCS)",
                    "OwnBrandDirectBill" => "ERP Own-Brand Direct Bill (AU-05)",
                    "PosSettlement" => "POS Counter Bill + FIFO COGS",
                    "OnlineOrderSettlement" => "kapson.com Online Order Settlement",
                    _ => $"{envelope.SourceSystem} Journal ({envelope.EventType})"
                };

                db.FinanceVouchers.Add(new FinanceVoucherEntity
                {
                    VoucherNumber = voucherNo,
                    VoucherType = voucherType,
                    AccountHead = primaryDebitLine is not null
                        ? $"{primaryDebitLine.GlAccountCode} · {primaryDebitLine.GlAccountName}"
                        : "5101 · Payroll & Employee Ledger",
                    Counterparty = $"{envelope.SourceSystem} · {envelope.SourceReferenceNo}",
                    FinancialYear = batchEntity.FinancialYear,
                    Currency = batchEntity.CurrencyCode,
                    BaseAmount = totalDebit,
                    TcsAmount = 0m,
                    TotalAmount = totalDebit,
                    Status = "Posted (Balanced)",
                    PostedUtc = now
                });

                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                receipt = new JournalSubmissionReceipt(
                    batchEntity.IdempotencyKey,
                    Status: "Accepted",
                    FinSysVoucherNumber: voucherNo,
                    TotalDebit: totalDebit,
                    TotalCredit: totalCredit,
                    ProcessedUtc: now,
                    Errors: []);
            });
        }
        catch (DbUpdateException)
        {
            // Concurrent delivery hit UNIQUE(TenantKey, IdempotencyKey)
            var raced = await db.FinSysJournalInbox.AsNoTracking()
                .SingleOrDefaultAsync(x => x.TenantKey == tenant && x.IdempotencyKey == key, ct);
            if (raced is not null)
            {
                return new JournalSubmissionReceipt(
                    raced.IdempotencyKey,
                    Status: "DuplicateIgnored",
                    FinSysVoucherNumber: raced.FinSysVoucherNumber,
                    TotalDebit: raced.TotalDebit,
                    TotalCredit: raced.TotalCredit,
                    ProcessedUtc: raced.ProcessedUtc,
                    Errors: []);
            }
            throw;
        }

        return receipt!;
    }

    public async Task<JournalSubmissionReceipt?> GetReceiptAsync(
        string tenantKey,
        string idempotencyKey,
        CancellationToken ct = default)
    {
        var tenant = string.IsNullOrWhiteSpace(tenantKey) ? "kapson" : tenantKey.Trim().ToLowerInvariant();
        var key = idempotencyKey.Trim();

        var existing = await db.FinSysJournalInbox.AsNoTracking()
            .SingleOrDefaultAsync(x => x.TenantKey == tenant && x.IdempotencyKey == key, ct);
        if (existing is null) return null;

        return new JournalSubmissionReceipt(
            existing.IdempotencyKey,
            existing.Status,
            existing.FinSysVoucherNumber,
            existing.TotalDebit,
            existing.TotalCredit,
            existing.ProcessedUtc,
            []);
    }

    public async Task<FinSysReconciliationSummaryDto> GetReconciliationSummaryAsync(
        string tenantKey = "kapson",
        string? sourceSystem = null,
        string? financialYear = null,
        int take = 25,
        CancellationToken ct = default)
    {
        var tenant = string.IsNullOrWhiteSpace(tenantKey) ? "kapson" : tenantKey.Trim().ToLowerInvariant();
        var query = db.FinSysJournalInbox.AsNoTracking()
            .Where(x => x.TenantKey == tenant);

        if (!string.IsNullOrWhiteSpace(sourceSystem))
        {
            var src = sourceSystem.Trim();
            query = query.Where(x => x.SourceSystem == src);
        }

        if (!string.IsNullOrWhiteSpace(financialYear))
        {
            var fy = financialYear.Trim();
            query = query.Where(x => x.FinancialYear == fy);
        }

        var allMatching = await query
            .OrderByDescending(x => x.ProcessedUtc)
            .ThenByDescending(x => x.Id)
            .ToListAsync(ct);

        var recent = allMatching.Take(Math.Clamp(take, 1, 100)).ToList();
        var recentIds = recent.Select(b => b.Id).ToList();

        var lines = recentIds.Count == 0
            ? []
            : await db.FinSysJournalLines.AsNoTracking()
                .Where(l => recentIds.Contains(l.BatchId))
                .OrderBy(l => l.Id)
                .ToListAsync(ct);

        var linesByBatch = lines.GroupBy(l => l.BatchId)
            .ToDictionary(g => g.Key, g => g.Select(l => new FinSysJournalLineViewDto(
                l.NaturalAccountKey,
                l.GlAccountCode,
                l.GlAccountName,
                l.Direction,
                l.Amount,
                l.StoreOrLocationCode,
                l.DepartmentCode,
                l.CostCentreCode,
                l.SubLedgerPartyType,
                l.SubLedgerPartyCode,
                l.Narration)).ToList());

        var totalDr = allMatching.Sum(x => x.TotalDebit);
        var totalCr = allMatching.Sum(x => x.TotalCredit);

        var batches = recent.Select(b => new FinSysJournalBatchSummaryDto(
            b.Id,
            b.IdempotencyKey,
            b.SourceSystem,
            b.EventType,
            b.CompanyCode,
            b.FinancialYear,
            b.PostingDate,
            b.SourceReferenceNo,
            b.FinSysVoucherNumber,
            b.TotalDebit,
            b.TotalCredit,
            b.LineCount,
            b.Status,
            b.ProcessedUtc,
            linesByBatch.TryGetValue(b.Id, out var bl) ? bl : [])).ToList();

        return new FinSysReconciliationSummaryDto(
            TenantKey: tenant,
            SourceSystem: string.IsNullOrWhiteSpace(sourceSystem) ? "ALL" : sourceSystem.Trim(),
            FinancialYear: string.IsNullOrWhiteSpace(financialYear) ? "ALL" : financialYear.Trim(),
            AcceptedBatches: allMatching.Count,
            TotalDebits: totalDr,
            TotalCredits: totalCr,
            IsBalanced: totalDr == totalCr,
            RecentBatches: batches);
    }
}
