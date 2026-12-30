using Crosscutting.Cache.Services.Abstraction;
using Microsoft.Extensions.Caching.Hybrid;

namespace Crosscutting.Cache.Services.Implementation;

public sealed class HybridCacheService(HybridCache cache) : ICacheService
{
    public async ValueTask<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, ValueTask<T>> factory,
        HybridCacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(factory);

        return await cache.GetOrCreateAsync(
            key,
            factory,
            options,
            tags,
            ct);
    }

    public async ValueTask SetAsync<T>(
        string key,
        T value,
        HybridCacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        await cache.SetAsync(key, value, options, tags, ct);
    }

    public async ValueTask RemoveAsync(string key, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        await cache.RemoveAsync(key, ct);
    }

    public async ValueTask RemoveByTagAsync(string tag, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tag);
        await cache.RemoveByTagAsync(tag, ct);
    }
}
