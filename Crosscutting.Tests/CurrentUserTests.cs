using Crosscutting.Common.Identity;

namespace Crosscutting.Tests;

[TestClass]
public sealed class CurrentUserTests
{
    [TestMethod]
    public void Anonymous_current_user_is_unauthenticated_with_no_claims()
    {
        var user = new AnonymousCurrentUser();

        Assert.IsFalse(user.IsAuthenticated);
        Assert.IsNull(user.UserId);
        Assert.IsNull(user.UserName);
        Assert.IsNull(user.TenantId);
        Assert.AreEqual(0, user.Roles.Count);
        Assert.AreEqual(0, user.Permissions.Count);
        Assert.IsFalse(user.IsInRole("admin"));
        Assert.IsFalse(user.HasPermission("orders.read"));
    }

    [TestMethod]
    public void Anonymous_current_user_rejects_empty_checks()
    {
        var user = new AnonymousCurrentUser();

        Assert.IsFalse(user.IsInRole(""));
        Assert.IsFalse(user.IsInRole("   "));
        Assert.IsFalse(user.HasPermission(""));
        Assert.IsFalse(user.HasPermission("   "));
    }
}
