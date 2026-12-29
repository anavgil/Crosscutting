namespace Crosscutting.Api.Options;

/// <summary>
/// Configures cross-origin resource sharing for <c>Crosscutting.Api</c>.
/// </summary>
public sealed class CorsOptions
{
    /// <summary>
    /// Explicit origins allowed by the default CORS policy.
    /// </summary>
    public List<string> AllowedOrigins { get; set; } = [];

    /// <summary>
    /// Allows every origin. This is disabled by default and should be used only when explicitly needed.
    /// </summary>
    public bool AllowAnyOrigin { get; set; }

    public bool AllowAnyHeader { get; set; } = true;

    public bool AllowAnyMethod { get; set; } = true;
}
