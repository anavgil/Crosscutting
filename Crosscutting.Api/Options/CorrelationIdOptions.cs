namespace Crosscutting.Api.Options;

/// <summary>
/// Configures HTTP correlation identifier handling.
/// </summary>
public sealed class CorrelationIdOptions
{
    public const string HttpContextItemKey = "Crosscutting.CorrelationId";
    public const string LogPropertyName = "CorrelationId";

    public string HeaderName { get; set; } = "X-Correlation-Id";

    public int MaxLength { get; set; } = 128;
}
