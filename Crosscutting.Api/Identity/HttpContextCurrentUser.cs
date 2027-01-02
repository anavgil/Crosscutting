using System.Security.Claims;
using Crosscutting.Api.Options;
using Crosscutting.Common.Identity;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace Crosscutting.Api.Identity;

/// <summary>
/// Resolves the current user from the validated <see cref="HttpContext.User"/> principal.
/// </summary>
internal sealed class HttpContextCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor httpContextAccessor;
    private readonly IOptions<AuthenticationOptions> authenticationOptions;
    private readonly IOptions<AuthorizationOptions> authorizationOptions;

    public HttpContextCurrentUser(
        IHttpContextAccessor httpContextAccessor,
        IOptions<AuthenticationOptions> authenticationOptions,
        IOptions<AuthorizationOptions> authorizationOptions)
    {
        this.httpContextAccessor = httpContextAccessor;
        this.authenticationOptions = authenticationOptions;
        this.authorizationOptions = authorizationOptions;
    }

    public bool IsAuthenticated => GetPrincipal() is not null;

    public string? UserId => FindClaimValue(ClaimTypes.NameIdentifier, "sub");

    public string? UserName => FindClaimValue(
        authenticationOptions.Value.NameClaimType,
        ClaimTypes.Name,
        "name");

    public string? TenantId => FindClaimValue("tenant_id", "tid");

    public IReadOnlyCollection<string> Roles => GetClaimValues(authenticationOptions.Value.RoleClaimType);

    public IReadOnlyCollection<string> Permissions => GetClaimValues(authorizationOptions.Value.PermissionClaimType);

    public bool IsInRole(string role)
    {
        return !string.IsNullOrWhiteSpace(role) && Roles.Contains(role, StringComparer.Ordinal);
    }

    public bool HasPermission(string permission)
    {
        return !string.IsNullOrWhiteSpace(permission) && Permissions.Contains(permission, StringComparer.Ordinal);
    }

    private ClaimsPrincipal? GetPrincipal()
    {
        var user = httpContextAccessor.HttpContext?.User;

        return user?.Identity?.IsAuthenticated == true ? user : null;
    }

    private string? FindClaimValue(params string[] claimTypes)
    {
        var user = GetPrincipal();

        if (user is null)
        {
            return null;
        }

        foreach (var claimType in claimTypes)
        {
            if (string.IsNullOrWhiteSpace(claimType))
            {
                continue;
            }

            var value = user.FindFirst(claimType)?.Value;

            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }

    private string[] GetClaimValues(string claimType)
    {
        var user = GetPrincipal();

        if (user is null || string.IsNullOrWhiteSpace(claimType))
        {
            return [];
        }

        return user.FindAll(claimType)
            .Select(claim => claim.Value)
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.Ordinal)
            .OrderBy(value => value, StringComparer.Ordinal)
            .ToArray();
    }
}
