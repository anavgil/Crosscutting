using Crosscutting.Cache.DependencyInjection;
using Crosscutting.Cache.Locking;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.Redis;

namespace Crosscutting.Tests;

[TestClass]
public sealed class DistributedLockRedisTests
{
    [TestMethod]
    public async Task Redis_container_lock_acquire_release_and_lease_expiry_when_docker_is_available()
    {
        RedisContainer redis;

        try
        {
            redis = new RedisBuilder("redis:7-alpine").Build();
            await redis.StartAsync();
        }
        catch
        {
            Assert.Inconclusive("Docker is not available for Redis Testcontainer.");
            return;
        }

        await using (redis)
        {
            var services = new ServiceCollection();
            services.AddLogging();
            services.AddCache(settings =>
            {
                settings.UseRedis = true;
                settings.RedisConnectionString = redis.GetConnectionString();
            });

            await using var provider = services.BuildServiceProvider();
            var distributedLock = provider.GetRequiredService<IDistributedLock>();
            var key = "job-" + Guid.NewGuid().ToString("N");

            Assert.IsTrue(distributedLock.IsEnabled);

            var acquired = await distributedLock.TryAcquireAsync(key, TimeSpan.FromSeconds(10), TimeSpan.FromSeconds(1));
            Assert.IsNotNull(acquired);
            Assert.IsNull(await distributedLock.TryAcquireAsync(key, TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(200)));

            await acquired!.DisposeAsync();

            var reacquired = await distributedLock.TryAcquireAsync(key, TimeSpan.FromSeconds(10));
            Assert.IsNotNull(reacquired);
            await reacquired!.DisposeAsync();

            var leasing = await distributedLock.TryAcquireAsync(key, TimeSpan.FromMilliseconds(200));
            Assert.IsNotNull(leasing);

            await Task.Delay(400);

            var afterExpiry = await distributedLock.TryAcquireAsync(key, TimeSpan.FromSeconds(10), TimeSpan.FromMilliseconds(500));
            Assert.IsNotNull(afterExpiry);

            await leasing!.DisposeAsync();
            Assert.IsNull(await distributedLock.TryAcquireAsync(key, TimeSpan.FromSeconds(10), TimeSpan.Zero));

            await afterExpiry!.DisposeAsync();
        }
    }
}
