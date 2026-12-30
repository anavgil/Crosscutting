namespace Crosscutting.Domain.Primitives;

/// <summary>
/// Base type for strongly typed identifiers wrapping a primitive value.
/// </summary>
/// <typeparam name="TValue">Type of the underlying identifier value.</typeparam>
public abstract class StronglyTypedId<TValue>
    : IEquatable<StronglyTypedId<TValue>>, IComparable<StronglyTypedId<TValue>>, IComparable
    where TValue : notnull
{
    protected StronglyTypedId(TValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        Value = value;
    }

    public TValue Value { get; }

    public bool Equals(StronglyTypedId<TValue>? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        if (GetType() != other.GetType())
        {
            return false;
        }

        return EqualityComparer<TValue>.Default.Equals(Value, other.Value);
    }

    public override bool Equals(object? obj)
        => obj is StronglyTypedId<TValue> other && Equals(other);

    public override int GetHashCode()
        => HashCode.Combine(GetType(), Value);

    public int CompareTo(StronglyTypedId<TValue>? other)
    {
        if (other is null)
        {
            return 1;
        }

        if (GetType() != other.GetType())
        {
            throw new ArgumentException(
                $"Cannot compare {GetType().Name} with {other.GetType().Name}.",
                nameof(other));
        }

        return Comparer<TValue>.Default.Compare(Value, other.Value);
    }

    public int CompareTo(object? obj)
    {
        if (obj is null)
        {
            return 1;
        }

        if (obj is not StronglyTypedId<TValue> other)
        {
            throw new ArgumentException($"Object must be of type {GetType().Name}.", nameof(obj));
        }

        return CompareTo(other);
    }

    public override string ToString() => Value.ToString() ?? string.Empty;

    public static explicit operator TValue(StronglyTypedId<TValue> id)
    {
        ArgumentNullException.ThrowIfNull(id);
        return id.Value;
    }

    public static bool operator ==(StronglyTypedId<TValue>? left, StronglyTypedId<TValue>? right)
        => Equals(left, right);

    public static bool operator !=(StronglyTypedId<TValue>? left, StronglyTypedId<TValue>? right)
        => !Equals(left, right);

    public static bool operator <(StronglyTypedId<TValue>? left, StronglyTypedId<TValue>? right)
        => Compare(left, right) < 0;

    public static bool operator >(StronglyTypedId<TValue>? left, StronglyTypedId<TValue>? right)
        => Compare(left, right) > 0;

    public static bool operator <=(StronglyTypedId<TValue>? left, StronglyTypedId<TValue>? right)
        => Compare(left, right) <= 0;

    public static bool operator >=(StronglyTypedId<TValue>? left, StronglyTypedId<TValue>? right)
        => Compare(left, right) >= 0;

    private static int Compare(StronglyTypedId<TValue>? left, StronglyTypedId<TValue>? right)
    {
        if (ReferenceEquals(left, right))
        {
            return 0;
        }

        if (left is null)
        {
            return -1;
        }

        if (right is null)
        {
            return 1;
        }

        return left.CompareTo(right);
    }
}
