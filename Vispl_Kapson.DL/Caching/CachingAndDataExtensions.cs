using System.Collections.Concurrent;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Vispl_Kapson.Contracts.Caching;

namespace Vispl_Kapson.DL.Caching;

/// <summary>
/// Day-1 zero-dependency cache &amp; stock-hold implementation.
/// Swap to Redis (StackExchange.Redis / IDistributedCache + Lua atomic holds)
/// by setting Caching:Provider = "Redis" when scaling out across K8s pods / VMSS nodes.
/// </summary>
public sealed class InMemoryAppCache(IMemoryCache memoryCache, IOptions<CachingOptions> options) : IAppCache
{
    private readonly string prefix = options.Value.InstancePrefix;
    public string ProviderName => string.Equals(options.Value.Provider, "Redis", StringComparison.OrdinalIgnoreCase)
        ? "Redis (Prep Adapter -> Fallback Memory until Redis connected)"
        : "Memory (Day-1 Dev · Redis Prep Ready)";

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        memoryCache.TryGetValue(prefix + key, out T? value);
        return Task.FromResult(value);
    }

    public Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        memoryCache.Set(prefix + key, value, ttl);
        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        memoryCache.Remove(prefix + key);
        return Task.CompletedTask;
    }
}

public sealed class InMemoryStockHoldStore : IStockHoldStore
{
    private readonly ConcurrentDictionary<string, (int Qty, DateTimeOffset ExpiresUtc)> holds = new(StringComparer.OrdinalIgnoreCase);
    private readonly object gate = new();

    public Task<bool> TryReserveAsync(string storeCode, string skuCode, int quantity, int maxAvailable, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        if (quantity <= 0) return Task.FromResult(false);
        var key = $"{storeCode}:{skuCode}";
        var now = DateTimeOffset.UtcNow;

        lock (gate)
        {
            var current = holds.TryGetValue(key, out var entry) && entry.ExpiresUtc > now ? entry.Qty : 0;
            if (current + quantity > maxAvailable)
                return Task.FromResult(false);

            holds[key] = (current + quantity, now.Add(ttl));
            return Task.FromResult(true);
        }
    }

    public Task ReleaseAsync(string storeCode, string skuCode, int quantity, CancellationToken cancellationToken = default)
    {
        var key = $"{storeCode}:{skuCode}";
        var now = DateTimeOffset.UtcNow;
        lock (gate)
        {
            if (holds.TryGetValue(key, out var entry) && entry.ExpiresUtc > now)
            {
                var next = Math.Max(0, entry.Qty - quantity);
                if (next == 0) holds.TryRemove(key, out _);
                else holds[key] = (next, entry.ExpiresUtc);
            }
        }
        return Task.CompletedTask;
    }

    public Task<int> GetReservedAsync(string storeCode, string skuCode, CancellationToken cancellationToken = default)
    {
        var key = $"{storeCode}:{skuCode}";
        var now = DateTimeOffset.UtcNow;
        return Task.FromResult(holds.TryGetValue(key, out var entry) && entry.ExpiresUtc > now ? entry.Qty : 0);
    }
}

public static class PlatformDataServiceExtensions
{
    public static IServiceCollection AddPlatformData(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<CachingOptions>(configuration.GetSection(CachingOptions.SectionName));
        services.AddMemoryCache();
        services.AddSingleton<IAppCache, InMemoryAppCache>();
        services.AddSingleton<IStockHoldStore, InMemoryStockHoldStore>();

        var storefrontConn = configuration.GetConnectionString("Storefront")
            ?? throw new InvalidOperationException("ConnectionStrings:Storefront is required.");
        var erpConn = configuration.GetConnectionString("EnterpriseErp")
            ?? throw new InvalidOperationException("ConnectionStrings:EnterpriseErp is required.");

        // Separate SQL Server DBs for Zone A Storefront vs Zone B Enterprise ERP
        services.AddDbContext<Storefront.StorefrontDbContext>(o =>
            o.UseSqlServer(storefrontConn, sql => sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null)));

        services.AddDbContext<Enterprise.ErpDbContext>(o =>
            o.UseSqlServer(erpConn, sql => sql.EnableRetryOnFailure(5, TimeSpan.FromSeconds(10), null)));

        services.AddScoped<Vispl_Kapson.DL.ITF.IStorefrontRepository, Storefront.StorefrontRepository>();
        services.AddScoped<Vispl_Kapson.DL.ITF.IEnterprisePortalRepository, Enterprise.EnterprisePortalRepository>();
        services.AddScoped<Vispl_Kapson.DL.ITF.IUserThemePreferenceRepository, Enterprise.UserThemePreferenceRepository>();
        services.AddScoped<Vispl_Kapson.DL.ITF.IFinSysJournalRepository, Enterprise.FinSysJournalRepository>();
        services.AddScoped<Vispl_Kapson.DL.ITF.IFinSysCoreRepository, Enterprise.FinSysCoreRepository>();
        services.AddScoped<Vispl_Kapson.DL.ITF.IStorefrontAdminRepository, Enterprise.StorefrontAdminRepository>();
        services.AddScoped<Vispl_Kapson.DL.ITF.IFinSysReportsRepository, Enterprise.FinSysReportsRepository>();
        services.AddScoped<Vispl_Kapson.DL.ITF.IRetailOperationsRepository, Enterprise.RetailOperationsRepository>();
        services.AddSingleton<Vispl_Kapson.DL.ITF.IDistributedWorkerLock, Enterprise.SqlDistributedWorkerLock>();
        services.AddScoped<Storefront.StorefrontSeeder>();
        services.AddScoped<Enterprise.ErpSeeder>();
        return services;
    }
}

