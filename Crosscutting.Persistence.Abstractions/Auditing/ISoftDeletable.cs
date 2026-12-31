namespace Crosscutting.Persistence.Abstractions.Auditing;

/// <summary>
/// Marks an entity that is deleted logically instead of physically.
/// </summary>
public interface ISoftDeletable
{
    bool IsDeleted { get; set; }

    DateTimeOffset? DeletedAt { get; set; }

    string? DeletedBy { get; set; }
}
