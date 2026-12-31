using Crosscutting.Persistence.Abstractions.Auditing;
using Crosscutting.Persistence.Abstractions.UoW;
using Crosscutting.Persistence.Interceptors;
using Crosscutting.Persistence.UoW.Implementation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Crosscutting.Persistence.DependencyInjection
{
    public static class ServiceCollectionExtensions
    {
        public static IServiceCollection ConfigurePersistenceLayer<TContext>(this IServiceCollection services) where TContext : DbContext
        {
            ArgumentNullException.ThrowIfNull(services);

            services.ConfigurePersistenceLayerCore<TContext>();
            services.TryAddScoped<IUnitOfWork>(serviceProvider =>
                serviceProvider.GetRequiredService<IUnitOfWork<TContext>>());
            services.TryAddScoped<ITransactionalUnitOfWork>(serviceProvider =>
                serviceProvider.GetRequiredService<ITransactionalUnitOfWork<TContext>>());

            return services;
        }

        public static IServiceCollection ConfigurePersistenceLayer<TContext, TContext1>(this IServiceCollection services)
            where TContext : DbContext
            where TContext1 : DbContext
        {
            ArgumentNullException.ThrowIfNull(services);

            services.ConfigurePersistenceLayer<TContext>();
            services.ConfigurePersistenceLayerCore<TContext1>();

            return services;
        }

        public static IServiceCollection ConfigurePersistenceLayer<TContext, TContext1, TContext2>(this IServiceCollection services)
            where TContext : DbContext
            where TContext1 : DbContext
            where TContext2 : DbContext
        {
            ArgumentNullException.ThrowIfNull(services);

            services.ConfigurePersistenceLayer<TContext>();
            services.ConfigurePersistenceLayerCore<TContext1>();
            services.ConfigurePersistenceLayerCore<TContext2>();

            return services;
        }

        private static IServiceCollection ConfigurePersistenceLayerCore<TContext>(this IServiceCollection services) where TContext : DbContext
        {
            //https://genericrepository.readthedocs.io/en/latest/getting-started/
            //

            services.TryAddScoped<ICurrentUserProvider, NullCurrentUserProvider>();
            services.TryAddSingleton(TimeProvider.System);
            services.TryAddScoped<SoftDeleteInterceptor>();
            services.TryAddScoped<AuditableEntityInterceptor>();

            services.TryAddScoped<UnitOfWork<TContext>>();
            services.TryAddScoped<IUnitOfWork<TContext>>(serviceProvider =>
                serviceProvider.GetRequiredService<UnitOfWork<TContext>>());
            services.TryAddScoped<ITransactionalUnitOfWork<TContext>>(serviceProvider =>
                serviceProvider.GetRequiredService<UnitOfWork<TContext>>());

            services.AddDbContext<TContext>((serviceProvider, options) =>
            {
                options.AddInterceptors(
                    serviceProvider.GetRequiredService<SoftDeleteInterceptor>(),
                    serviceProvider.GetRequiredService<AuditableEntityInterceptor>());
            });

            return services;
        }
    }
}
