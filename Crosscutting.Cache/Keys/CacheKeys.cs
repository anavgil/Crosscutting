namespace Crosscutting.Cache.Keys;

/// <summary>
/// Convenience helpers for consistent cache keys, tenant scopes and invalidation tags.
/// </summary>
public static class CacheKeys
{
    public const char Separator = CacheKeyBuilder.Separator;
    public const string TenantSegment = CacheKeyBuilder.TenantSegment;
    public const string GlobalTenantSegment = CacheKeyBuilder.GlobalTenantSegment;

    /// <summary>
    /// Creates a key in the form <c>prefix:tenant:id:segment...</c> or <c>prefix:global:segment...</c>.
    /// </summary>
    public static string Create(string prefix, string? tenantId, params string[] segments)
    {
        ArgumentNullException.ThrowIfNull(segments);

        var builder = new CacheKeyBuilder(prefix).ForTenant(tenantId);

        foreach (var segment in segments)
        {
            builder.Add(segment);
        }

        return builder.Build();
    }

    /// <summary>
    /// Creates a tenant-scoped cache tag for use with <c>ICacheService</c> tag invalidation.
    /// </summary>
    public static string CreateTag(string tag, string? tenantId)
        => new CacheKeyBuilder(tag).ForTenant(tenantId).Build();
}
