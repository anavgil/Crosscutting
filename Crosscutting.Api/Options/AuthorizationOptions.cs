namespace Crosscutting.Api.Options;

/// <summary>
/// Configures claim-based authorization for <c>Crosscutting.Api</c>.
/// </summary>
public sealed class AuthorizationOptions
{
    /// <summary>
    /// Configuration section bound to these options.
    /// </summary>
    public const string SectionName = "Crosscutting:Authorization";

    /// <summary>
    /// Default claim type used to carry permissions.
    /// </summary>
    public const string DefaultPermissionClaimType = "permission";

    /// <summary>
    /// Enables RBAC permission evaluation when <see langword="true"/>.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets the claim type that carries permissions.
    /// </summary>
    public string PermissionClaimType { get; set; } = DefaultPermissionClaimType;
}
