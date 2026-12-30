using Microsoft.Extensions.Options;

namespace Crosscutting.Api.Options;

public sealed class CorrelationIdOptionsValidator : IValidateOptions<CorrelationIdOptions>
{
    public ValidateOptionsResult Validate(string? name, CorrelationIdOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.HeaderName))
        {
            return ValidateOptionsResult.Fail("CorrelationIdOptions.HeaderName is required.");
        }

        if (options.MaxLength is < 1 or > 256)
        {
            return ValidateOptionsResult.Fail("CorrelationIdOptions.MaxLength must be between 1 and 256.");
        }

        return ValidateOptionsResult.Success;
    }
}
