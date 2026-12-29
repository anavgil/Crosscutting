using Microsoft.Extensions.Options;

namespace Crosscutting.Api.Options;

public sealed class SecurityHeadersOptionsValidator : IValidateOptions<SecurityHeadersOptions>
{
    public ValidateOptionsResult Validate(string? name, SecurityHeadersOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.UseContentSecurityPolicy && string.IsNullOrWhiteSpace(options.ContentSecurityPolicy))
        {
            return ValidateOptionsResult.Fail(
                "SecurityHeadersOptions.ContentSecurityPolicy is required when UseContentSecurityPolicy is true.");
        }

        return ValidateOptionsResult.Success;
    }
}
