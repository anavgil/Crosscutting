using Microsoft.Extensions.Caching.Hybrid;

namespace Crosscutting.Application.Caching;

/// <summary>
/// Opts a query into the query caching pipeline behavior.
/// </summary>
public interface ICacheableQuery
{
    /// <summary>
    /// Gets the cache key used to store the query result. Must be non-empty.
    /// </summary>
    string CacheKey { get; }

    /// <summary>
    /// Gets the tags associated with the cached entry for later invalidation.
    /// </summary>
    IReadOnlyCollection<string> CacheTags => Array.Empty<string>();

    /// <summary>
    /// Gets optional entry options passed to <c>ICacheService.GetOrCreateAsync</c>.
    /// </summary>
    HybridCacheEntryOptions? EntryOptions => null;
}
