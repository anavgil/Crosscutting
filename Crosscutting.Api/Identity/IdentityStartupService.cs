using Crosscutting.Api.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Crosscutting.Api.Identity;

/// <summary>
/// Logs a startup warning when authentication or authorization is disabled.
/// </summary>
internal sealed class IdentityStartupService(
    IOptions<AuthenticationOptions> authenticationOptions,
    IOptions<AuthorizationOptions> authorizationOptions,
    ILogger<IdentityStartupService> logger) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        var disabled = new List<string>();

        if (!authenticationOptions.Value.Enabled)
        {
            disabled.Add("authentication");
        }

        if (!authorizationOptions.Value.Enabled)
        {
            disabled.Add("authorization");
        }

        if (disabled.Count > 0)
        {
            logger.LogWarning(
                "Crosscutting identity capabilities are disabled: {Capabilities}.",
                string.Join(", ", disabled));
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
