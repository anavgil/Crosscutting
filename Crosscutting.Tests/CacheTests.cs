using Crosscutting.Cache.DependencyInjection;
using Crosscutting.Cache.Options;
using Crosscutting.Cache.Services.Abstraction;
using Crosscutting.Common.Configurations.Redis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Testcontainers.Redis;

namespace Crosscutting.Tests;

[TestClass]
public sealed class CacheTests
{
    [TestMethod]
    public async Task Memory_action_overload_round_trip()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCache(settings => settings.UseRedis = false);
        await using var provider = services.BuildServiceProvider();
        var cache = provider.GetRequiredService<ICacheService>();

        var value = await cache.GetOrCreateAsync("cache:test", ct => ValueTask.FromResult(42));

        Assert.AreEqual(42, value);
    }

    [TestMethod]
    public async Task IConfiguration_overload_binds_redis_section()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["redis:UseRedis"] = "false",
                ["redis:InstanceName"] = "test"
            }).Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCache(config);
        await using var provider = services.BuildServiceProvider();
        var cache = provider.GetRequiredService<ICacheService>();

        var value = await cache.GetOrCreateAsync("cache:config", ct => ValueTask.FromResult("ok"));

        Assert.AreEqual("ok", value);
    }

    [TestMethod]
    public void Redis_enabled_requires_connection_string()
    {
        var result = new RedisSettingsValidator().Validate(Options.DefaultName, new RedisSettingsBinder
        {
            UseRedis = true,
            RedisConnectionString = ""
        });

        Assert.IsTrue(result.Failed);
    }

    [TestMethod]
    public async Task Redis_container_set_and_get_when_docker_is_available()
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
            var cache = provider.GetRequiredService<ICacheService>();

            await cache.SetAsync("redis:test", 123);
            var value = await cache.GetOrCreateAsync("redis:test", ct => ValueTask.FromResult(0));

            Assert.AreEqual(123, value);
        }
    }
}
