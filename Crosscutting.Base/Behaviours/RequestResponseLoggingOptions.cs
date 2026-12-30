namespace Crosscutting.Application.Behaviours;

/// <summary>
/// Configures request/response logging performed by <see cref="RequestResponseLoggingBehavior{TRequest, TResponse}"/>.
/// </summary>
public sealed class RequestResponseLoggingOptions
{
    /// <summary>
    /// When false (default), only request/response types and the correlation identifier are logged.
    /// </summary>
    public bool LogPayloads { get; set; }

    /// <summary>
    /// Maximum number of characters logged for serialized payloads when <see cref="LogPayloads"/> is enabled.
    /// </summary>
    public int MaxPayloadLength { get; set; } = 2048;
}
