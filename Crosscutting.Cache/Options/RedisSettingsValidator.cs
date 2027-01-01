using Crosscutting.Common.Configurations.Redis;
using Microsoft.Extensions.Options;

namespace Crosscutting.Cache.Options;

public sealed class RedisSettingsValidator : IValidateOptions<RedisSettingsBinder>
{
    public ValidateOptionsResult Validate(string? name, RedisSettingsBinder options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.UseRedis && string.IsNullOrWhiteSpace(options.RedisConnectionString))
        {
            return ValidateOptionsResult.Fail(
                "RedisSettingsBinder.RedisConnectionString is required when Redis is enabled.");
        }

        return ValidateOptionsResult.Success;
    }
}
