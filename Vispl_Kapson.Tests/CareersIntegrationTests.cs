using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Vispl_Kapson.BM.Careers;
using Vispl_Kapson.Contracts.Caching;
using Vispl_Kapson.Contracts.Careers;
using Vispl_Kapson.Contracts.Platform;
using Vispl_Kapson.Contracts.Storefront;
using Vispl_Kapson.DL.Caching;
using Vispl_Kapson.DL.Careers;
using Vispl_Kapson.DL.ITF;
using Xunit;

namespace Vispl_Kapson.Tests;

public sealed class CareersIntegrationTests
{
    [Fact]
    public async Task CareersManager_CachesLiveHrmsOpenings_AcrossRepeatedRequests()
    {
        var gateway = new CountingFakeGateway(
        [
            new PublicCareerOpeningSummaryDto(101, "flagship-store-manager", "Flagship Store Manager", "Retail Operations", "Chandigarh", "Full Time", "On-site", "5-8 years", "Lead flagship floor.", null, DateTimeOffset.UtcNow)
        ]);
        var manager = CreateManager(gateway, useLive: true);

        var first = await manager.GetCareersFeedAsync();
        var second = await manager.GetCareersFeedAsync();

        Assert.True(first.IsLiveHrms);
        Assert.Equal("Live VISPL HRMS", first.SourceLabel);
        Assert.Single(first.Openings);
        Assert.Equal("flagship-store-manager", second.Openings[0].Slug);
        Assert.Equal(1, gateway.ListCallCount); // Served from IAppCache on second call!
    }

    [Fact]
    public async Task CareersManager_FallsBackCleanlyToStorefrontDb_WhenHrmsIsOffline()
    {
        var gateway = new CountingFakeGateway([], throwOnList: true);
        var manager = CreateManager(gateway, useLive: true);

        var feed = await manager.GetCareersFeedAsync();

        Assert.False(feed.IsLiveHrms);
        Assert.Equal("Fallback Cache", feed.SourceLabel);
        Assert.NotNull(feed.StatusNotice);
        Assert.Single(feed.Openings);
        Assert.Equal("fallback-visual-merchandiser", feed.Openings[0].Slug);
    }

    [Fact]
    public async Task CareersManager_ValidatesConsentResumeAndFileType_BeforeCallingHrms()
    {
        var gateway = new CountingFakeGateway([]);
        var manager = CreateManager(gateway, useLive: true);

        var noConsent = await manager.SubmitApplicationAsync(
            "flagship-store-manager",
            new CareerApplicationSubmitRequest { FullName = "Aarav", Email = "a@kapson.com", Phone = "9876543210", ConsentGranted = false },
            []);
        Assert.False(noConsent.Succeeded);
        Assert.Equal("CONSENT_REQUIRED", noConsent.ErrorCode);

        var noResume = await manager.SubmitApplicationAsync(
            "flagship-store-manager",
            new CareerApplicationSubmitRequest { FullName = "Aarav", Email = "a@kapson.com", Phone = "9876543210", ConsentGranted = true },
            []);
        Assert.False(noResume.Succeeded);
        Assert.Equal("RESUME_REQUIRED", noResume.ErrorCode);

        using var exeStream = new MemoryStream(Encoding.UTF8.GetBytes("bad"));
        var badExt = await manager.SubmitApplicationAsync(
            "flagship-store-manager",
            new CareerApplicationSubmitRequest { FullName = "Aarav", Email = "a@kapson.com", Phone = "9876543210", ConsentGranted = true },
            [new CareerApplicationUploadFile(CareerDocumentRules.ResumeCategory, "payload.exe", "application/octet-stream", exeStream.Length, exeStream)]);
        Assert.False(badExt.Succeeded);
        Assert.Equal("UNSUPPORTED_FILE_TYPE", badExt.ErrorCode);
    }

    [Fact]
    public async Task HrmsCareersHttpGateway_SendsMultipartPayloadAndResume_AndMaps201And400Responses()
    {
        string? capturedUri = null;
        string? capturedBody = null;

        var handler = new StubHttpHandler(async (req, ct) =>
        {
            capturedUri = req.RequestUri?.ToString();
            capturedBody = await req.Content!.ReadAsStringAsync(ct);

            if (capturedUri!.Contains("bad-slug", StringComparison.Ordinal))
            {
                return new HttpResponseMessage(HttpStatusCode.BadRequest)
                {
                    Content = new StringContent("""{"title":"Resume magic bytes invalid.","code":"INVALID_FILE_CONTENT"}""", Encoding.UTF8, "application/problem+json")
                };
            }

            return new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent("""{"applicationId":42,"reference":"APP-2026-0042","stage":"Applied","appliedUtc":"2026-11-28T00:00:00Z","wasUpdate":false}""", Encoding.UTF8, "application/json")
            };
        });

