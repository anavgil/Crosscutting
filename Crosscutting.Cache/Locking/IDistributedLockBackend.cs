namespace Crosscutting.Cache.Locking;

internal interface IDistributedLockBackend
{
    ValueTask<bool> TryAcquireAsync(string key, string token, TimeSpan leaseTime, CancellationToken ct);

    ValueTask ReleaseAsync(string key, string token, CancellationToken ct);
}
