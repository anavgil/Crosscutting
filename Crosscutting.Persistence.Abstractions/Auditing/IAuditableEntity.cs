namespace Crosscutting.Persistence.Abstractions.Auditing;

/// <summary>
/// Marks an entity whose creation and modification metadata is maintained by persistence interceptors.
/// </summary>
public interface IAuditableEntity
{
    DateTimeOffset CreatedAt { get; set; }

    string? CreatedBy { get; set; }

    DateTimeOffset? UpdatedAt { get; set; }

    string? UpdatedBy { get; set; }
}
