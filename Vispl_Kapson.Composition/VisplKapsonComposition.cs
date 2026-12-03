using Microsoft.AspNetCore.Builder;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Vispl_Kapson.Api.Controllers;
using Vispl_Kapson.BM.Careers;
using Vispl_Kapson.BM.Enterprise;
using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.BM.Storefront;
using Vispl_Kapson.Contracts.Caching;
using Vispl_Kapson.Contracts.Careers;
using Vispl_Kapson.Contracts.Platform;
using Vispl_Kapson.DL.Caching;
using Vispl_Kapson.DL.Careers;
using Vispl_Kapson.DL.Enterprise;
using Vispl_Kapson.DL.ITF;
using Vispl_Kapson.DL.Storefront;
using Vispl_Kapson.Identity.Customer;
using Vispl_Kapson.Identity.Enterprise;
using Vispl_Kapson.Identity.Shared;
using Vispl_Kapson.UIVM;
using Vispl_Kapson.Worker;

namespace Vispl_Kapson.Composition;

/// <summary>
/// Central Composition Root (aligned with Vispl.HRManagement.Composition).
/// Wires Identity (2-DB Auth), DL (2 Domain DBs + Redis Prep), BM (Business Managers),
/// UIVM (ViewModels), Worker (Background Outbox/Alerts), and REST APIs.
/// </summary>
public static class VisplKapsonComposition
{
    public static IServiceCollection AddVisplKapsonPlatform(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // 1. Dedicated Auth Layer (2-DB Separation: KapsonEnterpriseAuthDb + KapsonCustomerAuthDb)
        services.AddPlatformIdentity(configuration);

        // 2. Data Layer (KapsonStoreDb + KapsonErpDb + Redis/Memory Cache Prep)
        services.AddPlatformData(configuration);

        // 2b. Phase 0 Headless HRMS Careers BFF Gateway (server-to-server HTTPS, zero DB sharing)
        services.Configure<CareersIntegrationOptions>(configuration.GetSection(CareersIntegrationOptions.SectionName));
        services.AddHttpClient<IHrmsCareersGateway, HrmsCareersHttpGateway>((sp, client) =>
        {
            var opts = sp.GetRequiredService<IOptions<CareersIntegrationOptions>>().Value;
            var baseUrl = string.IsNullOrWhiteSpace(opts.HrmsBaseUrl) ? "http://localhost:7000" : opts.HrmsBaseUrl.Trim();
            if (!baseUrl.EndsWith('/')) baseUrl += "/";
            client.BaseAddress = new Uri(baseUrl, UriKind.Absolute);
            client.Timeout = TimeSpan.FromSeconds(Math.Clamp(opts.TimeoutSeconds, 2, 60));
        }).AddHttpMessageHandler<CorrelationIdDelegatingHandler>();

        // 3. Business Manager Layer (strictly isolates UI/API from DL/DbContexts)
        services.AddScoped<IStorefrontManager, StorefrontManager>();
        services.AddScoped<IKapNowService, KapNowService>();
        services.AddScoped<ICareersManager, CareersManager>();
        services.AddScoped<IEnterprisePortalManager, EnterprisePortalManager>();
        services.AddScoped<IFinSysJournalManager, FinSysJournalManager>();
        services.AddScoped<IFinSysCoreManager, FinSysCoreManager>();
        services.AddScoped<IStorefrontAdminManager, StorefrontAdminManager>();
        services.AddScoped<IFinSysReportsManager, FinSysReportsManager>();
        services.AddScoped<IRetailOperationsManager, RetailOperationsManager>();
        services.AddScoped<IUserThemePreferenceManager, UserThemePreferenceManager>();
        services.AddSingleton<IExcelWorkbookService, Vispl_Kapson.BM.Excel.ExcelWorkbookService>();
        services.AddScoped<IInfraDiagnosticsManager, InfraDiagnosticsManager>();

        // 4. UI ViewModels Layer
        services.AddScoped<StorefrontSessionViewModel>();

        // 5. Background Worker Layer (can be toggled off on dedicated web-only replicas via Workers:Enabled=false)
        if (configuration.GetValue("Workers:Enabled", true))
        {
            services.AddHostedService<OutboxAndAlertsWorker>();
        }

        // 6. Versioned REST & Mobile API Layer
        services.AddControllers()
            .AddApplicationPart(typeof(PlatformApiAssemblyMarker).Assembly);

        return services;
    }

    public static async Task InitializeVisplKapsonDatabasesAsync(this WebApplication app)
    {
        if (!app.Configuration.GetValue("Database:InitializeOnStartup", true)) return;

        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<EnterpriseIdentityInitializer>().InitializeAsync();
        await scope.ServiceProvider.GetRequiredService<CustomerIdentityInitializer>().InitializeAsync();
        await scope.ServiceProvider.GetRequiredService<StorefrontSeeder>().InitializeAsync();
        await scope.ServiceProvider.GetRequiredService<ErpSeeder>().InitializeAsync();
    }
}

