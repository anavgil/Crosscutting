using Microsoft.Extensions.Options;

namespace Crosscutting.Api.Options;

/// <summary>
/// Validates <see cref="AuthorizationOptions"/>.
/// </summary>
public sealed class AuthorizationOptionsValidator : IValidateOptions<AuthorizationOptions>
{
    /// <inheritdoc />
    public ValidateOptionsResult Validate(string? name, AuthorizationOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.PermissionClaimType))
        {
            return ValidateOptionsResult.Fail("Crosscutting:Authorization:PermissionClaimType is required.");
        }

        return ValidateOptionsResult.Success;
    }
}
