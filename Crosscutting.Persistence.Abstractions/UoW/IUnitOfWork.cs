using Crosscutting.Persistence.Abstractions.Repositories;

namespace Crosscutting.Persistence.Abstractions.UoW;

public interface IUnitOfWork : IDisposable
{
    Task CompleteAsync(CancellationToken cancellationToken = default);
    /// <summary>
    /// Reloads tracked Modified/Deleted entities from the database and detaches Added entities.
    /// </summary>
    void Rollback();

    /// <summary>
    /// Reloads tracked Modified/Deleted entities asynchronously and detaches Added entities.
    /// </summary>
    Task RollbackAsync(CancellationToken cancellationToken = default);

    IRepository<TEntity> GetRepository<TEntity>() where TEntity : class, new();
}
