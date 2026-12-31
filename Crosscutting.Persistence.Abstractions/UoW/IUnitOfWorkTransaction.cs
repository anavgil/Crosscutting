namespace Crosscutting.Persistence.Abstractions.UoW;

/// <summary>
/// Represents an explicit persistence transaction opened by <see cref="ITransactionalUnitOfWork"/>.
/// </summary>
public interface IUnitOfWorkTransaction : IAsyncDisposable
{
    Task CommitAsync(CancellationToken cancellationToken = default);

    Task RollbackAsync(CancellationToken cancellationToken = default);
}
