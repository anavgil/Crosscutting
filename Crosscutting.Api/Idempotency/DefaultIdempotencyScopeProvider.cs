using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace Crosscutting.Api.Idempotency;

/// <summary>
/// Default scope resolver: tenant from the <c>tenant_id</c>/<c>tid</c> claim and user from the
/// <c>NameIdentifier</c>/<c>sub</c> claim.
/// </summary>
public sealed class DefaultIdempotencyScopeProvider : IIdempotencyScopeProvider
{
    public string GetScope(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var tenantId = context.User.FindFirst("tenant_id")?.Value
            ?? context.User.FindFirst("tid")?.Value;
        var userId = context.User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? context.User.FindFirst("sub")?.Value;

        return $"tenant:{tenantId ?? "global"}:user:{userId ?? "anonymous"}";
    }
}
