using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace Crosscutting.Api.Options;

/// <summary>
/// Validates <see cref="AuthenticationOptions"/>.
/// </summary>
public sealed class AuthenticationOptionsValidator : IValidateOptions<AuthenticationOptions>
{
    private readonly IServiceProvider services;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuthenticationOptionsValidator"/> class.
    /// </summary>
    public AuthenticationOptionsValidator(IServiceProvider services)
    {
        this.services = services;
    }

    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, AuthenticationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();

        if (string.IsNullOrWhiteSpace(options.RoleClaimType))
        {
            failures.Add("Crosscutting:Authentication:RoleClaimType is required.");
        }

        if (string.IsNullOrWhiteSpace(options.NameClaimType))
        {
            failures.Add("Crosscutting:Authentication:NameClaimType is required.");
        }

        if (options.Enabled)
        {
            if (string.IsNullOrWhiteSpace(options.Authority))
            {
                failures.Add("Crosscutting:Authentication:Authority is required when authentication is enabled.");
            }
            else if (!Uri.TryCreate(options.Authority, UriKind.Absolute, out var authorityUri) ||
                     (authorityUri.Scheme != Uri.UriSchemeHttp && authorityUri.Scheme != Uri.UriSchemeHttps))
            {
                failures.Add("Crosscutting:Authentication:Authority must be an absolute HTTP or HTTPS URL when authentication is enabled.");
            }

            if (string.IsNullOrWhiteSpace(options.Audience))
            {
                failures.Add("Crosscutting:Authentication:Audience is required when authentication is enabled.");
            }
        }
        else
        {
            var environment = services.GetService(typeof(IHostEnvironment)) as IHostEnvironment;
            var isProduction = environment is null || environment.IsProduction();

            if (isProduction && !options.AllowDisabledInProduction)
            {
                failures.Add(
                    "Authentication is disabled in Production. Set Crosscutting:Authentication:AllowDisabledInProduction=true to explicitly allow running without authentication.");
            }
        }

        return failures.Count == 0
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(failures);
    }
}
