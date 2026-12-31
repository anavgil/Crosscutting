namespace Crosscutting.Cache.Locking;

internal sealed class UnavailableDistributedLock : IDistributedLock
{
    public bool IsEnabled => false;

    public ValueTask<IAsyncDisposable?> TryAcquireAsync(
        string key,
        TimeSpan leaseTime,
        TimeSpan timeout = default,
        CancellationToken ct = default)
        => throw new DistributedLockUnavailableException();
}
