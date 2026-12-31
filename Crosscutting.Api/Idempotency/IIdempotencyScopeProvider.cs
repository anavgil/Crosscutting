using Microsoft.AspNetCore.Http;

namespace Crosscutting.Api.Idempotency;

/// <summary>
/// Resolves the tenant/user scope included in idempotency storage keys.
/// </summary>
public interface IIdempotencyScopeProvider
{
    string GetScope(HttpContext context);
}
