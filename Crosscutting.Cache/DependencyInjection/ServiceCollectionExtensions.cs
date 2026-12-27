using Croscutting.Common.Configurations.Redis;
using Crosscutting.Cache.Services.Abstraction;
using Crosscutting.Cache.Services.Implementation;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Crosscutting.Cache.DependencyInjection
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddCache(this IServiceCollection services, IOptions<RedisSettingsBinder> settings)
        {
            var redisSettings = settings.Value;

            if (redisSettings.UseRedis)
            {

                var configurationOptions = new ConfigurationOptions
                {
                    EndPoints = { redisSettings.RedisConnectionString },
                    Ssl = redisSettings.UseSSL,
                    Password = redisSettings.RedisToken,
                    ClientName = redisSettings.InstanceName,
                };

                services.AddStackExchangeRedisCache(options =>
                {
                    options.ConfigurationOptions = configurationOptions;
                });
            }
            else
            {
                services.AddDistributedMemoryCache(option =>
                {
                });
            }


            services.AddHybridCache(options =>
            {
                options.MaximumKeyLength = 1024;
                options.MaximumPayloadBytes = 1024 * 1024;
                options.DefaultEntryOptions = new HybridCacheEntryOptions
                {
                    Expiration = TimeSpan.FromMinutes(5),
                    LocalCacheExpiration = TimeSpan.FromMinutes(1)
                };
            });

            services.TryAddSingleton<ICacheService, HybridCacheService>();

            return services;
        }
    }
}