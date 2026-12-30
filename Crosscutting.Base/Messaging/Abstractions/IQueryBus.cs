namespace Crosscutting.Application.Messaging.Abstractions;

/// <summary>
/// Dispatches read-only application queries to their handlers.
/// </summary>
public interface IQueryBus
{
    /// <summary>
    /// Dispatches a query and returns the handler result.
    /// </summary>
    /// <typeparam name="TResult">Type returned by the handler.</typeparam>
    /// <param name="query">Query instance to dispatch.</param>
    /// <param name="ct">Cancellation token propagated to the handler and pipeline.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="query"/> is null.</exception>
    Task<TResult> SendAsync<TResult>(IQuery<TResult> query, CancellationToken ct = default);
}
