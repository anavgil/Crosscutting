using Crosscutting.Domain.Entities;

namespace Crosscutting.Tests;

[TestClass]
public sealed class DomainTests
{
    [TestMethod]
    public void EntityBase_uses_identity_based_equality()
    {
        var first = new TestEntity(1);
        var second = new TestEntity(1);

        Assert.AreEqual(first, second);
        Assert.AreEqual(first.GetHashCode(), second.GetHashCode());
    }

    [TestMethod]
    public void EntityBase_transient_entities_are_not_equal()
    {
        var first = new TestEntity();
        var second = new TestEntity();

        Assert.AreNotEqual(first, second);
    }

    private sealed class TestEntity : EntityBase<int>
    {
        public TestEntity()
        {
        }

        public TestEntity(int id) : base(id)
        {
        }
    }
}
