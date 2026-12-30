namespace Crosscutting.Application.Messaging.Abstractions;

/// <summary>
/// Publishes application events to their handlers.
/// </summary>
public interface IEventBus
{
    /// <summary>Publishes one application event.</summary>
    /// <param name="event">Event instance to publish.</param>
    /// <param name="ct">Cancellation token propagated to event handlers.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="event"/> is null.</exception>
    Task PublishAsync(IEvent @event, CancellationToken ct = default);

    /// <summary>Publishes an ordered sequence of application events sequentially.</summary>
    /// <param name="events">Event sequence to publish.</param>
    /// <param name="ct">Cancellation token propagated to event handlers.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="events"/> is null.</exception>
    Task PublishAsync(IEnumerable<IEvent> events, CancellationToken ct = default);
}
