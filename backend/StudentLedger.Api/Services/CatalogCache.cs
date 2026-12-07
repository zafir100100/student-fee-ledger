using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;

namespace StudentLedger.Api.Services;

public sealed class CatalogCache(IDistributedCache cache, ILogger<CatalogCache> logger)
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(5);
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken)
    {
        try
        {
            var json = await cache.GetStringAsync(key, cancellationToken);
            return string.IsNullOrWhiteSpace(json) ? default : JsonSerializer.Deserialize<T>(json, JsonOptions);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Redis read failed for cache key {CacheKey}; continuing without cache.", key);
            return default;
        }
    }

    public async Task SetAsync<T>(string key, T value, CancellationToken cancellationToken)
    {
        try
        {
            await cache.SetStringAsync(
                key,
                JsonSerializer.Serialize(value, JsonOptions),
                new DistributedCacheEntryOptions { AbsoluteExpirationRelativeToNow = CacheDuration },
                cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Redis write failed for cache key {CacheKey}; continuing without cache.", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            await cache.RemoveAsync(key, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Redis invalidation failed for cache key {CacheKey}.", key);
        }
    }

    public async Task InvalidateCatalogAsync(CancellationToken cancellationToken)
    {
        await RemoveAsync("catalog:branches", cancellationToken);
        await RemoveAsync("catalog:programs", cancellationToken);
    }
}
