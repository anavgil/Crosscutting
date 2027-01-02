using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;

namespace Crosscutting.Api.Options;

/// <summary>
/// Validates cross-option rules between authentication and authorization.
/// </summary>
public sealed class IdentityStartupValidator : IValidateOptions<AuthenticationOptions>
{
    private readonly IConfiguration configuration;

    /// <summary>
    /// Initializes a new instance of the <see cref="IdentityStartupValidator"/> class.
    /// </summary>
    public IdentityStartupValidator(IConfiguration configuration)
    {
        this.configuration = configuration;
    }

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
