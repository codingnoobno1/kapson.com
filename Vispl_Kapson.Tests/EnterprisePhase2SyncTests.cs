using System.Net;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Vispl_Kapson.BM.Careers;
using Vispl_Kapson.Contracts.Auth;
using Vispl_Kapson.Contracts.Caching;
using Vispl_Kapson.Contracts.Careers;
using Vispl_Kapson.Contracts.Platform;
using Vispl_Kapson.Contracts.Storefront;
using Vispl_Kapson.DL.Caching;
using Vispl_Kapson.DL.ITF;
using Vispl_Kapson.Identity.Enterprise;
using Xunit;

namespace Vispl_Kapson.Tests;

public sealed class EnterprisePhase2SyncTests
{
    private sealed class TempHostEnv(string root) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Development;
        public string ApplicationName { get; set; } = "Vispl_Kapson.Tests";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    [Fact]
    public void DeriveNonNameEmployeeUserName_Satisfies_Section44_Policy_For_All_Formats()
    {
        var standard = EnterpriseLifecycleService.DeriveNonNameEmployeeUserName("EMP-1099");
        Assert.Equal("KPS-EMP-1099", standard);
        Assert.True(NonNameUsernamePolicy.Validate(standard, "Aarav Sharma").IsValid);

        var shortDigits = EnterpriseLifecycleService.DeriveNonNameEmployeeUserName("EMP-42");
        Assert.Equal("KPS-EMP-0042", shortDigits);
        Assert.True(NonNameUsernamePolicy.Validate(shortDigits, "Priya Verma").IsValid);

        var alphaOnly = EnterpriseLifecycleService.DeriveNonNameEmployeeUserName("EXEC-ALPHA");
        Assert.StartsWith("KPS-EMP-", alphaOnly, StringComparison.Ordinal);
        Assert.True(NonNameUsernamePolicy.Validate(alphaOnly, "Alpha Exec").IsValid);

        var collided = EnterpriseLifecycleService.DeriveNonNameEmployeeUserName("EMP-1099", collisionSuffix: 2);
        Assert.Equal("KPS-EMP-1099-2", collided);
        Assert.True(NonNameUsernamePolicy.Validate(collided, "Rohan Mehta").IsValid);
    }

