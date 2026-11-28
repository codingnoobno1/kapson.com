namespace Vispl_Kapson.Contracts.Caching;

public sealed class CachingOptions
{
    public const string SectionName = "Caching";

    /// <summary>Memory (Day-1 default) | Redis (Scale-out for millions of users &amp; orders).</summary>
    public string Provider { get; set; } = "Memory";
    public string? RedisConnectionString { get; set; }
    public string InstancePrefix { get; set; } = "kapson:";
    public bool EnableSignalRBackplane { get; set; }
    public bool EnableDistributedRateLimiting { get; set; }
}

/// <summary>
/// Distributed-ready cache abstraction. Runs over IMemoryCache on Day 1 and swaps to
/// Redis without changing callers when Caching:Provider = "Redis".
/// </summary>
public interface IAppCache
{
    string ProviderName { get; }
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);
    Task SetAsync<T>(string key, T value, TimeSpan ttl, CancellationToken cancellationToken = default);
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
}

/// <summary>
/// Atomic short-lived checkout stock reservation contract (Memory Day-1 → Redis Lua at scale).
/// </summary>
public interface IStockHoldStore
{
    Task<bool> TryReserveAsync(string storeCode, string skuCode, int quantity, int maxAvailable, TimeSpan ttl, CancellationToken cancellationToken = default);
    Task ReleaseAsync(string storeCode, string skuCode, int quantity, CancellationToken cancellationToken = default);
    Task<int> GetReservedAsync(string storeCode, string skuCode, CancellationToken cancellationToken = default);
}

