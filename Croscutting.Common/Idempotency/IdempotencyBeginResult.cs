namespace Crosscutting.Common.Idempotency;

/// <summary>
/// Result returned by <see cref="IIdempotencyStore.TryBeginAsync"/>.
/// </summary>
public sealed record IdempotencyBeginResult(
    IdempotencyBeginStatus Status,
    IdempotencyResponseSnapshot? Snapshot = null)
{
    public static IdempotencyBeginResult Acquired { get; } = new(IdempotencyBeginStatus.Acquired);

    public static IdempotencyBeginResult InProgress { get; } = new(IdempotencyBeginStatus.InProgress);

    public static IdempotencyBeginResult Conflict { get; } = new(IdempotencyBeginStatus.Conflict);

    public static IdempotencyBeginResult Replay(IdempotencyResponseSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        return new IdempotencyBeginResult(IdempotencyBeginStatus.Replay, snapshot);
    }
}
