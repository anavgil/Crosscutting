using Crosscutting.Cache.Services.Abstraction;
using MediatR;

namespace Crosscutting.Application.Caching.Behaviours;

/// <summary>
/// Caches responses for queries implementing <see cref="ICacheableQuery"/> through <see cref="ICacheService"/>.
/// Handler exceptions propagate and are not cached.
/// </summary>
public sealed class QueryCachingPipelineBehavior<TRequest, TResponse>(ICacheService cache)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : class
{
    private readonly ICacheService cache = cache ?? throw new ArgumentNullException(nameof(cache));

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not ICacheableQuery cacheableQuery)
        {
            return await next(cancellationToken).ConfigureAwait(false);
        }

        if (string.IsNullOrWhiteSpace(cacheableQuery.CacheKey))
        {
            throw new InvalidOperationException(
                $"Query '{typeof(TRequest).FullName}' implements {nameof(ICacheableQuery)} but its {nameof(ICacheableQuery.CacheKey)} is empty.");
        }

        var tags = cacheableQuery.CacheTags?.ToArray() ?? [];
        ValidateTags(tags, typeof(TRequest));

        return await cache.GetOrCreateAsync(
            cacheableQuery.CacheKey,
            async ct => await next(ct).ConfigureAwait(false),
            cacheableQuery.EntryOptions,
            tags,
            cancellationToken).ConfigureAwait(false);
    }

    private static void ValidateTags(string[] tags, Type requestType)
    {
        foreach (var tag in tags)
        {
            if (string.IsNullOrWhiteSpace(tag))
            {
                throw new InvalidOperationException(
                    $"Query '{requestType.FullName}' contains an empty cache tag.");
            }
        }
    }
}
