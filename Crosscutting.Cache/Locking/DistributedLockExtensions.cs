namespace Crosscutting.Cache.Locking;

public static class DistributedLockExtensions
{
    /// <summary>
    /// Acquires a lock or throws <see cref="TimeoutException"/> when it cannot be acquired within
    /// <paramref name="timeout"/>.
    /// </summary>
    public static async ValueTask<IAsyncDisposable> AcquireAsync(
        this IDistributedLock distributedLock,
        string key,
        TimeSpan leaseTime,
        TimeSpan timeout = default,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(distributedLock);

        var handle = await distributedLock.TryAcquireAsync(key, leaseTime, timeout, ct);

        if (handle is null)
        {
            throw new TimeoutException($"Could not acquire distributed lock '{key}' within the configured timeout.");
        }

        return handle;
    }
}
