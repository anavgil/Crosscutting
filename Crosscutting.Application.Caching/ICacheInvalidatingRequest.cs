namespace Crosscutting.Application.Caching;

/// <summary>
/// Opts a request (typically a write command) into cache tag invalidation after a successful handler.
/// </summary>
public interface ICacheInvalidatingRequest
{
    /// <summary>
    /// Gets the cache tags to remove after the handler completes successfully.
    /// </summary>
    IReadOnlyCollection<string> CacheTags { get; }
}
