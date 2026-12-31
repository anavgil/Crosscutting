using Crosscutting.Application.Caching.Behaviours;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Crosscutting.Application.Caching.DependencyInjection;

public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers query caching and cache invalidation pipeline behaviors.
    /// Call after <c>AddApplicationCrosscutting</c> so validation and logging run before cache access.
    /// </summary>
    public static IServiceCollection AddApplicationCaching(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.TryAddEnumerable(ServiceDescriptor.Transient(
            typeof(IPipelineBehavior<,>),
            typeof(QueryCachingPipelineBehavior<,>)));
        services.TryAddEnumerable(ServiceDescriptor.Transient(
            typeof(IPipelineBehavior<,>),
            typeof(CacheInvalidationPipelineBehavior<,>)));

        return services;
    }
}
