using Crosscutting.Application.Messaging.Abstractions;
using MediatR;

namespace Crosscutting.Application.Messaging.MediatR;

internal sealed class MediatREventBus(IPublisher publisher) : IEventBus
{
    public Task PublishAsync(IEvent @event, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(@event);

        if (@event is not INotification notification)
            throw new InvalidOperationException(
                $"Event '{@event.GetType().FullName}' must implement MediatR.INotification while MediatR is the internal messaging engine.");

        return publisher.Publish(notification, ct);
    }

    public async Task PublishAsync(IEnumerable<IEvent> events, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(events);

        foreach (var @event in events)
            await PublishAsync(@event, ct).ConfigureAwait(false);
    }
}
