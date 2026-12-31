using Crosscutting.Persistence.Abstractions.UoW;
using Crosscutting.Persistence.Configurations;
using Crosscutting.Persistence.DependencyInjection;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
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

    [TestMethod]
    public void ConfigurationEntityBase_configures_primary_key_and_append_hook()
    {
        var builder = new ModelBuilder();
        var configuration = new PTestProductConfiguration();
        var entityBuilder = builder.Entity<PTestProduct>();

        configuration.Configure(entityBuilder);

        var entityType = builder.Model.FindEntityType(typeof(PTestProduct));
        Assert.IsNotNull(entityType);
        Assert.AreEqual(nameof(PTestProduct.Id), entityType.FindPrimaryKey()!.Properties.Single().Name);
        Assert.IsTrue(configuration.AppendCalled);
    }

    [TestMethod]
    public void ConfigurePersistenceLayer_multiple_contexts_resolves_per_context_units_of_work()
    {
        var services = new ServiceCollection();
        services.AddDbContext<PTestContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddDbContext<PTestSecondContext>(o => o.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.ConfigurePersistenceLayer<PTestContext, PTestSecondContext>();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var first = scope.ServiceProvider.GetRequiredService<IUnitOfWork<PTestContext>>();
        var second = scope.ServiceProvider.GetRequiredService<IUnitOfWork<PTestSecondContext>>();
        var firstTransactional = scope.ServiceProvider.GetRequiredService<ITransactionalUnitOfWork<PTestContext>>();
        var secondTransactional = scope.ServiceProvider.GetRequiredService<ITransactionalUnitOfWork<PTestSecondContext>>();
        var defaultUnitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var defaultTransactional = scope.ServiceProvider.GetRequiredService<ITransactionalUnitOfWork>();

        Assert.AreNotSame((object)first, second);
        Assert.AreSame((object)first, firstTransactional);
        Assert.AreSame((object)second, secondTransactional);
        Assert.AreSame((object)first, defaultUnitOfWork);
        Assert.AreSame((object)firstTransactional, defaultTransactional);
    }
}

public sealed class PTestProductConfiguration : ConfigurationEntityBase<PTestProduct>
{
    public bool AppendCalled { get; private set; }

    public override void AppendConfig(EntityTypeBuilder<PTestProduct> builder)
    {
        AppendCalled = true;
        builder.Property(p => p.Name).HasMaxLength(100);
    }
}

public sealed class PTestContext(DbContextOptions<PTestContext> options) : DbContext(options)
{
    public DbSet<PTestProduct> Products => Set<PTestProduct>();
}

public sealed class PTestSecondContext(DbContextOptions<PTestSecondContext> options) : DbContext(options)
{
}

public sealed class PTestProduct
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
}
