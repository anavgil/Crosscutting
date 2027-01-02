using Crosscutting.Common.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Crosscutting.Api.Identity;

/// <summary>
/// Evaluates <see cref="PermissionRequirement"/> against the current user permissions.
/// </summary>
internal sealed class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
    private readonly ICurrentUser currentUser;
    private readonly IOptions<Crosscutting.Api.Options.AuthorizationOptions> authorizationOptions;

    /// <summary>
    /// Initializes a new instance of the <see cref="PermissionAuthorizationHandler"/> class.
    /// </summary>
    public PermissionAuthorizationHandler(
        ICurrentUser currentUser,
        IOptions<Crosscutting.Api.Options.AuthorizationOptions> authorizationOptions)
    {
        this.currentUser = currentUser;
        this.authorizationOptions = authorizationOptions;
    }

    /// <inheritdoc />
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        PermissionRequirement requirement)
    {
        if (context.User.Identity?.IsAuthenticated != true)
        {
            return Task.CompletedTask;
        }

        if (!authorizationOptions.Value.Enabled || currentUser.HasPermission(requirement.Permission))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
