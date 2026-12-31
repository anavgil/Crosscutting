namespace Crosscutting.Common.Idempotency;

/// <summary>
/// Captures the HTTP response details replayed for a repeated idempotent request.
/// </summary>
public sealed record IdempotencyResponseSnapshot(
    int StatusCode,
    string? ContentType,
    byte[] Body);
