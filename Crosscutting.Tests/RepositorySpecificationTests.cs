using System.Linq.Expressions;
using Crosscutting.Persistence.Abstractions.Repositories;
using Crosscutting.Persistence.Abstractions.Specifications;
using Crosscutting.Persistence.Abstractions.UoW;
using Crosscutting.Persistence.DependencyInjection;
using Crosscutting.Persistence.Specifications;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Crosscutting.Tests;

[TestClass]
public sealed class RepositorySpecificationTests
{
    [TestMethod]
    public async Task Repository_extensions_support_exists_any_count_and_get_by_id()
    {
        await using var provider = BuildProvider();
        await using var scope = provider.CreateAsyncScope();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var repository = uow.GetRepository<PTestSpecEntity>();
        await SeedAsync(uow, repository);

        Assert.IsTrue(await repository.ExistsAsync(entity => entity.Name == "Apple"));
        Assert.IsFalse(await repository.ExistsAsync(entity => entity.Name == "Cherry"));
        Assert.IsTrue(await repository.AnyAsync(entity => entity.Price > 2));
        Assert.IsFalse(await repository.AnyAsync(entity => entity.Price > 100));
        Assert.AreEqual(3, await repository.CountAsync());
        Assert.AreEqual(2, await repository.CountAsync(entity => entity.Price > 2));

        var apple = await repository.GetByIdAsync(1);
        var missing = await repository.GetByIdAsync(99);

        Assert.IsNotNull(apple);
        Assert.AreEqual("Apple", apple.Name);
        Assert.IsNull(missing);
    }

    [TestMethod]
    public async Task Repository_range_helpers_add_and_remove_entities()
    {
        await using var provider = BuildProvider();
        await using var scope = provider.CreateAsyncScope();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var repository = uow.GetRepository<PTestSpecEntity>();
        await SeedAsync(uow, repository);

        var context = scope.ServiceProvider.GetRequiredService<RepositorySpecContext>();
        context.ChangeTracker.Clear();
        var entities = await repository.GetAsync();
        repository.RemoveRange([entities.First(entity => entity.Id == 1), entities.First(entity => entity.Id == 3)]);
        await uow.CompleteAsync();

        Assert.AreEqual(1, await repository.CountAsync());
        var remaining = await repository.GetByIdAsync(2);
        Assert.IsNotNull(remaining);
        Assert.AreEqual("Apricot", remaining.Name);
    }

    [TestMethod]
    public async Task Specifications_compose_with_and_or_not()
    {
        await using var provider = BuildProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<RepositorySpecContext>();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var repository = uow.GetRepository<PTestSpecEntity>();
        await SeedAsync(uow, repository);

        var andSpec = new NameStartsWithSpec("A").And(new PriceAboveSpec(2));
        var orSpec = new NameStartsWithSpec("B").Or(new PriceAboveSpec(2));
        var notSpec = new NameStartsWithSpec("A").Not();

        CollectionAssert.AreEqual(
            new[] { 2 },
            Query(context, andSpec).Select(entity => entity.Id).ToArray());
        CollectionAssert.AreEqual(
            new[] { 2, 3 },
            Query(context, orSpec).Select(entity => entity.Id).ToArray());
        CollectionAssert.AreEqual(
            new[] { 3 },
            Query(context, notSpec).Select(entity => entity.Id).ToArray());
    }

    [TestMethod]
    public async Task Specification_composition_merges_includes_and_preserves_paging()
    {
        await using var provider = BuildProvider();
        await using var scope = provider.CreateAsyncScope();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var repository = uow.GetRepository<PTestSpecEntity>();
        await SeedAsync(uow, repository);

        var left = new IncludeNameSpec();
        var right = new IncludePriceSpec();
        var combined = left.And(right);

        Assert.AreEqual(2, combined.Includes.Count);

        var pagingSpec = new PagingSpec();
        pagingSpec.SetPaging(1, 1);

        var combinedWithPaging = combined.And(pagingSpec);

        Assert.IsTrue(combinedWithPaging.IsPagingEnabled);
        Assert.AreEqual(1, combinedWithPaging.Skip);
        Assert.AreEqual(1, combinedWithPaging.Take);
    }

    [TestMethod]
    public async Task Specification_builder_applies_then_by_clauses()
    {
        await using var provider = BuildProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<RepositorySpecContext>();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var repository = uow.GetRepository<PTestSpecEntity>();
        await SeedOrderDataAsync(uow, repository);

        var ascending = Query(context, new OrderedByPriceThenNameSpec(descending: false));
        var descending = Query(context, new OrderedByPriceThenNameSpec(descending: true));

        CollectionAssert.AreEqual(new[] { 2, 1, 3 }, ascending.Select(entity => entity.Id).ToArray());
        CollectionAssert.AreEqual(new[] { 1, 2, 3 }, descending.Select(entity => entity.Id).ToArray());
    }

