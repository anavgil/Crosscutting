using Crosscutting.Domain.Events;

namespace Crosscutting.Domain.Entities;

/// <summary>
/// Base type for domain aggregate roots that maintain identity and collect domain events.
/// </summary>
/// <typeparam name="TKey">Type used as the aggregate identity.</typeparam>
public abstract class AggregateRoot<TKey> : EntityBase<TKey>
    where TKey : notnull
{
    private readonly List<IDomainEvent> _domainEvents = [];

    protected AggregateRoot()
    {
    }

    protected AggregateRoot(TKey id) : base(id)
    {
    }

    /// <summary>
    /// Events raised by this aggregate and not yet dispatched or cleared.
    /// </summary>
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

    /// <summary>
    /// Registers a domain event on this aggregate.
    /// </summary>
    /// <param name="domainEvent">The event to register.</param>
    protected void AddDomainEvent(IDomainEvent domainEvent)
    {
        ArgumentNullException.ThrowIfNull(domainEvent);
        _domainEvents.Add(domainEvent);
    }

    /// <summary>
    /// Returns the pending domain events in the order they were raised and clears them.
    /// </summary>
    /// <returns>A snapshot of the events that were pending.</returns>
    public IReadOnlyList<IDomainEvent> DequeueDomainEvents()
    {
        if (_domainEvents.Count == 0)
            return [];

        var events = _domainEvents.ToArray();
        _domainEvents.Clear();
        return events;
    }

    /// <summary>
    /// Removes all pending domain events without returning them.
    /// </summary>
    public void ClearDomainEvents() => _domainEvents.Clear();
}
