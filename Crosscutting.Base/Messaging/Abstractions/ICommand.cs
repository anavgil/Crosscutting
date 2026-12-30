namespace Crosscutting.Application.Messaging.Abstractions;

/// <summary>
/// Identifies a command that, when dispatched, produces a result of type <typeparamref name="TResult"/>.
/// </summary>
/// <typeparam name="TResult">Type returned after successfully handling the command.</typeparam>
public interface ICommand<out TResult>;
