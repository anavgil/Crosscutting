using Crosscutting.Cache.Idempotency;
using Crosscutting.Cache.Locking;
using Crosscutting.Cache.Options;
using Crosscutting.Cache.Services.Abstraction;
using Crosscutting.Cache.Services.Implementation;
using Crosscutting.Common.Configurations.Redis;
using Crosscutting.Common.Idempotency;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using StackExchange.Redis;

namespace Crosscutting.Cache.DependencyInjection
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection AddCache(this IServiceCollection services, IConfiguration configuration)
        {
            ArgumentNullException.ThrowIfNull(configuration);

            var redisSettings = new RedisSettingsBinder();
            configuration.GetSection("redis").Bind(redisSettings);

            return services.AddCache(redisSettings);
        }

        public static IServiceCollection AddCache(this IServiceCollection services, Action<RedisSettingsBinder> configure)
        {
            ArgumentNullException.ThrowIfNull(configure);

            var redisSettings = new RedisSettingsBinder();
            configure(redisSettings);

            return services.AddCache(redisSettings);
        }

        private static IServiceCollection AddCache(this IServiceCollection services, RedisSettingsBinder redisSettings)
        {
            var validation = new RedisSettingsValidator().Validate(Microsoft.Extensions.Options.Options.DefaultName, redisSettings);
            if (validation.Failed)
            {
                throw new OptionsValidationException(
                    nameof(RedisSettingsBinder),
                    typeof(RedisSettingsBinder),
                    validation.Failures);
            }

            services.AddSingleton<IValidateOptions<RedisSettingsBinder>, RedisSettingsValidator>();

            services.AddSingleton<IOptions<RedisSettingsBinder>>(Microsoft.Extensions.Options.Options.Create(redisSettings));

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

                services.TryAddSingleton<IConnectionMultiplexer>(
                    _ => ConnectionMultiplexer.Connect(configurationOptions));
                services.TryAddSingleton<IDistributedLock>(serviceProvider => new RedisDistributedLock(
                    serviceProvider.GetRequiredService<IConnectionMultiplexer>(),
                    serviceProvider.GetService<TimeProvider>()));
            }
            else
            {
                services.AddDistributedMemoryCache(option =>
                {
                });

                services.TryAddSingleton<IDistributedLock>(_ => new UnavailableDistributedLock());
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
            services.TryAddSingleton<IIdempotencyStore, CacheIdempotencyStore>();

            return services;
        }
    }
}
