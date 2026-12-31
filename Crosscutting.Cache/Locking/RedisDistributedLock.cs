using StackExchange.Redis;

namespace Crosscutting.Cache.Locking;

public sealed class RedisDistributedLock : IDistributedLock
{
    internal const string KeyPrefix = "lock:";
    private static readonly TimeSpan DefaultRetryDelay = TimeSpan.FromMilliseconds(100);

    private readonly IDistributedLockBackend backend;
    private readonly TimeProvider timeProvider;
    private readonly TimeSpan retryDelay;

    public RedisDistributedLock(IConnectionMultiplexer connection, TimeProvider? timeProvider = null)
        : this(new RedisLockBackend(connection), timeProvider, null)
    {
    }

    internal RedisDistributedLock(
        IDistributedLockBackend backend,
        TimeProvider? timeProvider = null,
        TimeSpan? retryDelay = null)
    {
        ArgumentNullException.ThrowIfNull(backend);
        this.backend = backend;
        this.timeProvider = timeProvider ?? TimeProvider.System;
        this.retryDelay = retryDelay ?? DefaultRetryDelay;

        if (this.retryDelay <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(retryDelay), this.retryDelay, "Retry delay must be greater than zero.");
        }
    }

    public bool IsEnabled => true;

    public async ValueTask<IAsyncDisposable?> TryAcquireAsync(
        string key,
        TimeSpan leaseTime,
        TimeSpan timeout = default,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        if (leaseTime <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(leaseTime), leaseTime, "Lease time must be greater than zero.");
        }

        if (timeout < TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(timeout), timeout, "Timeout must be zero or greater.");
        }

        ct.ThrowIfCancellationRequested();

        var redisKey = KeyPrefix + key;
        var startedAt = timeProvider.GetUtcNow();

        while (true)
        {
            ct.ThrowIfCancellationRequested();

            var token = Guid.NewGuid().ToString("N");

            if (await backend.TryAcquireAsync(redisKey, token, leaseTime, ct).ConfigureAwait(false))
            {
                return new RedisLockHandle(backend, redisKey, token);
            }

            if (timeout <= TimeSpan.Zero)
            {
                return null;
            }

            var elapsed = timeProvider.GetUtcNow() - startedAt;

            if (elapsed >= timeout)
            {
                return null;
            }

            var remaining = timeout - elapsed;
            var delay = remaining < retryDelay ? remaining : retryDelay;
            await Task.Delay(delay, timeProvider, ct).ConfigureAwait(false);
        }
    }

    private sealed class RedisLockHandle(IDistributedLockBackend backend, string key, string token) : IAsyncDisposable
    {
        private int disposed;

        public async ValueTask DisposeAsync()
        {
            if (Interlocked.Exchange(ref disposed, 1) != 0)
            {
                return;
            }

            await backend.ReleaseAsync(key, token, CancellationToken.None).ConfigureAwait(false);
        }
    }
}
