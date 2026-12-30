using System.Text.Json;
using Crosscutting.Domain.Primitives;

namespace Crosscutting.Tests;

[TestClass]
public sealed class StronglyTypedIdTests
{
    [TestMethod]
    public void StronglyTypedId_uses_value_based_equality()
    {
        var value = Guid.NewGuid();
        var first = new OrderId(value);
        var second = new OrderId(value);

        Assert.AreEqual(first, second);
        Assert.IsTrue(first == second);
        Assert.AreEqual(first.GetHashCode(), second.GetHashCode());
    }

    [TestMethod]
    public void StronglyTypedId_differs_by_value_and_runtime_type()
    {
        var value = Guid.NewGuid();
        var orderId = new OrderId(value);
        var otherOrderId = new OrderId(Guid.NewGuid());
        var customerId = new CustomerId(value);

        Assert.AreNotEqual(orderId, otherOrderId);
        Assert.IsFalse(orderId.Equals(customerId));
        Assert.IsTrue(orderId != customerId);
        Assert.IsTrue(orderId != otherOrderId);
    }

    [TestMethod]
    public void StronglyTypedId_supports_ordering()
    {
        var lower = new NumberId(1);
        var higher = new NumberId(2);

        Assert.IsTrue(lower < higher);
        Assert.IsTrue(higher > lower);
        Assert.IsTrue(lower <= higher);
        Assert.IsTrue(higher >= lower);
        Assert.AreEqual(-1, lower.CompareTo(higher));
        Assert.AreEqual(1, higher.CompareTo(lower));
        Assert.AreEqual(-1, ((IComparable)lower).CompareTo(higher));
    }

    [TestMethod]
    public void StronglyTypedId_does_not_compare_different_id_types()
    {
        var orderId = new OrderId(Guid.NewGuid());
        var customerId = new CustomerId(Guid.NewGuid());

        Assert.ThrowsExactly<ArgumentException>(() => orderId.CompareTo(customerId));
    }

    [TestMethod]
    public void StronglyTypedId_supports_explicit_conversion_and_string_representation()
    {
        var raw = Guid.NewGuid();
        var id = new OrderId(raw);

        Guid converted = (Guid)id;

        Assert.AreEqual(raw, id.Value);
        Assert.AreEqual(raw, converted);
        Assert.AreEqual(raw.ToString(), id.ToString());
    }

    [TestMethod]
    public void StronglyTypedId_rejects_null_reference_value()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new CodeId(null!));
    }

    [TestMethod]
    public void StronglyTypedId_round_trips_guid_json()
    {
        var id = new OrderId(Guid.NewGuid());

        var json = JsonSerializer.Serialize(id);
        var restored = JsonSerializer.Deserialize<OrderId>(json);

        Assert.AreEqual(id, restored);
    }

    [TestMethod]
    public void StronglyTypedId_round_trips_int_json()
    {
        var id = new NumberId(42);

        var json = JsonSerializer.Serialize(id);
        var restored = JsonSerializer.Deserialize<NumberId>(json);

        Assert.AreEqual(id, restored);
    }

    [TestMethod]
    public void StronglyTypedId_round_trips_long_json()
    {
        var id = new LongId(9_000_000_000L);

        var json = JsonSerializer.Serialize(id);
        var restored = JsonSerializer.Deserialize<LongId>(json);

        Assert.AreEqual(id, restored);
    }

    [TestMethod]
    public void StronglyTypedId_round_trips_string_json()
    {
        var id = new CodeId("order-001");

        var json = JsonSerializer.Serialize(id);
        var restored = JsonSerializer.Deserialize<CodeId>(json);

        Assert.AreEqual(id, restored);
    }

    private sealed class OrderId(Guid value) : StronglyTypedId<Guid>(value);

    private sealed class CustomerId(Guid value) : StronglyTypedId<Guid>(value);

    private sealed class NumberId(int value) : StronglyTypedId<int>(value);

    private sealed class LongId(long value) : StronglyTypedId<long>(value);

    private sealed class CodeId(string value) : StronglyTypedId<string>(value);
}
