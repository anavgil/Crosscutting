using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Crosscutting.Api.Options;

/// <summary>
/// Validates cross-option rules between authentication and authorization.
/// </summary>
public sealed class IdentityStartupValidator(IConfiguration configuration) : IValidateOptions<AuthenticationOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, AuthenticationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var authorizationEnabled = configuration
            .GetSection(AuthorizationOptions.SectionName)
            .GetValue<bool>("Enabled");

        if (authorizationEnabled && !options.Enabled)
        {
            return ValidateOptionsResult.Fail(
                "Authorization requires authentication. Enable Crosscutting:Authentication:Enabled or disable Crosscutting:Authorization:Enabled.");
        }

        return ValidateOptionsResult.Success;
    }
}
