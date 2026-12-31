using Crosscutting.Cache.Keys;

namespace Crosscutting.Tests;

[TestClass]
public sealed class CacheKeyTests
{
    [TestMethod]
    public void Create_scopes_keys_by_tenant_or_global()
    {
        var tenantKey = CacheKeys.Create("products", "42", "by-id", "7");
        var globalKey = CacheKeys.Create("products", null, "by-id", "7");

        Assert.AreEqual("products:tenant:42:by-id:7", tenantKey);
        Assert.AreEqual("products:global:by-id:7", globalKey);
    }

    [TestMethod]
    public void Builder_applies_tenant_scope_and_segments()
    {
        var key = new CacheKeyBuilder("  catalog  ")
            .ForTenant("acme")
            .Add("category")
            .AddRange(["books", "list"])
            .Build();

        Assert.AreEqual("catalog:tenant:acme:category:books:list", key);
        Assert.AreEqual("catalog:global", new CacheKeyBuilder("catalog").ForTenant(null).Build());
    }

    [TestMethod]
    public void CreateTag_scopes_tags_by_tenant_or_global()
    {
        Assert.AreEqual("catalog:tenant:42", CacheKeys.CreateTag("catalog", "42"));
        Assert.AreEqual("catalog:global", CacheKeys.CreateTag("catalog", null));
    }

    [TestMethod]
    public void Builder_rejects_invalid_segments_and_duplicate_tenant_scope()
    {
        Assert.ThrowsExactly<ArgumentNullException>(() => new CacheKeyBuilder(null!));
        Assert.ThrowsExactly<ArgumentException>(() => new CacheKeyBuilder("  "));
        Assert.ThrowsExactly<ArgumentException>(() => new CacheKeyBuilder("catalog").Add("bad:segment"));
        Assert.ThrowsExactly<ArgumentException>(() => new CacheKeyBuilder("catalog").ForTenant("  "));
        Assert.ThrowsExactly<ArgumentNullException>(() => new CacheKeyBuilder("catalog").AddRange(null!));

        var builder = new CacheKeyBuilder("catalog").ForTenant("42");
        Assert.ThrowsExactly<InvalidOperationException>(() => builder.ForTenant("43"));
    }
}
