using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Vispl_Kapson.Api.Controllers;
using Vispl_Kapson.BM.Enterprise;
using Vispl_Kapson.Contracts.Auth;
using Vispl_Kapson.Contracts.Finance;
using Vispl_Kapson.DL.ITF;
using Vispl_Kapson.Identity.Enterprise;
using Xunit;

namespace Vispl_Kapson.Tests;

public sealed class EnterprisePhase3FinSysTests
{
    private sealed class TempHostEnv(string root) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "Vispl_Kapson.Tests";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class RecordingFinSysRepo(string status = "Accepted", string voucher = "JV-HRMS-261128-100001") : IFinSysJournalRepository
    {
        public int IngestCalls { get; private set; }

        public Task<JournalSubmissionReceipt> IngestBalancedBatchAsync(
            JournalBatchEnvelope envelope, decimal totalDebit, decimal totalCredit, CancellationToken ct = default)
        {
            IngestCalls++;
            return Task.FromResult(new JournalSubmissionReceipt(
                envelope.IdempotencyKey, status, voucher, totalDebit, totalCredit, DateTimeOffset.UtcNow, []));
        }

        public Task<JournalSubmissionReceipt?> GetReceiptAsync(string tenantKey, string idempotencyKey, CancellationToken ct = default) =>
            Task.FromResult<JournalSubmissionReceipt?>(new JournalSubmissionReceipt(
                idempotencyKey, status, voucher, 50000m, 50000m, DateTimeOffset.UtcNow, []));

        public Task<FinSysReconciliationSummaryDto> GetReconciliationSummaryAsync(
            string tenantKey = "kapson", string? sourceSystem = null, string? financialYear = null, int take = 25, CancellationToken ct = default) =>
            Task.FromResult(new FinSysReconciliationSummaryDto(tenantKey, sourceSystem ?? "VISPL_HRMS", financialYear ?? "FY2026-27", 1, 50000m, 50000m, true, []));
    }

    [Fact]
    public async Task FinSysJournalManager_Rejects_Unbalanced_Negative_Or_Incomplete_Journals_Before_Db_Write()
    {
        var repo = new RecordingFinSysRepo();
        var mgr = new FinSysJournalManager(repo);

        // Unbalanced DR (50,000) != CR (49,500)
        var unbalanced = new JournalBatchEnvelope(
            "HRMS:PAYROLL_ACCRUAL:kapson:2026-11:RUN-1:v1", "VISPL_HRMS", "PayrollAccrual", "kapson",
            "KAPSON-RETAIL", "FY2026-27", new DateOnly(2026, 11, 30), "INR", "RUN-1", "KPS-HR-0601", DateTimeOffset.UtcNow,
            [
                new JournalLineItem("EXP_SALARY_BASIC", "DR", 50000m, "STR-CHD-01", "RETAIL", "CC-STR-CHD-01", null, null, "Basic"),
                new JournalLineItem("LIAB_SALARY_NET", "CR", 49500m, "STR-CHD-01", "RETAIL", "CC-STR-CHD-01", null, null, "Net")
            ]);

        var unbalRes = await mgr.IngestAsync(unbalanced);
        Assert.Equal("ValidationFailed", unbalRes.Status);
        Assert.NotEmpty(unbalRes.Errors);
        Assert.Equal(0, repo.IngestCalls);

        // Negative amount rejected
        var negative = unbalanced with
        {
            Lines =
            [
                new JournalLineItem("EXP_SALARY_BASIC", "DR", -100m, "STR-CHD-01", "RETAIL", "CC-STR-CHD-01", null, null, "Bad"),
                new JournalLineItem("LIAB_SALARY_NET", "CR", -100m, "STR-CHD-01", "RETAIL", "CC-STR-CHD-01", null, null, "Bad")
            ]
        };
        var negRes = await mgr.IngestAsync(negative);
        Assert.Equal("ValidationFailed", negRes.Status);
        Assert.Equal(0, repo.IngestCalls);

        // Balanced envelope succeeds and calls repository
        var balanced = unbalanced with
        {
            Lines =
            [
                new JournalLineItem("EXP_SALARY_BASIC", "DR", 50000m, "STR-CHD-01", "RETAIL", "CC-STR-CHD-01", null, null, "Basic"),
                new JournalLineItem("LIAB_PF_PAYABLE", "CR", 1800m, "STR-CHD-01", "RETAIL", "CC-STR-CHD-01", "StatutoryAuthority", "EPFO", "PF"),
                new JournalLineItem("LIAB_SALARY_NET", "CR", 48200m, "STR-CHD-01", "RETAIL", "CC-STR-CHD-01", null, null, "Net")
            ]
        };
        var okRes = await mgr.IngestAsync(balanced);
        Assert.Equal("Accepted", okRes.Status);
        Assert.Equal(50000m, okRes.TotalDebit);
        Assert.Equal(50000m, okRes.TotalCredit);
        Assert.Equal(1, repo.IngestCalls);
    }

