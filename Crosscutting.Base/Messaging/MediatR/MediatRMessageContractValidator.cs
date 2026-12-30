using System.Reflection;
using Crosscutting.Application.Messaging.Abstractions;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Crosscutting.Application.Messaging.MediatR;

internal sealed class MediatRMessageContractValidator(
    Assembly configurationAssembly,
    IServiceProvider serviceProvider) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(configurationAssembly);

        foreach (var type in configurationAssembly.DefinedTypes
                     .Where(t => t is { IsAbstract: false, IsInterface: false, IsGenericTypeDefinition: false }))
        {
            ValidateCommandsAndQueries(type);
            ValidateEvents(type);
        }

        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    private void ValidateCommandsAndQueries(TypeInfo type)
    {
        foreach (var applicationInterface in type.ImplementedInterfaces
                     .Where(i => i.IsGenericType &&
                                 (i.GetGenericTypeDefinition() == typeof(ICommand<>) ||
                                  i.GetGenericTypeDefinition() == typeof(IQuery<>))))
        {
            var resultType = applicationInterface.GenericTypeArguments[0];

            var requestInterface = typeof(IRequest<>).MakeGenericType(resultType);
            if (!requestInterface.IsAssignableFrom(type))
            {
                throw new InvalidOperationException(
                    $"Message '{type.FullName}' implements {applicationInterface.Name}<{resultType.Name}> but must also implement MediatR.IRequest<{resultType.Name}>.");
            }

            var handlerInterface = typeof(IRequestHandler<,>).MakeGenericType(type, resultType);
            var handlers = serviceProvider.GetServices(handlerInterface).Count();

            if (handlers != 1)
            {
                throw new InvalidOperationException(
                    $"Message '{type.FullName}' must have exactly one MediatR.IRequestHandler<{type.Name}, {resultType.Name}> registration; found {handlers}.");
            }
        }
    }

    private void ValidateEvents(TypeInfo type)
    {
        if (!typeof(IEvent).IsAssignableFrom(type))
            return;

        if (!typeof(INotification).IsAssignableFrom(type))
        {
            throw new InvalidOperationException(
                $"Event '{type.FullName}' must implement MediatR.INotification.");
        }

        var handlerInterface = typeof(INotificationHandler<>).MakeGenericType(type);
        var handlers = serviceProvider.GetServices(handlerInterface).Count();

        if (handlers == 0)
        {
            throw new InvalidOperationException(
                $"Event '{type.FullName}' must have at least one MediatR.INotificationHandler<{type.Name}> registration.");
        }
    }
}