    [TestMethod]
    public async Task Specification_apply_paging_rejects_invalid_values_and_builder_rejects_invalid_paging_contracts()
    {
        await using var provider = BuildProvider();
        await using var scope = provider.CreateAsyncScope();
        var context = scope.ServiceProvider.GetRequiredService<RepositorySpecContext>();

        var pagingSpec = new PagingSpec();

        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => pagingSpec.SetPaging(-1, 10));
        Assert.ThrowsExactly<ArgumentOutOfRangeException>(() => pagingSpec.SetPaging(0, 0));
        Assert.ThrowsExactly<InvalidOperationException>(() =>
            SpecificationBuilder<PTestSpecEntity>.GetQuery(context.Entities, new InvalidPagingSpec()));
        Assert.ThrowsExactly<ArgumentNullException>(() =>
            SpecificationBuilder<PTestSpecEntity>.GetQuery(null!, pagingSpec));
    }

    [TestMethod]
    public void Specification_not_requires_criteria()
    {
        Assert.ThrowsExactly<InvalidOperationException>(() => new NoCriteriaSpec().Not());
    }

    private static async Task SeedAsync(IUnitOfWork uow, IRepository<PTestSpecEntity> repository)
    {
        repository.AddRange(
        [
            new PTestSpecEntity { Id = 1, Name = "Apple", Price = 1.5m },
            new PTestSpecEntity { Id = 2, Name = "Apricot", Price = 2.5m },
            new PTestSpecEntity { Id = 3, Name = "Banana", Price = 3.5m }
        ]);
        await uow.CompleteAsync();
    }

    private static async Task SeedOrderDataAsync(IUnitOfWork uow, IRepository<PTestSpecEntity> repository)
    {
        repository.AddRange(
        [
            new PTestSpecEntity { Id = 1, Name = "B", Price = 1m },
            new PTestSpecEntity { Id = 2, Name = "A", Price = 1m },
            new PTestSpecEntity { Id = 3, Name = "C", Price = 2m }
        ]);
        await uow.CompleteAsync();
    }

    private static List<PTestSpecEntity> Query(RepositorySpecContext context, ISpecification<PTestSpecEntity> specification)
        => SpecificationBuilder<PTestSpecEntity>.GetQuery(context.Entities, specification).ToList();

    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddDbContext<RepositorySpecContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.ConfigurePersistenceLayer<RepositorySpecContext>();
        return services.BuildServiceProvider();
    }

    private sealed class NameStartsWithSpec : Specification<PTestSpecEntity>
    {
        public NameStartsWithSpec(string prefix) : base(entity => entity.Name.StartsWith(prefix))
        {
        }
    }

    private sealed class PriceAboveSpec : Specification<PTestSpecEntity>
    {
        public PriceAboveSpec(decimal price) : base(entity => entity.Price > price)
        {
        }
    }

    private sealed class IncludeNameSpec : Specification<PTestSpecEntity>
    {
        public IncludeNameSpec() : base(entity => entity.Id > 0)
        {
            AddInclude(entity => entity.Name);
        }
    }

    private sealed class IncludePriceSpec : Specification<PTestSpecEntity>
    {
        public IncludePriceSpec() : base(entity => entity.Price > 0)
        {
            AddInclude(entity => entity.Price);
        }
    }

    private sealed class OrderedByPriceThenNameSpec : Specification<PTestSpecEntity>
    {
        public OrderedByPriceThenNameSpec(bool descending)
        {
            AddOrderBy(entity => entity.Price);

            if (descending)
            {
                AddThenByDescending(entity => entity.Name);
            }
            else
            {
                AddThenBy(entity => entity.Name);
            }
        }
    }

    private sealed class PagingSpec : Specification<PTestSpecEntity>
    {
        public PagingSpec()
        {
            AddOrderBy(entity => entity.Id);
        }

        public void SetPaging(int skip, int take) => ApplyPaging(skip, take);
    }

    private sealed class NoCriteriaSpec : Specification<PTestSpecEntity>
    {
    }

    private sealed class InvalidPagingSpec : ISpecification<PTestSpecEntity>
    {
        public Expression<Func<PTestSpecEntity, bool>>? Criteria => null;
        public List<Expression<Func<PTestSpecEntity, object>>> Includes { get; } = [];
        public List<string> IncludeStrings { get; } = [];
        public Expression<Func<PTestSpecEntity, object>>? OrderBy => null;
        public Expression<Func<PTestSpecEntity, object>>? OrderByDescending => null;
        public Expression<Func<PTestSpecEntity, object>>? GroupBy => null;
        public int Take => 0;
        public int Skip => -1;
        public bool IsPagingEnabled => true;
    }
}

public sealed class PTestSpecEntity : IEntity<int>
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public decimal Price { get; set; }
}

public sealed class RepositorySpecContext(DbContextOptions<RepositorySpecContext> options) : DbContext(options)
{
    public DbSet<PTestSpecEntity> Entities => Set<PTestSpecEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PTestSpecEntity>().HasKey(entity => entity.Id);
    }
}
