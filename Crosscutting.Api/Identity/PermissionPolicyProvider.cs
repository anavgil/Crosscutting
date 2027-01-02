using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Crosscutting.Api.Identity;

/// <summary>
/// Resolves dynamic <c>permission:&lt;name&gt;</c> authorization policies and falls back to the default provider.
/// </summary>
internal sealed class PermissionPolicyProvider : DefaultAuthorizationPolicyProvider
{
    /// <summary>
    /// Prefix used by permission policy names.
    /// </summary>
    public const string PolicyPrefix = "permission:";

    /// <summary>
    /// Initializes a new instance of the <see cref="PermissionPolicyProvider"/> class.
    /// </summary>
    public PermissionPolicyProvider(
        IOptions<Microsoft.AspNetCore.Authorization.AuthorizationOptions> options)
        : base(options)
    {
    }

    /// <inheritdoc />
    public override Task<AuthorizationPolicy?> GetPolicyAsync(string policyName)
    {
        if (policyName.StartsWith(PolicyPrefix, StringComparison.Ordinal))
        {
            var permission = policyName[PolicyPrefix.Length..];

            if (!string.IsNullOrWhiteSpace(permission))
            {
                var policy = new AuthorizationPolicyBuilder()
                    .RequireAuthenticatedUser()
                    .AddRequirements(new PermissionRequirement(permission))
                    .Build();

                return Task.FromResult<AuthorizationPolicy?>(policy);
            }
        }

        return base.GetPolicyAsync(policyName);
    }
}
