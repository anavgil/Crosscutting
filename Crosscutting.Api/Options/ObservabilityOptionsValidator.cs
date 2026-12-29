using Microsoft.Extensions.Options;

namespace Crosscutting.Api.Options;

/// <summary>
/// Validates OpenTelemetry configuration before exporters are started.
/// </summary>
public sealed class ObservabilityOptionsValidator : IValidateOptions<ObservabilityOptions>
{
    public ValidateOptionsResult Validate(string? name, ObservabilityOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (string.IsNullOrWhiteSpace(options.ServiceName))
        {
            return ValidateOptionsResult.Fail(
                "ObservabilityOptions.ServiceName is required when OpenTelemetry is enabled.");
        }

        if (!Uri.TryCreate(options.CollectorUrl, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return ValidateOptionsResult.Fail(
                "ObservabilityOptions.CollectorUrl must be an absolute HTTP or HTTPS URL.");
        }

        return ValidateOptionsResult.Success;
    }
}
