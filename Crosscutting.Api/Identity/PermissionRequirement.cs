using Microsoft.AspNetCore.Authorization;

namespace Crosscutting.Api.Identity;

/// <summary>
/// Requires an authenticated user holding a specific permission when authorization is enabled.
/// </summary>
internal sealed class PermissionRequirement(string permission) : IAuthorizationRequirement
{
    /// <summary>
    /// Gets the required permission name.
    /// </summary>
    public string Permission { get; } = Validate(permission);

    private static string Validate(string permission)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(permission);
        return permission;
    }
}
