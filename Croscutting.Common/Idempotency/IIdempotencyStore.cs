namespace Crosscutting.Common.Idempotency;

/// <summary>
/// Stores request idempotency reservations and completed response snapshots with a TTL.
/// Implementations must treat each key atomically for concurrent callers.
/// </summary>
public interface IIdempotencyStore
{
    /// <summary>
    /// Reserves <paramref name="key"/> for the request identified by <paramref name="requestFingerprint"/>,
    /// or returns the previously stored result when the key was already completed.
    /// </summary>
    ValueTask<IdempotencyBeginResult> TryBeginAsync(
        string key,
        string requestFingerprint,
        TimeSpan timeToLive,
        CancellationToken ct = default);

    /// <summary>
    /// Marks the reservation as completed and stores the response snapshot for replay.
    /// </summary>
    ValueTask CompleteAsync(
        string key,
        string requestFingerprint,
        IdempotencyResponseSnapshot response,
        TimeSpan timeToLive,
        CancellationToken ct = default);

    /// <summary>
    /// Releases a reservation that did not complete so the request can be retried.
    /// </summary>
    ValueTask AbortAsync(string key, CancellationToken ct = default);
}
