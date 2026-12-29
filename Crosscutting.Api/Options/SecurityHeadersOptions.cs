namespace Crosscutting.Api.Options;

/// <summary>
/// Configures HTTP security headers emitted by <c>Crosscutting.Api</c>.
/// </summary>
public sealed class SecurityHeadersOptions
{
    public bool RemoveServerHeaders { get; set; } = true;
    public string FrameOptions { get; set; } = "DENY";
    public string ContentTypeOptions { get; set; } = "nosniff";
    public string ReferrerPolicy { get; set; } = "no-referrer";
    public string CacheControl { get; set; } = "no-cache, no-store";
    public bool UseLegacyXssProtection { get; set; }
    public bool UseContentSecurityPolicy { get; set; } = true;
    public bool ContentSecurityPolicyReportOnly { get; set; } = true;
    public string ContentSecurityPolicy { get; set; } =
        "default-src 'self'; script-src 'self'; style-src 'self'; font-src 'self'; img-src 'self'; frame-src 'self'";
}
