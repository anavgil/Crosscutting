using Crosscutting.Api.Options;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Crosscutting.Api.Identity;

/// <summary>
/// Logs a startup warning when authentication or authorization is disabled.
/// </summary>
internal sealed class IdentityStartupService : IHostedService
{
    private readonly IOptions<AuthenticationOptions> authenticationOptions;
    private readonly IOptions<AuthorizationOptions> authorizationOptions;
    private readonly ILogger<IdentityStartupService> logger;

    public IdentityStartupService(
        IOptions<AuthenticationOptions> authenticationOptions,
        IOptions<AuthorizationOptions> authorizationOptions,
        ILogger<IdentityStartupService> logger)
    {
        this.authenticationOptions = authenticationOptions;
        this.authorizationOptions = authorizationOptions;
        this.logger = logger;
    }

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
