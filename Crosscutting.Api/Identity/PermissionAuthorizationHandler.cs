using Crosscutting.Common.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Options;

namespace Crosscutting.Api.Identity;

/// <summary>
/// Evaluates <see cref="PermissionRequirement"/> against the current user permissions.
/// </summary>
internal sealed class PermissionAuthorizationHandler(
    ICurrentUser currentUser,
    IOptions<Crosscutting.Api.Options.AuthorizationOptions> authorizationOptions)
    : AuthorizationHandler<PermissionRequirement>
{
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
