using Crosscutting.Application.Messaging.Abstractions;
using MediatR;

namespace Crosscutting.Application.Messaging.MediatR;

internal sealed class MediatRCommandBus(IMediator mediator) : ICommandBus
{
    public Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command is not IRequest<TResult> request)
            throw new InvalidOperationException(
                $"Command '{command.GetType().FullName}' must implement MediatR.IRequest<{typeof(TResult).Name}> while MediatR is the internal messaging engine.");

        return mediator.Send(request, ct);
    }
}
