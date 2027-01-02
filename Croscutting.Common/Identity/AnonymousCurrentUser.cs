namespace Crosscutting.Common.Identity;

/// <summary>
/// Represents an anonymous current user when authentication is disabled or no principal exists.
/// </summary>
public sealed class AnonymousCurrentUser : ICurrentUser
{
    /// <summary>
    /// Shared anonymous current user instance.
    /// </summary>
    public static AnonymousCurrentUser Instance { get; } = new();

    /// <inheritdoc />
    public bool IsAuthenticated => false;

    /// <inheritdoc />
    public string? UserId => null;

    /// <inheritdoc />
    public string? UserName => null;

    /// <inheritdoc />
    public string? TenantId => null;

    /// <inheritdoc />
    public IReadOnlyCollection<string> Roles => Array.Empty<string>();

    /// <inheritdoc />
    public IReadOnlyCollection<string> Permissions => Array.Empty<string>();

    /// <inheritdoc />
    public bool IsInRole(string role)
    {
        return false;
    }

    /// <inheritdoc />
    public bool HasPermission(string permission)
    {
        return false;
    }
}
