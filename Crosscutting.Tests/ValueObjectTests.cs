using Crosscutting.Domain.Primitives;

namespace Crosscutting.Tests;

[TestClass]
public sealed class ValueObjectTests
{
    [TestMethod]
    public void ValueObject_uses_component_based_equality()
    {
        var first = new Money(10m, "EUR");
        var second = new Money(10m, "EUR");

        Assert.AreEqual(first, second);
        Assert.IsTrue(first == second);
        Assert.AreEqual(first.GetHashCode(), second.GetHashCode());
    }

    [TestMethod]
    public void ValueObject_detects_different_components_or_order()
    {
        var first = new Money(10m, "EUR");
        var second = new Money(10m, "USD");
        var orderedFirst = new OrderedPair("a", "b");
        var orderedSecond = new OrderedPair("b", "a");

        Assert.AreNotEqual(first, second);
        Assert.AreNotEqual(orderedFirst, orderedSecond);
        Assert.IsTrue(first != second);
        Assert.IsTrue(orderedFirst != orderedSecond);
    }

    [TestMethod]
    public void ValueObject_differs_between_derived_types_with_same_components()
    {
        var money = new Money(10m, "EUR");
        var otherMoney = new OtherMoney(10m, "EUR");

        Assert.IsFalse(money.Equals(otherMoney));
        Assert.IsTrue(money != otherMoney);
    }

    [TestMethod]
    public void ValueObject_handles_null_comparisons()
    {
        var money = new Money(10m, "EUR");

        Assert.IsFalse(money.Equals(null));
        Assert.IsTrue(money != null);
        Assert.IsFalse(money == null);
    }

    private sealed class Money : ValueObject
    {
        public Money(decimal amount, string currency)
        {
            Amount = amount;
            Currency = currency;
        }

        public decimal Amount { get; }

        public string Currency { get; }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Amount;
            yield return Currency;
        }
    }

    private sealed class OtherMoney : ValueObject
    {
        public OtherMoney(decimal amount, string currency)
        {
            Amount = amount;
            Currency = currency;
        }

        public decimal Amount { get; }

        public string Currency { get; }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return Amount;
            yield return Currency;
        }
    }

    private sealed class OrderedPair : ValueObject
    {
        public OrderedPair(string first, string second)
        {
            First = first;
            Second = second;
        }

        public string First { get; }

        public string Second { get; }

        protected override IEnumerable<object?> GetEqualityComponents()
        {
            yield return First;
            yield return Second;
        }
    }
}
