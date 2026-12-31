using Crosscutting.Persistence.Abstractions.Repositories;
using Crosscutting.Persistence.Abstractions.UoW;
using Crosscutting.Persistence.Repositories.Implementation;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage;

namespace Crosscutting.Persistence.UoW.Implementation;

public class UnitOfWork<TContext>(TContext context) : IUnitOfWork<TContext>, ITransactionalUnitOfWork<TContext>, IDisposable
    where TContext : DbContext
{
    private bool disposed = false;
    private readonly Dictionary<Type, object> repositories = [];
    private IDbContextTransaction? currentTransaction;

    public async Task CompleteAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(disposed, this);

        if (currentTransaction is not null)
        {
            return new NestedUnitOfWorkTransaction();
        }

        var transaction = await context.Database
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);
        currentTransaction = transaction;

        return new UnitOfWorkTransaction(this, transaction);
    }

    private void ClearTransaction(IDbContextTransaction transaction)
    {
        if (ReferenceEquals(currentTransaction, transaction))
        {
            currentTransaction = null;
        }
    }

    protected virtual void Dispose(bool disposing)
    {
        if (disposed)
            return;

        if (disposing)
        {
            currentTransaction?.Dispose();
            currentTransaction = null;
            repositories.Clear();
        }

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

    private sealed class UnitOfWorkTransaction(UnitOfWork<TContext> owner, IDbContextTransaction transaction) : IUnitOfWorkTransaction
    {
        private bool completed;
        private bool disposed;

        public async Task CommitAsync(CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(disposed, this);

            if (completed)
            {
                return;
            }

            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            completed = true;
            owner.ClearTransaction(transaction);
        }

        public async Task RollbackAsync(CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(disposed, this);

            if (completed)
            {
                return;
            }

            await transaction.RollbackAsync(cancellationToken).ConfigureAwait(false);
            completed = true;
            owner.ClearTransaction(transaction);
        }

        public async ValueTask DisposeAsync()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            await transaction.DisposeAsync().ConfigureAwait(false);
            owner.ClearTransaction(transaction);
        }
    }

    private sealed class NestedUnitOfWorkTransaction : IUnitOfWorkTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public Task RollbackAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
