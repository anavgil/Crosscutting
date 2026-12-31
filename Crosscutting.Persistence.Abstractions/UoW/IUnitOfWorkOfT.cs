namespace Crosscutting.Persistence.Abstractions.UoW;

/// <summary>
/// Unit of work bound to a specific <typeparamref name="TContext"/>.
/// Use when an application configures more than one DbContext.
/// </summary>
public interface IUnitOfWork<TContext> : IUnitOfWork where TContext : class
{
}
