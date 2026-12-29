namespace Crosscutting.Domain.Entities;

/// <summary>
/// Base type for domain entities identified by a generic key.
/// </summary>
/// <typeparam name="TKey">Type used as the entity identity.</typeparam>
public abstract class EntityBase<TKey> : IEquatable<EntityBase<TKey>>
    where TKey : notnull
{
    protected EntityBase()
    {
    }

    protected EntityBase(TKey id)
    {
        ArgumentNullException.ThrowIfNull(id);
        Id = id;
    }

    public TKey Id { get; protected init; } = default!;

    public bool IsTransient => EqualityComparer<TKey>.Default.Equals(Id, default!);

    public bool Equals(EntityBase<TKey>? other)
    {
        if (other is null)
            return false;

        if (ReferenceEquals(this, other))
            return true;

        if (IsTransient || other.IsTransient)
            return false;

        return EqualityComparer<TKey>.Default.Equals(Id, other.Id);
    }

    public override bool Equals(object? obj)
    {
        if (obj is null)
            return false;

        if (ReferenceEquals(this, obj))
            return true;

        if (obj is not EntityBase<TKey> other)
            return false;

        return Equals(other);
    }

    public override int GetHashCode()
    {
        if (IsTransient)
            return base.GetHashCode();

        return EqualityComparer<TKey>.Default.GetHashCode(Id);
    }

    public static bool operator ==(EntityBase<TKey>? left, EntityBase<TKey>? right)
        => Equals(left, right);

    public static bool operator !=(EntityBase<TKey>? left, EntityBase<TKey>? right)
        => !Equals(left, right);
}
