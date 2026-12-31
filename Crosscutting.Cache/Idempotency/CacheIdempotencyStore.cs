using System.Text.Json;
using Crosscutting.Cache.Locking;
using Crosscutting.Cache.Services.Abstraction;
using Crosscutting.Common.Idempotency;
using Microsoft.Extensions.Caching.Hybrid;

namespace Crosscutting.Cache.Idempotency;

/// <summary>
/// Cache-backed idempotency store. Uses the configured distributed lock when Redis is enabled and a
/// process-local lock otherwise so concurrent callers see a single reservation per key.
/// </summary>
public sealed class CacheIdempotencyStore(ICacheService cache, IDistributedLock? distributedLock = null)
    : IIdempotencyStore
{
    private const string CacheKeyPrefix = "idempotency:";
    private const string LockKeyPrefix = "idempotency-lock:";
    private static readonly TimeSpan LockLeaseTime = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan LockTimeout = TimeSpan.FromSeconds(5);
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);

    private readonly ICacheService cache = cache ?? throw new ArgumentNullException(nameof(cache));
    private readonly SemaphoreSlim localLock = new(1, 1);

    public async ValueTask<IdempotencyBeginResult> TryBeginAsync(
        string key,
        string requestFingerprint,
        TimeSpan timeToLive,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestFingerprint);
        ValidateTimeToLive(timeToLive);

        await using var handle = await AcquireLockAsync(key, ct).ConfigureAwait(false);

        var cacheKey = CacheKeyPrefix + key;
        var created = false;
        var json = await cache.GetOrCreateAsync(
            cacheKey,
            _ =>
            {
                created = true;
                return ValueTask.FromResult(Serialize(new CachedIdempotencyEntry
                {
                    Fingerprint = requestFingerprint
                }));
            },
            CreateEntryOptions(timeToLive),
            tags: null,
            ct).ConfigureAwait(false);

        if (created)
        {
            return IdempotencyBeginResult.Acquired;
        }

        var entry = Deserialize(json);

        if (!string.Equals(entry.Fingerprint, requestFingerprint, StringComparison.Ordinal))
        {
            return IdempotencyBeginResult.Conflict;
        }

        if (!entry.Completed || entry.Snapshot is null)
        {
            return IdempotencyBeginResult.InProgress;
        }

        return IdempotencyBeginResult.Replay(entry.Snapshot);
    }

    public async ValueTask CompleteAsync(
        string key,
        string requestFingerprint,
        IdempotencyResponseSnapshot response,
        TimeSpan timeToLive,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestFingerprint);
        ArgumentNullException.ThrowIfNull(response);
        ValidateTimeToLive(timeToLive);

        await using var handle = await AcquireLockAsync(key, ct).ConfigureAwait(false);

        var entry = new CachedIdempotencyEntry
        {
            Fingerprint = requestFingerprint,
            Completed = true,
            Snapshot = response
        };

        await cache.SetAsync(
            CacheKeyPrefix + key,
            Serialize(entry),
            CreateEntryOptions(timeToLive),
            tags: null,
            ct).ConfigureAwait(false);
    }

    public async ValueTask AbortAsync(string key, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        await using var handle = await AcquireLockAsync(key, ct).ConfigureAwait(false);
        await cache.RemoveAsync(CacheKeyPrefix + key, ct).ConfigureAwait(false);
    }

    private async ValueTask<IAsyncDisposable> AcquireLockAsync(string key, CancellationToken ct)
    {
        if (distributedLock is { IsEnabled: true })
        {
            var handle = await distributedLock.TryAcquireAsync(
                LockKeyPrefix + key,
                LockLeaseTime,
                LockTimeout,
                ct).ConfigureAwait(false);

            if (handle is null)
            {
                throw new TimeoutException("Could not acquire the idempotency store lock within the configured timeout.");
            }

            return handle;
        }

        await localLock.WaitAsync(ct).ConfigureAwait(false);
        return new LocalLockHandle(localLock);
    }

    private static HybridCacheEntryOptions CreateEntryOptions(TimeSpan timeToLive)
        => new()
        {
            Expiration = timeToLive,
            LocalCacheExpiration = timeToLive
        };

    private static void ValidateTimeToLive(TimeSpan timeToLive)
    {
        if (timeToLive <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(timeToLive), timeToLive, "Time to live must be greater than zero.");
        }
    }

    private static string Serialize(CachedIdempotencyEntry entry)
        => JsonSerializer.Serialize(entry, SerializerOptions);

    private static CachedIdempotencyEntry Deserialize(string json)
        => JsonSerializer.Deserialize<CachedIdempotencyEntry>(json, SerializerOptions)
           ?? throw new InvalidOperationException("Stored idempotency entry is invalid.");

    private sealed class LocalLockHandle(SemaphoreSlim semaphore) : IAsyncDisposable
    {
        private int disposed;

        public ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref disposed, 1) == 0)
            {
                semaphore.Release();
            }

            return ValueTask.CompletedTask;
        }
    }

    private sealed class CachedIdempotencyEntry
    {
        public string Fingerprint { get; set; } = string.Empty;

        public bool Completed { get; set; }

        public IdempotencyResponseSnapshot? Snapshot { get; set; }
    }
}
