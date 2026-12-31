namespace Crosscutting.Persistence.Abstractions.UoW;

/// <summary>
/// Unit of work that can open an explicit transaction around a handler.
/// </summary>
public interface ITransactionalUnitOfWork : IUnitOfWork
{
    /// <summary>
    /// Opens a transaction, or joins the current transaction when one is already active.
    /// </summary>
    Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default);
}
