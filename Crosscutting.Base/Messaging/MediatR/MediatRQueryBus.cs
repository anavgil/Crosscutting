using Crosscutting.Application.Messaging.Abstractions;
using MediatR;

namespace Crosscutting.Application.Messaging.MediatR;

internal sealed class MediatRQueryBus(IMediator mediator) : IQueryBus
{
    public Task<TResult> SendAsync<TResult>(IQuery<TResult> query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        if (query is not IRequest<TResult> request)
            throw new InvalidOperationException(
                $"Query '{query.GetType().FullName}' must implement MediatR.IRequest<{typeof(TResult).Name}> while MediatR is the internal messaging engine.");

        return mediator.Send(request, ct);
    }
}
