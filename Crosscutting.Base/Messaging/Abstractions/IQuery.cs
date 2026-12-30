namespace Crosscutting.Application.Messaging.Abstractions;

/// <summary>
/// Identifies a read-only query that, when dispatched, produces a result of type <typeparamref name="TResult"/>.
/// </summary>
/// <typeparam name="TResult">Type returned after successfully handling the query.</typeparam>
public interface IQuery<out TResult>;
