using Crosscutting.Persistence.Abstractions.UoW;
using Crosscutting.Persistence.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Crosscutting.Tests;

[TestClass]
public sealed class PersistenceTests
{
    [TestMethod]
    public async Task RollbackReloads_modified_and_detaches_added_entities()
    {
        var services = new ServiceCollection();
        services.AddDbContext<PTestContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.ConfigurePersistenceLayer<PTestContext>();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var context = scope.ServiceProvider.GetRequiredService<PTestContext>();
        await context.Database.EnsureCreatedAsync();

        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var repo = uow.GetRepository<PTestProduct>();
        repo.Add(new PTestProduct { Id = 1, Name = "Original" });
        await uow.CompleteAsync();

        var entity = await context.Products.FindAsync(1);
        entity!.Name = "Modified";
        await uow.RollbackAsync();

        Assert.AreEqual("Original", entity.Name);

        var added = new PTestProduct { Id = 2, Name = "Pending" };
        repo.Add(added);
        await uow.RollbackAsync();

        Assert.AreEqual(EntityState.Detached, context.Entry(added).State);
    }

    [TestMethod]
    public async Task UnitOfWork_Dispose_does_not_dispose_injected_context()
    {
        var services = new ServiceCollection();
        services.AddDbContext<PTestContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.ConfigurePersistenceLayer<PTestContext>();
        await using var provider = services.BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();

        var context = scope.ServiceProvider.GetRequiredService<PTestContext>();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        uow.Dispose();

        Assert.IsNotNull(context.Database.ProviderName);
        await context.Database.CanConnectAsync();
    }

    [TestMethod]
    public void SQL_api_has_only_FormattableString_overload()
    {
        var repositoryType = typeof(Crosscutting.Persistence.Abstractions.Repositories.IRepository<>);
        var sqlMethods = repositoryType.GetMethods()
            .Where(m => m.Name == "GetSQLQueryResult" && m.IsGenericMethodDefinition)
            .ToArray();

        Assert.HasCount(1, sqlMethods);
        Assert.AreEqual(typeof(System.FormattableString), sqlMethods[0].GetParameters()[0].ParameterType);
    }
}

public sealed class PTestContext(DbContextOptions<PTestContext> options) : DbContext(options)
{
    public DbSet<PTestProduct> Products => Set<PTestProduct>();
}

public sealed class PTestProduct
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
