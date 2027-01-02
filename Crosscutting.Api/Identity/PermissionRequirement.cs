using Microsoft.AspNetCore.Authorization;

namespace Crosscutting.Api.Identity;

/// <summary>
/// Requires an authenticated user holding a specific permission when authorization is enabled.
/// </summary>
internal sealed class PermissionRequirement : IAuthorizationRequirement
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PermissionRequirement"/> class.
    /// </summary>
    public PermissionRequirement(string permission)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(permission);
        Permission = permission;
    }

    /// <summary>
    /// Gets the required permission name.
    /// </summary>
    public string Permission { get; }
}
