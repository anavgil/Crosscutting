using Microsoft.Extensions.Options;

namespace Crosscutting.Api.Options;

public sealed class CorsOptionsValidator : IValidateOptions<CorsOptions>
{
    public ValidateOptionsResult Validate(string? name, CorsOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (!options.AllowAnyOrigin && options.AllowedOrigins.Count == 0)
        {
            return ValidateOptionsResult.Fail(
                "CorsOptions.AllowedOrigins must contain at least one origin unless CorsOptions.AllowAnyOrigin is explicitly enabled.");
        }

        foreach (var origin in options.AllowedOrigins)
        {
            if (!Uri.TryCreate(origin, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
            {
                return ValidateOptionsResult.Fail(
                    "CorsOptions.AllowedOrigins entries must be absolute HTTP or HTTPS URLs.");
            }
        }

        return ValidateOptionsResult.Success;
    }
}
