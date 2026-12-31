using Microsoft.Extensions.Options;

namespace Crosscutting.Api.Options;

public sealed class IdempotencyOptionsValidator : IValidateOptions<IdempotencyOptions>
{
    public ValidateOptionsResult Validate(string? name, IdempotencyOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.HeaderName))
        {
            return ValidateOptionsResult.Fail("IdempotencyOptions.HeaderName is required.");
        }

        if (options.MaxKeyLength is < 1 or > 1024)
        {
            return ValidateOptionsResult.Fail("IdempotencyOptions.MaxKeyLength must be between 1 and 1024.");
        }

        if (options.TimeToLive <= TimeSpan.Zero)
        {
            return ValidateOptionsResult.Fail("IdempotencyOptions.TimeToLive must be greater than zero.");
        }

        if (options.MutatingMethods is null || options.MutatingMethods.Length == 0)
        {
            return ValidateOptionsResult.Fail("IdempotencyOptions.MutatingMethods must contain at least one HTTP method.");
        }

        if (options.MutatingMethods.Any(string.IsNullOrWhiteSpace))
        {
            return ValidateOptionsResult.Fail("IdempotencyOptions.MutatingMethods cannot contain empty values.");
        }

        return ValidateOptionsResult.Success;
    }
}
