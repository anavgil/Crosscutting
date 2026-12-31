using Crosscutting.Application.Messaging;
using Crosscutting.Persistence.Abstractions.UoW;
using MediatR;

namespace Crosscutting.Application.Behaviours;

/// <summary>
/// Runs handlers for <see cref="ITransactionalRequest"/> inside an explicit transaction:
/// begins the transaction, invokes the handler, calls <see cref="IUnitOfWork.CompleteAsync"/>,
/// commits, and rolls back on exceptions or cancellation.
/// </summary>
public sealed class TransactionalPipelineBehavior<TRequest, TResponse>(
    ITransactionalUnitOfWork? unitOfWork = null)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : class
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        if (request is not ITransactionalRequest)
        {
            return await next(cancellationToken).ConfigureAwait(false);
        }

        if (unitOfWork is null)
        {
            throw new InvalidOperationException(
                "ITransactionalRequest requires an ITransactionalUnitOfWork registration. Call ConfigurePersistenceLayer<TContext>() or register an ITransactionalUnitOfWork implementation.");
        }

        await using var transaction = await unitOfWork
            .BeginTransactionAsync(cancellationToken)
            .ConfigureAwait(false);

        try
        {
            var response = await next(cancellationToken).ConfigureAwait(false);
            await unitOfWork.CompleteAsync(cancellationToken).ConfigureAwait(false);
            await transaction.CommitAsync(cancellationToken).ConfigureAwait(false);
            return response;
        }
        catch
        {
            await TryRollbackAsync(unitOfWork, transaction).ConfigureAwait(false);
            throw;
        }
    }

    private static async Task TryRollbackAsync(
        ITransactionalUnitOfWork unitOfWork,
        IUnitOfWorkTransaction transaction)
    {
        try
        {
            await transaction.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch
        {
            // Preserve the original failure; disposal still releases the transaction.
        }

        try
        {
            await unitOfWork.RollbackAsync(CancellationToken.None).ConfigureAwait(false);
        }
        catch
        {
            // Preserve the original failure.
        }
    }
}