    [Fact]
    public async Task FinSysJournalController_Returns_422_On_Unbalanced_And_200_On_Accepted_Or_Duplicate()
    {
        var unbalEnvelope = new JournalBatchEnvelope(
            "HRMS:LOAN_DISB:kapson:LN-1", "VISPL_HRMS", "LoanDisbursement", "kapson",
            "KAPSON-RETAIL", "FY2026-27", new DateOnly(2026, 11, 28), "INR", "LN-1", "KPS-HR-0601", DateTimeOffset.UtcNow,
            [
                new JournalLineItem("ASSET_EMP_LOAN", "DR", 25000m, "STR-CHD-01", "RETAIL", "CC-STR-CHD-01", "Employee", "EMP-1002", "Loan"),
                new JournalLineItem("CASH_BANK_CLEARING", "CR", 20000m, "STR-CHD-01", "RETAIL", "CC-STR-CHD-01", "Employee", "EMP-1002", "Short")
            ]);

        var ctrl = new FinSysJournalController(new FinSysJournalManager(new RecordingFinSysRepo()));
        var r422 = Assert.IsType<UnprocessableEntityObjectResult>(await ctrl.SubmitJournal(unbalEnvelope));
        var receipt422 = Assert.IsType<JournalSubmissionReceipt>(r422.Value);
        Assert.Equal("ValidationFailed", receipt422.Status);

        var dupCtrl = new FinSysJournalController(new FinSysJournalManager(new RecordingFinSysRepo(status: "DuplicateIgnored", voucher: "JV-HRMS-261128-999999")));
        var balEnvelope = unbalEnvelope with
        {
            Lines =
            [
                new JournalLineItem("ASSET_EMP_LOAN", "DR", 25000m, "STR-CHD-01", "RETAIL", "CC-STR-CHD-01", "Employee", "EMP-1002", "Loan"),
                new JournalLineItem("CASH_BANK_CLEARING", "CR", 25000m, "STR-CHD-01", "RETAIL", "CC-STR-CHD-01", "Employee", "EMP-1002", "Bank")
            ]
        };
        var r200 = Assert.IsType<OkObjectResult>(await dupCtrl.SubmitJournal(balEnvelope));
        var receiptDup = Assert.IsType<JournalSubmissionReceipt>(r200.Value);
        Assert.Equal("DuplicateIgnored", receiptDup.Status);
        Assert.Equal("JV-HRMS-261128-999999", receiptDup.FinSysVoucherNumber);
    }

    [Fact]
    public async Task OidcDiscovery_And_ClientCredentials_Support_FinSys_Phase3_Scopes()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "kapson-p3-oidc-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var cfg = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?> { ["DataProtection:KeysPath"] = tempDir })
                .Build();
            using var kp = new EnterpriseOidcKeyProvider(cfg, new TempHostEnv(tempDir));

            var opts = Options.Create(new EnterpriseOidcOptions
            {
                Enabled = true,
                Clients =
                [
                    new EnterpriseOidcClientOptions
                    {
                        ClientId = "vispl-hrms-web",
                        ClientSecret = "phase3-secret",
                        AllowedScopes = ["finsys.journals.write", "finsys.reconciliation.read"],
                        AllowedGrantTypes = ["client_credentials"],
                        Audience = "vispl.hr.api"
                    }
                ]
            });

            var svc = new EnterpriseOidcService(null!, null!, kp, opts, NullLogger<EnterpriseOidcService>.Instance);
            var discJson = JsonSerializer.Serialize(svc.BuildDiscoveryDocument("https://idp.kapson.com"));
            Assert.Contains("finsys.journals.write", discJson);
            Assert.Contains("finsys.reconciliation.read", discJson);

            var tok = await svc.IssueClientCredentialsTokenAsync("https://idp.kapson.com", "vispl-hrms-web", "phase3-secret", "finsys.journals.write finsys.reconciliation.read");
            Assert.True(tok.Succeeded);
            var principal = svc.ValidateBearerAccessToken(tok.AccessToken!, "https://idp.kapson.com");
            Assert.NotNull(principal);
            Assert.Contains(principal!.FindAll("scp"), c => c.Value == "finsys.journals.write");
            Assert.Contains(principal.FindAll("scp"), c => c.Value == "finsys.reconciliation.read");
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }
}
