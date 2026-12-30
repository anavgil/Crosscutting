namespace Crosscutting.Application.Messaging.Abstractions;

/// <summary>
/// Dispatches application commands to their handlers.
/// </summary>
public interface ICommandBus
{
    /// <summary>
    /// Dispatches a command and returns the handler result.
    /// </summary>
    /// <typeparam name="TResult">Type returned by the handler.</typeparam>
    /// <param name="command">Command instance to dispatch.</param>
    /// <param name="ct">Cancellation token propagated to the handler and pipeline.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="command"/> is null.</exception>
    Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken ct = default);
}
