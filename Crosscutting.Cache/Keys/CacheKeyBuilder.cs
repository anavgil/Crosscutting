namespace Crosscutting.Cache.Keys;

/// <summary>
/// Builds deterministic cache keys composed of validated segments separated by <see cref="Separator"/>.
/// </summary>
public sealed class CacheKeyBuilder
{
    public const char Separator = ':';
    public const string TenantSegment = "tenant";
    public const string GlobalTenantSegment = "global";

    private readonly List<string> segments = [];
    private bool tenantScopeApplied;

    public CacheKeyBuilder(string prefix)
    {
        segments.Add(ValidateSegment(prefix, nameof(prefix)));
    }

    /// <summary>
    /// Adds a tenant scope segment. A null tenant marks the key as global; whitespace is rejected.
    /// </summary>
    public CacheKeyBuilder ForTenant(string? tenantId)
    {
        if (tenantScopeApplied)
        {
            throw new InvalidOperationException("Tenant scope has already been applied to this cache key.");
        }

        tenantScopeApplied = true;

        if (tenantId is null)
        {
            segments.Add(GlobalTenantSegment);
            return this;
        }

        segments.Add(TenantSegment);
        segments.Add(ValidateSegment(tenantId, nameof(tenantId)));
        return this;
    }

    public CacheKeyBuilder Add(string segment)
    {
        segments.Add(ValidateSegment(segment, nameof(segment)));
        return this;
    }

    public CacheKeyBuilder AddRange(IEnumerable<string> segmentsToAdd)
    {
        ArgumentNullException.ThrowIfNull(segmentsToAdd);

        foreach (var segment in segmentsToAdd)
        {
            Add(segment);
        }

        return this;
    }

    public string Build() => string.Join(Separator, segments);

    private static string ValidateSegment(string? value, string paramName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, paramName);
        var normalized = value.Trim();

        if (normalized.Contains(Separator))
        {
            throw new ArgumentException($"Cache key segment cannot contain '{Separator}'.", paramName);
        }

        return normalized;
    }
}
