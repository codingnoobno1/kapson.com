using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.StaticFiles;
using Vispl_Kapson.Api.Middleware;
using Vispl_Kapson.BM.ITF;
using Vispl_Kapson.Composition;
using Vispl_Kapson.Identity.Shared;
using Vispl_Kapson.UI.Components;

var builder = WebApplication.CreateBuilder(args);

builder.Logging.ClearProviders();
builder.Logging.AddConsole();
builder.Logging.AddDebug();

var isAzureAppService = !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("WEBSITE_SITE_NAME"));
if (!isAzureAppService &&
    string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")) &&
    string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("PORT")))
{
    // Port 7100 avoids colliding with kapson_hrms (:7000)
    builder.WebHost.UseUrls("http://localhost:7100");
}

builder.Services.AddHttpContextAccessor();
builder.Services
    .AddRazorComponents()
    .AddInteractiveServerComponents();

var keysPath = builder.Configuration["DataProtection:KeysPath"] ?? ".data-protection-keys";
var resolvedKeysPath = Path.IsPathRooted(keysPath)
    ? keysPath
    : Path.Combine(builder.Environment.ContentRootPath, keysPath);
Directory.CreateDirectory(resolvedKeysPath);

builder.Services
    .AddDataProtection()
    .SetApplicationName(builder.Configuration["DataProtection:ApplicationName"] ?? "Vispl_Kapson")
    .PersistKeysToFileSystem(new DirectoryInfo(resolvedKeysPath));

builder.Services.AddAntiforgery(options =>
{
    options.Cookie.Name = "Vispl_Kapson.Antiforgery.v1";
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.SameSite = SameSiteMode.Lax;
    options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
        ? CookieSecurePolicy.SameAsRequest
        : CookieSecurePolicy.Always;
});

builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    if (isAzureAppService || builder.Configuration.GetValue("ForwardedHeaders:TrustAllProxies", false))
    {
        options.KnownNetworks.Clear();
        options.KnownProxies.Clear();
    }
    foreach (var proxy in builder.Configuration.GetSection("ForwardedHeaders:KnownProxies").Get<string[]>() ?? [])
    {
        if (IPAddress.TryParse(proxy, out var addr)) options.KnownProxies.Add(addr);
    }
});

// Single Vispl Composition Root (wires Identity, DL, BM, UIVM, Worker & Api)
builder.Services.AddVisplKapsonPlatform(builder.Configuration);

var app = builder.Build();

await app.InitializeVisplKapsonDatabasesAsync();

app.UseForwardedHeaders();
app.UseMiddleware<CorrelationIdMiddleware>();
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
    if (!isAzureAppService)
    {
        app.UseHttpsRedirection();
    }
}

var apkTypes = new FileExtensionContentTypeProvider();
apkTypes.Mappings[".apk"] = "application/vnd.android.package-archive";
app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = apkTypes });
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<MobileChannelGateMiddleware>();
app.UseAntiforgery();

// Kubernetes, VMSS & Azure App Service Probes
app.MapGet("/health/live", () => Results.Ok(new { status = "Live", utc = DateTimeOffset.UtcNow })).AllowAnonymous();
app.MapGet("/health/ready", async (IInfraDiagnosticsManager diagnostics, CancellationToken ct) =>
{
    var d = await diagnostics.GetDiagnosticsAsync(ct);
    var checks = new
    {
        enterpriseAuthDb = d.EnterpriseAuthDbHealthy,
        customerAuthDb = d.CustomerAuthDbHealthy,
        storefrontDb = d.StorefrontDbHealthy,
        erpDb = d.ErpDbHealthy,
        erpOutboxPending = d.ErpOutboxPendingCount,
        finSysAcceptedBatches = d.FinSysAcceptedBatches,
        finSysBalanced = d.FinSysIsBalanced,
        lifecycleInboxCount = d.LifecycleInboxCount
    };
    var healthy = d.EnterpriseAuthDbHealthy && d.CustomerAuthDbHealthy && d.StorefrontDbHealthy && d.ErpDbHealthy;
    return healthy
        ? Results.Ok(new { status = "Ready", checks })
        : Results.Json(new { status = "Degraded", checks }, statusCode: StatusCodes.Status503ServiceUnavailable);
}).AllowAnonymous();

app.Map("/Error", () => Results.Content(
    "<!doctype html><title>Error</title><h1>Something went wrong</h1><p>Please try again.</p>",
    "text/html",
    statusCode: StatusCodes.Status500InternalServerError));

app.MapPlatformIdentityEndpoints();
app.MapControllers();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
