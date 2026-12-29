using Crosscutting.Api.Options;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Options;
using AspNetCorsOptions = Microsoft.AspNetCore.Cors.Infrastructure.CorsOptions;

namespace Crosscutting.Api.DependencyInjection;

internal sealed class CorsPolicyConfigureOptions(IOptions<Crosscutting.Api.Options.CorsOptions> options)
    : IConfigureOptions<AspNetCorsOptions>
{
    public void Configure(AspNetCorsOptions corsOptions)
    {
        var settings = options.Value;

        corsOptions.AddDefaultPolicy(policy =>
        {
            if (settings.AllowAnyOrigin)
                policy.AllowAnyOrigin();
            else
                policy.WithOrigins(settings.AllowedOrigins.ToArray());

            if (settings.AllowAnyHeader)
                policy.AllowAnyHeader();

            if (settings.AllowAnyMethod)
                policy.AllowAnyMethod();
        });
    }
}