        using var http = new HttpClient(handler) { BaseAddress = new Uri("https://hr.kapson.com/") };
        var gateway = new HrmsCareersHttpGateway(http, NullLogger<HrmsCareersHttpGateway>.Instance);

        using var pdf = new MemoryStream(Encoding.ASCII.GetBytes("%PDF-1.4 sample resume"));
        var ok = await gateway.SubmitApplicationAsync(
            "kapson",
            "store-manager",
            new CareerApplicationSubmitRequest { FullName = "Riya Sharma", Email = "riya@example.com", Phone = "+919876543210", ConsentGranted = true },
            [new CareerApplicationUploadFile(CareerDocumentRules.ResumeCategory, "riya-cv.pdf", "application/pdf", pdf.Length, pdf)]);

        Assert.True(ok.Succeeded);
        Assert.Equal("APP-2026-0042", ok.Reference);
        Assert.Equal("https://hr.kapson.com/api/public/v1/openings/store-manager/apply?tenant=kapson", capturedUri);
        Assert.Contains("name=payload", capturedBody!);
        Assert.Contains("name=Resume", capturedBody!);
        Assert.Contains("riya-cv.pdf", capturedBody!);

        using var pdf2 = new MemoryStream(Encoding.ASCII.GetBytes("not-a-pdf"));
        var err = await gateway.SubmitApplicationAsync(
            "kapson",
            "bad-slug",
            new CareerApplicationSubmitRequest { FullName = "Riya Sharma", Email = "riya@example.com", Phone = "+919876543210", ConsentGranted = true },
            [new CareerApplicationUploadFile(CareerDocumentRules.ResumeCategory, "bad.pdf", "application/pdf", pdf2.Length, pdf2)]);

        Assert.False(err.Succeeded);
        Assert.Equal("INVALID_FILE_CONTENT", err.ErrorCode);
        Assert.Contains("Resume magic bytes invalid", err.ErrorMessage);
    }

    private static CareersManager CreateManager(IHrmsCareersGateway gateway, bool useLive)
    {
        var cache = new InMemoryAppCache(new MemoryCache(new MemoryCacheOptions()), Options.Create(new CachingOptions()));
        var opts = Options.Create(new CareersIntegrationOptions
        {
            UseLiveHrmsApi = useLive,
            HrmsBaseUrl = "https://hr.kapson.com",
            TenantKey = "kapson",
            CacheMinutes = 3
        });
        var routing = Options.Create(new PortalRoutingOptions());
        return new CareersManager(gateway, new FallbackStorefrontRepo(), cache, opts, routing, NullLogger<CareersManager>.Instance);
    }

    private sealed class CountingFakeGateway(IReadOnlyList<PublicCareerOpeningSummaryDto> items, bool throwOnList = false) : IHrmsCareersGateway
    {
        public int ListCallCount { get; private set; }

        public Task<IReadOnlyList<PublicCareerOpeningSummaryDto>> GetPublishedOpeningsAsync(string tenantKey, CancellationToken ct = default)
        {
            ListCallCount++;
            if (throwOnList) throw new HttpRequestException("Simulated HRMS outage");
            return Task.FromResult(items);
        }

        public Task<PublicCareerOpeningDetailDto?> GetOpeningDetailAsync(string tenantKey, string slug, CancellationToken ct = default) =>
            Task.FromResult<PublicCareerOpeningDetailDto?>(null);

        public Task<CareerApplicationResultDto> SubmitApplicationAsync(string tenantKey, string slug, CareerApplicationSubmitRequest request, IReadOnlyList<CareerApplicationUploadFile> files, CancellationToken ct = default) =>
            Task.FromResult(CareerApplicationResultDto.Fail("NOT_MOCKED", "Not mocked"));
    }

    private sealed class FallbackStorefrontRepo : IStorefrontRepository
    {
        public Task<IReadOnlyList<CareerOpeningSummaryDto>> GetPublishedCareersAsync(string tenantKey = "kapson", CancellationToken ct = default) =>
            Task.FromResult<IReadOnlyList<CareerOpeningSummaryDto>>(
            [
                new CareerOpeningSummaryDto
                {
                    Id = 9, Slug = "fallback-visual-merchandiser", Title = "Visual Merchandiser",
                    Department = "Brand Experience", Location = "Chandigarh", WorkMode = "On-site",
                    EmploymentType = "Full-time", Summary = "Fallback seeded opening."
                }
            ]);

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

    private sealed class StubHttpHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            responder(request, cancellationToken);
    }
}
