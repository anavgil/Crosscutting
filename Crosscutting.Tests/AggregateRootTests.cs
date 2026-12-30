using Crosscutting.Domain.Entities;
using Crosscutting.Domain.Events;

namespace Crosscutting.Tests;

[TestClass]
public sealed class AggregateRootTests
{
    [TestMethod]
    public void AggregateRoot_uses_identity_based_equality()
    {
        var first = new TestAggregate(1);
        var second = new TestAggregate(1);

        Assert.AreEqual(first, second);
        Assert.AreEqual(first.GetHashCode(), second.GetHashCode());
    }

    [TestMethod]
    public void AggregateRoot_preserves_domain_event_order()
    {
        var aggregate = new TestAggregate(1);
        var first = new TestDomainEvent("first");
        var second = new TestDomainEvent("second");

        aggregate.Raise(first);
        aggregate.Raise(second);

        CollectionAssert.AreEqual(new IDomainEvent[] { first, second }, aggregate.DomainEvents.ToArray());
    }

    [TestMethod]
    public void AggregateRoot_exposes_read_only_domain_events()
    {
        var aggregate = new TestAggregate(1);
        aggregate.Raise(new TestDomainEvent("first"));

        var events = aggregate.DomainEvents as IList<IDomainEvent>;

        Assert.IsNotNull(events);
        Assert.ThrowsExactly<NotSupportedException>(() => events.Add(new TestDomainEvent("second")));
    }

    [TestMethod]
    public void AggregateRoot_dequeues_domain_events_and_clears_them()
    {
        var aggregate = new TestAggregate(1);
        var first = new TestDomainEvent("first");
        var second = new TestDomainEvent("second");
        aggregate.Raise(first);
        aggregate.Raise(second);

        var dequeued = aggregate.DequeueDomainEvents();

        CollectionAssert.AreEqual(new IDomainEvent[] { first, second }, dequeued.ToArray());
        Assert.IsEmpty(aggregate.DomainEvents);
        Assert.IsEmpty(aggregate.DequeueDomainEvents());
    }

    [TestMethod]
    public void AggregateRoot_clears_domain_events_without_returning_them()
    {
        var aggregate = new TestAggregate(1);
        aggregate.Raise(new TestDomainEvent("first"));

        aggregate.ClearDomainEvents();

        Assert.IsEmpty(aggregate.DomainEvents);
    }

    [TestMethod]
    public void AggregateRoot_rejects_null_domain_events()
    {
        var aggregate = new TestAggregate(1);

        Assert.ThrowsExactly<ArgumentNullException>(() => aggregate.Raise(null!));
    }

    private sealed class TestAggregate : AggregateRoot<int>
    {
        public TestAggregate()
        {
        }

        public TestAggregate(int id) : base(id)
        {
        }

        public void Raise(IDomainEvent domainEvent) => AddDomainEvent(domainEvent);
    }

    private sealed record TestDomainEvent(string Name) : IDomainEvent;
}
