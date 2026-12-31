using Crosscutting.Cache.DependencyInjection;
using Crosscutting.Cache.Locking;
using Microsoft.Extensions.DependencyInjection;

namespace Crosscutting.Tests;

[TestClass]
public sealed class DistributedLockTests
{
    [TestMethod]
    public async Task Lock_acquires_releases_and_blocks_concurrent_owners()
    {
        var timeProvider = new MutableTimeProvider(new DateTimeOffset(2026, 12, 31, 10, 0, 0, TimeSpan.Zero));
        var backend = new FakeLockBackend(timeProvider);
        var distributedLock = new RedisDistributedLock(backend, timeProvider);

        var first = await distributedLock.TryAcquireAsync("job-1", TimeSpan.FromSeconds(30));

        Assert.IsNotNull(first);
        Assert.IsTrue(backend.Contains("lock:job-1"));
        Assert.IsNull(await distributedLock.TryAcquireAsync("job-1", TimeSpan.FromSeconds(30), TimeSpan.Zero));

        await first!.DisposeAsync();
        Assert.IsFalse(backend.Contains("lock:job-1"));

        var second = await distributedLock.TryAcquireAsync("job-1", TimeSpan.FromSeconds(30));
        Assert.IsNotNull(second);
        await second!.DisposeAsync();
    }

    [TestMethod]
    public async Task Lock_dispose_is_idempotent()
    {
        var timeProvider = new MutableTimeProvider(new DateTimeOffset(2026, 12, 31, 10, 0, 0, TimeSpan.Zero));
        var backend = new FakeLockBackend(timeProvider);
        var distributedLock = new RedisDistributedLock(backend, timeProvider);

        var handle = await distributedLock.TryAcquireAsync("job", TimeSpan.FromSeconds(30));
        Assert.IsNotNull(handle);

        await handle!.DisposeAsync();
        await handle.DisposeAsync();

        Assert.IsFalse(backend.Contains("lock:job"));
    }

    [TestMethod]
    public async Task Lease_expiry_allows_new_owner_and_stale_handle_does_not_release_it()
    {
        var timeProvider = new MutableTimeProvider(new DateTimeOffset(2026, 12, 31, 10, 0, 0, TimeSpan.Zero));
        var backend = new FakeLockBackend(timeProvider);
        var distributedLock = new RedisDistributedLock(backend, timeProvider);

        var staleHandle = await distributedLock.TryAcquireAsync("job", TimeSpan.FromSeconds(10));
        Assert.IsNotNull(staleHandle);

        timeProvider.Now = timeProvider.Now.AddSeconds(11);

        var newHandle = await distributedLock.TryAcquireAsync("job", TimeSpan.FromSeconds(10));
        Assert.IsNotNull(newHandle);

        await staleHandle!.DisposeAsync();

        Assert.IsTrue(backend.Contains("lock:job"));
        Assert.IsNull(await distributedLock.TryAcquireAsync("job", TimeSpan.FromSeconds(10), TimeSpan.Zero));

        await newHandle!.DisposeAsync();
        Assert.IsFalse(backend.Contains("lock:job"));
    }

    [TestMethod]
    public async Task Acquire_waits_and_succeeds_when_lock_is_released_within_timeout()
    {
        var timeProvider = new MutableTimeProvider(new DateTimeOffset(2026, 12, 31, 10, 0, 0, TimeSpan.Zero));
        var backend = new FakeLockBackend(timeProvider);
        var distributedLock = new RedisDistributedLock(backend, retryDelay: TimeSpan.FromMilliseconds(5));

        var first = await distributedLock.TryAcquireAsync("job", TimeSpan.FromSeconds(30));
        Assert.IsNotNull(first);

        var waitTask = distributedLock
            .TryAcquireAsync("job", TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(2))
            .AsTask();

        await Task.Delay(30);
        await first!.DisposeAsync();

        var second = await waitTask;

        Assert.IsNotNull(second);
        await second!.DisposeAsync();
    }

    [TestMethod]
    public async Task Acquire_times_out_and_extensions_throw_timeout_exception()
    {
        var timeProvider = new MutableTimeProvider(new DateTimeOffset(2026, 12, 31, 10, 0, 0, TimeSpan.Zero));
        var backend = new FakeLockBackend(timeProvider);
        var distributedLock = new RedisDistributedLock(backend, retryDelay: TimeSpan.FromMilliseconds(5));

        var first = await distributedLock.TryAcquireAsync("job", TimeSpan.FromSeconds(30));
        Assert.IsNotNull(first);

        var notAcquired = await distributedLock.TryAcquireAsync("job", TimeSpan.FromSeconds(30), TimeSpan.FromMilliseconds(30));
        Assert.IsNull(notAcquired);

        await Assert.ThrowsExactlyAsync<TimeoutException>(
            async () => await distributedLock.AcquireAsync("job", TimeSpan.FromSeconds(30), TimeSpan.FromMilliseconds(30)));

        await first!.DisposeAsync();
    }

