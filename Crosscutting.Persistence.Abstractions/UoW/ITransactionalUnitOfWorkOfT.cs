namespace Crosscutting.Persistence.Abstractions.UoW;

/// <summary>
/// Transactional unit of work bound to a specific <typeparamref name="TContext"/>.
/// Use when an application configures more than one DbContext.
/// </summary>
public interface ITransactionalUnitOfWork<TContext> : ITransactionalUnitOfWork where TContext : class
{
}
