using Crosscutting.Persistence.Abstractions.Auditing;
using Crosscutting.Persistence.Abstractions.UoW;
using Crosscutting.Persistence.DependencyInjection;
using Crosscutting.Persistence.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Crosscutting.Tests;

[TestClass]
public sealed class AuditSoftDeleteTests
{
    [TestMethod]
    public async Task Added_entity_gets_created_audit_fields()
    {
        var timeProvider = new MutableTimeProvider(new DateTimeOffset(2026, 12, 31, 10, 0, 0, TimeSpan.Zero));
        await using var provider = BuildProvider("alice", timeProvider);
        await using var scope = provider.CreateAsyncScope();

        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var repository = uow.GetRepository<PTestAuditEntity>();
        var entity = new PTestAuditEntity { Id = 1, Name = "Initial" };

        repository.Add(entity);
        await uow.CompleteAsync();

        Assert.AreEqual(timeProvider.Now, entity.CreatedAt);
        Assert.AreEqual("alice", entity.CreatedBy);
        Assert.IsNull(entity.UpdatedAt);
        Assert.IsNull(entity.UpdatedBy);
    }

    [TestMethod]
    public async Task Modified_entity_gets_updated_audit_fields_without_overwriting_created_fields()
    {
        var timeProvider = new MutableTimeProvider(new DateTimeOffset(2026, 12, 31, 10, 0, 0, TimeSpan.Zero));
        await using var provider = BuildProvider("alice", timeProvider);
        await using var scope = provider.CreateAsyncScope();

        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var repository = uow.GetRepository<PTestAuditEntity>();
        var entity = new PTestAuditEntity { Id = 1, Name = "Initial" };
        repository.Add(entity);
        await uow.CompleteAsync();

        var createdAt = entity.CreatedAt;
        timeProvider.Now = timeProvider.Now.AddMinutes(5);
        entity.Name = "Updated";
        await uow.CompleteAsync();

        Assert.AreEqual(createdAt, entity.CreatedAt);
        Assert.AreEqual(timeProvider.Now, entity.UpdatedAt);
        Assert.AreEqual("alice", entity.UpdatedBy);
    }

    [TestMethod]
    public async Task Delete_is_converted_to_soft_delete_and_hidden_by_query_filter()
    {
        var timeProvider = new MutableTimeProvider(new DateTimeOffset(2026, 12, 31, 10, 0, 0, TimeSpan.Zero));
        await using var provider = BuildProvider("alice", timeProvider);
        await using var scope = provider.CreateAsyncScope();

        var context = scope.ServiceProvider.GetRequiredService<PTestAuditContext>();
        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var repository = uow.GetRepository<PTestAuditEntity>();
        var entity = new PTestAuditEntity { Id = 1, Name = "ToDelete" };
        repository.Add(entity);
        await uow.CompleteAsync();

        timeProvider.Now = timeProvider.Now.AddMinutes(1);
        repository.Delete(entity);
        await uow.CompleteAsync();

        Assert.IsTrue(entity.IsDeleted);
        Assert.AreEqual(timeProvider.Now, entity.DeletedAt);
        Assert.AreEqual("alice", entity.DeletedBy);
        Assert.AreEqual(timeProvider.Now, entity.UpdatedAt);
        Assert.AreEqual("alice", entity.UpdatedBy);

        Assert.AreEqual(0, await context.Entities.CountAsync());
        var ignored = await context.Entities.IgnoreQueryFilters().SingleAsync();
        Assert.AreEqual(1, ignored.Id);
        Assert.IsTrue(ignored.IsDeleted);
    }

    [TestMethod]
    public async Task Null_current_user_provider_stamps_audit_fields_without_user()
    {
        var timeProvider = new MutableTimeProvider(new DateTimeOffset(2026, 12, 31, 10, 0, 0, TimeSpan.Zero));
        await using var provider = BuildProvider(userId: null, timeProvider);
        await using var scope = provider.CreateAsyncScope();

        var uow = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var repository = uow.GetRepository<PTestAuditEntity>();
        var entity = new PTestAuditEntity { Id = 1, Name = "NoUser" };

        repository.Add(entity);
        await uow.CompleteAsync();

        Assert.AreEqual(timeProvider.Now, entity.CreatedAt);
        Assert.IsNull(entity.CreatedBy);
    }

    private static ServiceProvider BuildProvider(string? userId, TimeProvider timeProvider)
    {
        var services = new ServiceCollection();
        services.AddDbContext<PTestAuditContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.AddSingleton<ICurrentUserProvider>(new FixedCurrentUserProvider(userId));
        services.AddSingleton(timeProvider);
        services.ConfigurePersistenceLayer<PTestAuditContext>();

        return services.BuildServiceProvider();
    }

    private sealed class FixedCurrentUserProvider(string? userId) : ICurrentUserProvider
    {
        public string? UserId => userId;
    }

    private sealed class MutableTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}

public sealed class PTestAuditEntity : IAuditableEntity, ISoftDeletable
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public DateTimeOffset CreatedAt { get; set; }
    public string? CreatedBy { get; set; }
    public DateTimeOffset? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }
    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }
}

public sealed class PTestAuditContext(DbContextOptions<PTestAuditContext> options) : DbContext(options)
{
    public DbSet<PTestAuditEntity> Entities => Set<PTestAuditEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PTestAuditEntity>().HasKey(entity => entity.Id);
        modelBuilder.ApplySoftDeleteQueryFilters();
    }
}