    [TestMethod]
    public async Task Acquire_is_cancellation_aware_before_and_during_wait()
    {
        var timeProvider = new MutableTimeProvider(new DateTimeOffset(2026, 12, 31, 10, 0, 0, TimeSpan.Zero));
        var backend = new FakeLockBackend(timeProvider);
        var distributedLock = new RedisDistributedLock(backend, retryDelay: TimeSpan.FromMilliseconds(5));

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => distributedLock
                .TryAcquireAsync("job", TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(1), new CancellationToken(true))
                .AsTask());

        var first = await distributedLock.TryAcquireAsync("job", TimeSpan.FromSeconds(30));
        Assert.IsNotNull(first);

        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(50));
        var waitTask = distributedLock
            .TryAcquireAsync("job", TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(5), cts.Token)
            .AsTask();

        await Assert.ThrowsAsync<OperationCanceledException>(() => waitTask);
        await first!.DisposeAsync();
    }

    [TestMethod]
    public async Task Validation_rejects_invalid_key_lease_and_timeout()
    {
        var timeProvider = new MutableTimeProvider(new DateTimeOffset(2026, 12, 31, 10, 0, 0, TimeSpan.Zero));
        var distributedLock = new RedisDistributedLock(new FakeLockBackend(timeProvider), timeProvider);

        await Assert.ThrowsExactlyAsync<ArgumentNullException>(
            () => distributedLock.TryAcquireAsync(null!, TimeSpan.FromSeconds(1)).AsTask());
        await Assert.ThrowsExactlyAsync<ArgumentException>(
            () => distributedLock.TryAcquireAsync("  ", TimeSpan.FromSeconds(1)).AsTask());
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(
            () => distributedLock.TryAcquireAsync("job", TimeSpan.Zero).AsTask());
        await Assert.ThrowsExactlyAsync<ArgumentOutOfRangeException>(
            () => distributedLock.TryAcquireAsync("job", TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(-1)).AsTask());
    }

    [TestMethod]
    public async Task Redis_disabled_returns_unavailable_lock_with_clear_failure()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCache(settings => settings.UseRedis = false);

        await using var provider = services.BuildServiceProvider();
        var distributedLock = provider.GetRequiredService<IDistributedLock>();

        Assert.IsFalse(distributedLock.IsEnabled);
        await Assert.ThrowsExactlyAsync<DistributedLockUnavailableException>(
            async () => await distributedLock.TryAcquireAsync("job", TimeSpan.FromSeconds(5)));
        await Assert.ThrowsExactlyAsync<DistributedLockUnavailableException>(
            async () => await distributedLock.AcquireAsync("job", TimeSpan.FromSeconds(5)));
    }

    private sealed class FakeLockBackend(MutableTimeProvider timeProvider) : IDistributedLockBackend
    {
        private readonly object gate = new();
        private readonly Dictionary<string, Entry> entries = [];

        public bool Contains(string key)
        {
            lock (gate)
            {
                RemoveExpired(key, timeProvider.GetUtcNow());
                return entries.ContainsKey(key);
            }
        }

        public ValueTask<bool> TryAcquireAsync(string key, string token, TimeSpan leaseTime, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            lock (gate)
            {
                var now = timeProvider.GetUtcNow();
                RemoveExpired(key, now);

                if (entries.ContainsKey(key))
                {
                    return ValueTask.FromResult(false);
                }

                entries[key] = new Entry(token, now + leaseTime);
                return ValueTask.FromResult(true);
            }
        }

        public ValueTask ReleaseAsync(string key, string token, CancellationToken ct)
        {
            ct.ThrowIfCancellationRequested();

            lock (gate)
            {
                if (entries.TryGetValue(key, out var entry) && entry.Token == token)
                {
                    entries.Remove(key);
                }
            }

            return ValueTask.CompletedTask;
        }

        private void RemoveExpired(string key, DateTimeOffset now)
        {
            if (entries.TryGetValue(key, out var entry) && entry.ExpiresAt <= now)
            {
                entries.Remove(key);
            }
        }

        private sealed record Entry(string Token, DateTimeOffset ExpiresAt);
    }

    private sealed class MutableTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
