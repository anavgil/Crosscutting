namespace Crosscutting.Cache.Locking;

/// <summary>
/// Acquires short-lived distributed locks identified by a key.
/// </summary>
public interface IDistributedLock
{
    /// <summary>
    /// Indicates whether distributed locking is backed by Redis. When false, attempts to acquire a lock throw
    /// <see cref="DistributedLockUnavailableException"/>.
    /// </summary>
    bool IsEnabled { get; }

    /// <summary>
    /// Tries to acquire a lock until <paramref name="timeout"/> elapses.
    /// <paramref name="timeout"/> equal to <see cref="TimeSpan.Zero"/> performs a single attempt.
    /// Returns null when the lock is held by another owner; disposing the returned handle releases the lock
    /// only if this acquisition still owns it. The lease expires automatically after <paramref name="leaseTime"/>.
    /// </summary>
    ValueTask<IAsyncDisposable?> TryAcquireAsync(
        string key,
        TimeSpan leaseTime,
        TimeSpan timeout = default,
        CancellationToken ct = default);
}
