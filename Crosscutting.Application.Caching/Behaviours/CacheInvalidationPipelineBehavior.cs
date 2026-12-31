using Crosscutting.Cache.Services.Abstraction;
using MediatR;

namespace Crosscutting.Application.Caching.Behaviours;

/// <summary>
/// Removes the tags declared by <see cref="ICacheInvalidatingRequest"/> after the handler succeeds.
/// Failed handlers leave the cache untouched.
/// </summary>
public sealed class CacheInvalidationPipelineBehavior<TRequest, TResponse>(ICacheService cache)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : class
{
    private readonly ICacheService cache = cache ?? throw new ArgumentNullException(nameof(cache));

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not ICacheInvalidatingRequest invalidatingRequest)
        {
            return await next(cancellationToken).ConfigureAwait(false);
        }

        var tags = invalidatingRequest.CacheTags?.ToArray() ?? [];
        ValidateTags(tags, typeof(TRequest));

        var response = await next(cancellationToken).ConfigureAwait(false);

        foreach (var tag in tags)
        {
            await cache.RemoveByTagAsync(tag, cancellationToken).ConfigureAwait(false);
        }

        return response;
    }

    private static void ValidateTags(string[] tags, Type requestType)
    {
        foreach (var tag in tags)
        {
            if (string.IsNullOrWhiteSpace(tag))
            {
                throw new InvalidOperationException(
                    $"Request '{requestType.FullName}' contains an empty cache tag to invalidate.");
            }
        }
    }
}
