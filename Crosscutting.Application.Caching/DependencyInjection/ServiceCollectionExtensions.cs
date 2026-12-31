using Crosscutting.Application.Behaviours;
using Crosscutting.Application.Caching.Behaviours;
using MediatR;
using Microsoft.Extensions.DependencyInjection;

namespace Crosscutting.Application.Caching.DependencyInjection;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers query caching and cache invalidation pipeline behaviors between logging and
    /// <c>TransactionalPipelineBehavior</c>. Call after <c>AddApplicationCrosscutting</c> so validation
    /// and logging run before cache access, cache hits skip transactions and invalidation runs after commit.
    /// </summary>
    public static IServiceCollection AddApplicationCaching(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        if (!ContainsBehavior(services, typeof(TransactionalPipelineBehavior<,>)))
        {
            throw new InvalidOperationException(
                "AddApplicationCaching must be called after AddApplicationCrosscutting so validation and logging run before cache access and cache invalidation runs after commit.");
        }

        InsertBehaviorBefore(services, typeof(QueryCachingPipelineBehavior<,>), typeof(TransactionalPipelineBehavior<,>));
        InsertBehaviorBefore(services, typeof(CacheInvalidationPipelineBehavior<,>), typeof(TransactionalPipelineBehavior<,>));

        return services;
    }

    private static bool ContainsBehavior(IServiceCollection services, Type behaviorType)
        => services.Any(descriptor =>
            descriptor.ServiceType == typeof(IPipelineBehavior<,>) &&
            descriptor.ImplementationType == behaviorType);

    private static void InsertBehaviorBefore(IServiceCollection services, Type behaviorType, Type anchorType)
    {
        if (ContainsBehavior(services, behaviorType))
        {
            return;
        }

        for (var index = 0; index < services.Count; index++)
        {
            ServiceDescriptor descriptor = services[index];

            if (descriptor.ServiceType == typeof(IPipelineBehavior<,>) &&
                descriptor.ImplementationType == anchorType)
            {
                services.Insert(index, ServiceDescriptor.Transient(typeof(IPipelineBehavior<,>), behaviorType));
                return;
            }
        }

        throw new InvalidOperationException(
            $"Cannot register '{behaviorType.Name}' because anchor behavior '{anchorType.Name}' is missing.");
    }
}