    [Fact]
    public async Task OidcClientCredentials_Issues_Phase2_Sync_And_Lifecycle_Scopes_And_Rejects_Unknown_Scope()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "kapson-p2-oidc-" + Guid.NewGuid().ToString("N"));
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
                        ClientSecret = "phase2-secret-999",
                        AllowedScopes = ["hrms.admin.read", "hrms.masters.sync", "hrms.lifecycle.write"],
                        AllowedGrantTypes = ["client_credentials"],
                        Audience = "vispl.hr.api"
                    }
                ]
            });

            var svc = new EnterpriseOidcService(null!, null!, kp, opts, NullLogger<EnterpriseOidcService>.Instance);
            const string issuer = "https://idp.kapson.com";

            var ok = await svc.IssueClientCredentialsTokenAsync(issuer, "vispl-hrms-web", "phase2-secret-999", "hrms.masters.sync hrms.lifecycle.write");
            Assert.True(ok.Succeeded);
            var principal = svc.ValidateBearerAccessToken(ok.AccessToken!, issuer);
            Assert.NotNull(principal);
            Assert.Equal("enterprise_service", principal!.FindFirst("auth_zone")?.Value);
            Assert.Contains(principal.FindAll("scp"), c => c.Value == "hrms.masters.sync");
            Assert.Contains(principal.FindAll("scp"), c => c.Value == "hrms.lifecycle.write");

            var denied = await svc.IssueClientCredentialsTokenAsync(issuer, "vispl-hrms-web", "phase2-secret-999", "finsys.ledger.admin");
            Assert.False(denied.Succeeded);
            Assert.Equal("invalid_scope", denied.Error);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }

    [Fact]
    public async Task CareersManager_Serves_StaleDetailCache_During_Transient_Hrms_Restart()
    {
        var cache = new InMemoryAppCache(new MemoryCache(new MemoryCacheOptions()), Options.Create(new CachingOptions()));
        var gateway = new ToggleableDetailGateway();
        var manager = new CareersManager(
            gateway,
            new EmptyStorefrontRepo(),
            cache,
            Options.Create(new CareersIntegrationOptions { UseLiveHrmsApi = true, HrmsBaseUrl = "https://hr.kapson.com", TenantKey = "kapson", CacheMinutes = 3 }),
            Options.Create(new PortalRoutingOptions()),
            NullLogger<CareersManager>.Instance);

        // 1. Live fetch warms both primary and 30-min stale detail caches
        var live = await manager.GetOpeningDetailAsync("ecommerce-category-lead-287");
        Assert.NotNull(live);
        Assert.True(live!.IsLiveHrms);
        Assert.Equal("E-commerce Category Lead", live.Title);

        // 2. Expire primary cache and simulate transient HRMS restart (503 / socket reset)
        await cache.RemoveAsync("careers:detail:kapson:ecommerce-category-lead-287");
        gateway.IsOffline = true;

        // 3. Stale-while-revalidate prevents flashing "Position Not Found"
        var resilient = await manager.GetOpeningDetailAsync("ecommerce-category-lead-287");
        Assert.NotNull(resilient);
        Assert.False(resilient!.IsLiveHrms);
        Assert.Equal("E-commerce Category Lead", resilient.Title);
    }

    [Fact]
    public async Task HrmsIntegrationClient_SyncOrgMasters_Degrades_Cleanly_When_Hrms_Is_Offline()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), "kapson-p2-cli-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);
        try
        {
            var cfg = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["DataProtection:KeysPath"] = tempDir,
                    ["Careers:HrmsBaseUrl"] = "https://hr-offline.invalid"
                })
                .Build();
            using var kp = new EnterpriseOidcKeyProvider(cfg, new TempHostEnv(tempDir));
            var oidcOpts = Options.Create(new EnterpriseOidcOptions { Enabled = true });
            var oidc = new EnterpriseOidcService(null!, null!, kp, oidcOpts, NullLogger<EnterpriseOidcService>.Instance);

            using var http = new HttpClient(new ThrowingHandler());
            var client = new HrmsIntegrationClient(
                http,
                oidc,
                oidcOpts,
                Options.Create(new PortalRoutingOptions { StorefrontBaseUrl = "https://kapson.com" }),
                cfg,
                NullLogger<HrmsIntegrationClient>.Instance);

            var res = await client.SyncOrgMastersAsync(new OrgMasterSyncRequest(
                "kapson",
                [new OrgMasterSyncItemDto("KAPSON-RETAIL", "Kapsons Retail Pvt. Ltd.", null, null, true, 10)],
                [new OrgMasterSyncItemDto("STR-CHD-01", "Kapsons Sector 17", "KAPSON-RETAIL", "Chandigarh", true, 100)],
                [new OrgMasterSyncItemDto("CC-STR-CHD-01", "Sector 17 Cost Centre", "STR-CHD-01", null, true, 100)]));

            Assert.False(res.Succeeded);
            Assert.Contains("KapsonStoreDb", res.Message ?? string.Empty);
        }
        finally
        {
            if (Directory.Exists(tempDir)) Directory.Delete(tempDir, true);
        }
    }

    private sealed class ToggleableDetailGateway : IHrmsCareersGateway
    {
        public bool IsOffline { get; set; }

        public Task<IReadOnlyList<PublicCareerOpeningSummaryDto>> GetPublishedOpeningsAsync(string tenantKey, CancellationToken ct = default) =>
            IsOffline
                ? throw new HttpRequestException("HRMS restarting")
                : Task.FromResult<IReadOnlyList<PublicCareerOpeningSummaryDto>>([]);

        public Task<PublicCareerOpeningDetailDto?> GetOpeningDetailAsync(string tenantKey, string slug, CancellationToken ct = default)
        {
            if (IsOffline) throw new HttpRequestException("HRMS restarting");
            return Task.FromResult<PublicCareerOpeningDetailDto?>(new PublicCareerOpeningDetailDto(
                287,
                slug,
                "E-commerce Category Lead",
                "Digital Commerce",
                "Chandigarh",
                "Full-time",
                "Hybrid",
                "5-8 years",
                "Own Kapson online category merchandising.",
                ["Grow category conversion"],
                ["5+ years e-commerce"],
                null,
                null,
                [],
                [],
                IsLiveHrms: true));
        }

        public Task<CareerApplicationResultDto> SubmitApplicationAsync(string tenantKey, string slug, CareerApplicationSubmitRequest request, IReadOnlyList<CareerApplicationUploadFile> files, CancellationToken ct = default) =>
            Task.FromResult(CareerApplicationResultDto.Fail("NOT_USED", "Not used"));
    }

    private sealed class EmptyStorefrontRepo : IStorefrontRepository
    {
        public Task<IReadOnlyList<CareerOpeningSummaryDto>> GetPublishedCareersAsync(string tenantKey = "kapson", CancellationToken ct = default) => Task.FromResult<IReadOnlyList<CareerOpeningSummaryDto>>([]);
        public Task<IReadOnlyList<BrandStorefrontDto>> GetPublishedBrandsAsync(string tenantKey = "kapson", CancellationToken ct = default) => Task.FromResult<IReadOnlyList<BrandStorefrontDto>>([]);
        public Task<IReadOnlyList<BrandStorefrontDto>> GetAllBrandsAsync(string tenantKey = "kapson", CancellationToken ct = default) => Task.FromResult<IReadOnlyList<BrandStorefrontDto>>([]);
        public Task<BrandStorefrontDto?> GetBrandBySlugAsync(string? slug, string tenantKey = "kapson", CancellationToken ct = default) => Task.FromResult<BrandStorefrontDto?>(null);
        public Task<BrandStorefrontDto> SaveBrandAsync(BrandStorefrontDto dto, CancellationToken ct = default) => Task.FromResult(dto);
        public Task<IReadOnlyList<StoreLocationDto>> GetStoresAsync(string? searchOrPincode = null, double? lat = null, double? lng = null, bool activeOnly = true, string tenantKey = "kapson", CancellationToken ct = default) => Task.FromResult<IReadOnlyList<StoreLocationDto>>([]);
        public Task<StoreLocationDto> SaveStoreAsync(StoreLocationDto dto, CancellationToken ct = default) => Task.FromResult(dto);
        public Task<IReadOnlyList<CatalogProductDto>> SearchCatalogAsync(CatalogSearchRequest request, string tenantKey = "kapson", CancellationToken ct = default) => Task.FromResult<IReadOnlyList<CatalogProductDto>>([]);
        public Task<ProductDetailDto?> GetProductDetailAsync(string skuCode, string tenantKey = "kapson", CancellationToken ct = default) => Task.FromResult<ProductDetailDto?>(null);
        public Task<(StoreOrderSummaryDto? Order, string? Error)> CreateOrderAsync(CreateStoreOrderRequest request, string tenantKey = "kapson", CancellationToken ct = default) => Task.FromResult<(StoreOrderSummaryDto?, string?)>((null, null));
        public Task<IReadOnlyList<StoreOrderSummaryDto>> GetOrdersForCustomerAsync(string emailOrCustomerId, string tenantKey = "kapson", CancellationToken ct = default) => Task.FromResult<IReadOnlyList<StoreOrderSummaryDto>>([]);
        public Task<(int TotalOrders, decimal TotalRevenue, int PublishedBrands, int ActiveStores, int DarkStores)> GetDigitalSummaryAsync(string tenantKey = "kapson", CancellationToken ct = default) => Task.FromResult((0, 0m, 0, 0, 0));
    }

    private sealed class ThrowingHandler : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            throw new HttpRequestException("Simulated HRMS connection failure", null, HttpStatusCode.ServiceUnavailable);
    }
}
