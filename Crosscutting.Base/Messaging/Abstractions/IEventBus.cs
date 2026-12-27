namespace Crosscutting.Application.Messaging;

public interface IEventBus
{
    Task PublishAsync(IEvent @event, CancellationToken ct = default);

    Task PublishAsync(IEnumerable<IEvent> events, CancellationToken ct = default);
}
