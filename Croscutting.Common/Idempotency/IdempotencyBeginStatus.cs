namespace Crosscutting.Common.Idempotency;

/// <summary>
/// Result of attempting to reserve an idempotency key.
/// </summary>
public enum IdempotencyBeginStatus
{
    /// <summary>The key was reserved by the caller; execute the operation.</summary>
    Acquired,

    /// <summary>A completed response exists for the same key and request fingerprint.</summary>
    Replay,

    /// <summary>The key is already in use by a concurrent request.</summary>
    InProgress,

    /// <summary>The key was previously used with a different request fingerprint.</summary>
    Conflict
}
