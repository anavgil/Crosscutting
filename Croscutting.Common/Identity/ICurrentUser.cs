namespace Crosscutting.Common.Identity;

/// <summary>
/// Exposes the current authenticated user to application and cross-cutting services without
/// depending on ASP.NET Core types.
/// </summary>
public interface ICurrentUser
{
    /// <summary>
    /// Gets whether the current request has an authenticated principal.
    /// </summary>
    bool IsAuthenticated { get; }

    /// <summary>
    /// Gets the authenticated user identifier when available.
    /// </summary>
    string? UserId { get; }

    /// <summary>
    /// Gets the authenticated user display name when available.
    /// </summary>
    string? UserName { get; }

    /// <summary>
    /// Gets the tenant identifier when available.
    /// </summary>
    string? TenantId { get; }

    /// <summary>
    /// Gets the roles granted to the current user.
    /// </summary>
    IReadOnlyCollection<string> Roles { get; }

    /// <summary>
    /// Gets the permissions granted to the current user.
    /// </summary>
    IReadOnlyCollection<string> Permissions { get; }

    /// <summary>
    /// Determines whether the current user belongs to the specified role.
    /// </summary>
    bool IsInRole(string role);

    /// <summary>
    /// Determines whether the current user holds the specified permission.
    /// </summary>
    bool HasPermission(string permission);
}