internal sealed class InfraDiagnosticsManager(
    EnterpriseIdentityDbContext enterpriseAuthDb,
    CustomerIdentityDbContext customerAuthDb,
    StorefrontDbContext storefrontDb,
    ErpDbContext erpDb,
    IAppCache appCache,
    IOptions<CachingOptions> cachingOpts,
    IOptions<PortalRoutingOptions> routingOpts,
    IHrmsIntegrationClient hrmsClient,
    IHostEnvironment env) : IInfraDiagnosticsManager
{
    public Task<InfraDiagnosticsDto> GetDiagnosticsAsync(CancellationToken ct = default) =>
        GetDiagnosticsAsync(includeExternalHrms: false, ct);

    public async Task<InfraDiagnosticsDto> GetDiagnosticsAsync(bool includeExternalHrms, CancellationToken ct = default)
    {
        var entOk = await enterpriseAuthDb.Database.CanConnectAsync(ct);
        var custOk = await customerAuthDb.Database.CanConnectAsync(ct);
        var storeOk = await storefrontDb.Database.CanConnectAsync(ct);
        var erpOk = await erpDb.Database.CanConnectAsync(ct);

        var entUsers = entOk ? await enterpriseAuthDb.Users.CountAsync(ct) : 0;
        var custUsers = custOk ? await customerAuthDb.Customers.CountAsync(ct) : 0;
        var brands = storeOk ? await storefrontDb.BrandStorefronts.CountAsync(ct) : 0;
        var stores = storeOk ? await storefrontDb.StoreLocations.CountAsync(ct) : 0;
        var policy = entOk ? await enterpriseAuthDb.TenantChannelPolicies.AsNoTracking().FirstOrDefaultAsync(t => t.TenantKey == "kapson", ct) : null;
        var lifecycleInboxCount = entOk ? await enterpriseAuthDb.LifecycleInbox.CountAsync(ct) : 0;

        var erpOutboxPending = 0;
        var finSysAccepted = 0;
        var finSysDr = 0m;
        var finSysCr = 0m;
        if (erpOk)
        {
            erpOutboxPending = await erpDb.OutboxMessages.CountAsync(x => x.ProcessedUtc == null, ct);
            var finBatches = await erpDb.FinSysJournalInbox
                .AsNoTracking()
                .Where(x => x.TenantKey == "kapson" && x.Status == "Accepted")
                .Select(x => new { x.TotalDebit, x.TotalCredit })
                .ToListAsync(ct);
            finSysAccepted = finBatches.Count;
            finSysDr = finBatches.Sum(x => x.TotalDebit);
            finSysCr = finBatches.Sum(x => x.TotalCredit);
        }

        var hrmsReachable = false;
        var hrmsActiveEmployees = 0;
        var hrmsOutboxPending = 0;
        var hrmsOutboxPosted = 0;
        var hrmsStatus = "Local probe only";

        if (includeExternalHrms)
        {
            var summary = await hrmsClient.GetExecutiveSummaryAsync("kapson", ct);
            hrmsReachable = summary.IsLive;
            hrmsActiveEmployees = summary.ActiveEmployees;
            hrmsStatus = string.IsNullOrWhiteSpace(summary.StatusMessage)
                ? (summary.IsLive ? "Connected via RS256 M2M" : "Unreachable")
                : summary.StatusMessage;

            if (summary.IsLive)
            {
                var hrmsOutbox = await hrmsClient.GetAccountingOutboxAsync("kapson", ct);
                hrmsOutboxPending = hrmsOutbox.Count(x =>
                    string.Equals(x.Status, "Pending", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(x.Status, "Failed", StringComparison.OrdinalIgnoreCase));
                hrmsOutboxPosted = hrmsOutbox.Count(x =>
                    string.Equals(x.Status, "Posted", StringComparison.OrdinalIgnoreCase));
            }
        }

        return new InfraDiagnosticsDto(
            EnvironmentName: env.EnvironmentName,
            CacheProvider: $"{appCache.ProviderName} ({cachingOpts.Value.Provider})",
            RedisConfigured: string.Equals(cachingOpts.Value.Provider, "Redis", StringComparison.OrdinalIgnoreCase),
            DataProtectionStorage: "Persistent FileSystem / KeyVault Ready",
            EnterpriseAuthDbHealthy: entOk,
            CustomerAuthDbHealthy: custOk,
            StorefrontDbHealthy: storeOk,
            ErpDbHealthy: erpOk,
            ManagementEntryUrl: routingOpts.Value.ManagementCustomHost ?? routingOpts.Value.ManagementBasePath,
            ManagementCustomHost: routingOpts.Value.ManagementCustomHost,
            CustomerMobileApiEnabled: policy?.CustomerMobileApiEnabled ?? true,
            EnterpriseMobileApiEnabled: policy?.EnterpriseMobileApiEnabled ?? true,
            PosApiEnabled: policy?.PosApiEnabled ?? true,
            BrandStorefrontCount: brands,
            ActiveStoreCount: stores,
            EnterpriseUserCount: entUsers,
            CustomerUserCount: custUsers,
            ErpOutboxPendingCount: erpOutboxPending,
            FinSysAcceptedBatches: finSysAccepted,
            FinSysTotalDebits: finSysDr,
            FinSysTotalCredits: finSysCr,
            FinSysIsBalanced: finSysDr == finSysCr,
            LifecycleInboxCount: lifecycleInboxCount,
            HrmsReachable: hrmsReachable,
            HrmsActiveEmployees: hrmsActiveEmployees,
            HrmsOutboxPendingCount: hrmsOutboxPending,
            HrmsOutboxPostedCount: hrmsOutboxPosted,
            HrmsStatusMessage: hrmsStatus);
    }
}
