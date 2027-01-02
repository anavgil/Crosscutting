namespace Crosscutting.Api.Options;

/// <summary>
/// Configures bearer-token authentication for <c>Crosscutting.Api</c>.
/// </summary>
public sealed class AuthenticationOptions
{
    /// <summary>
    /// Configuration section bound to these options.
    /// </summary>
    public const string SectionName = "Crosscutting:Authentication";

    /// <summary>
    /// Enables bearer-token authentication when <see langword="true"/>.
    /// </summary>
    public bool Enabled { get; set; }

    /// <summary>
    /// Gets or sets the OIDC authority/issuer URL used to validate tokens.
    /// </summary>
    public string Authority { get; set; } = "";

    /// <summary>
    /// Gets or sets the expected token audience.
    /// </summary>
    public string Audience { get; set; } = "";

    /// <summary>
    /// Gets or sets whether HTTPS is required to retrieve OIDC metadata.
    /// </summary>
    public bool RequireHttpsMetadata { get; set; } = true;

    /// <summary>
    /// Gets or sets the claim type that carries user roles.
    /// </summary>
    public string RoleClaimType { get; set; } = "role";

    /// <summary>
    /// Gets or sets the claim type that carries the user display name.
    /// </summary>
    public string NameClaimType { get; set; } = "name";

    /// <summary>
    /// Gets or sets whether authentication may stay disabled in Production.
    /// </summary>
    public bool AllowDisabledInProduction { get; set; }
}
