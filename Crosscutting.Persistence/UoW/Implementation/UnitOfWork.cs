using Crosscutting.Persistence.Abstractions.Repositories;
using Crosscutting.Persistence.Abstractions.UoW;
using Crosscutting.Persistence.Repositories.Implementation;
using Microsoft.EntityFrameworkCore;

namespace Crosscutting.Persistence.UoW.Implementation;

public class UnitOfWork<TContext>(TContext context) : IUnitOfWork, IDisposable
    where TContext : DbContext
{
    private bool disposed = false;
    private readonly Dictionary<Type, object> repositories = [];

    public async Task CompleteAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        await context.SaveChangesAsync(cancellationToken);
    }


    protected virtual void Dispose(bool disposing)
    {
        if (disposed)
            return;

        if (disposing)
            repositories.Clear();

        disposed = true;
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    public IRepository<TEntity> GetRepository<TEntity>() where TEntity : class, new()
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        if (repositories.TryGetValue(typeof(TEntity), out var cachedRepository))
            return (IRepository<TEntity>)cachedRepository;

        var repository = new Repository<TEntity, TContext>(context);
        repositories.Add(typeof(TEntity), repository);
        return repository;
    }

    public void Rollback()
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        foreach (var entry in context.ChangeTracker.Entries().ToArray())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.State = EntityState.Detached;
                    break;
                case EntityState.Modified:
                case EntityState.Deleted:
                    entry.Reload();
                    break;
            }
        }
    }

    public async Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        foreach (var entry in context.ChangeTracker.Entries().ToArray())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.State = EntityState.Detached;
                    break;
                case EntityState.Modified:
                case EntityState.Deleted:
                    await entry.ReloadAsync(cancellationToken).ConfigureAwait(false);
                    break;
            }
        }
    }
}
