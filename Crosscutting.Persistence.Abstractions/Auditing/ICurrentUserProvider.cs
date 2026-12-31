namespace Crosscutting.Persistence.Abstractions.Auditing;

/// <summary>
/// Resolves the current user identifier used to stamp audit and soft-delete fields.
/// </summary>
public interface ICurrentUserProvider
{
    string? UserId { get; }
}
