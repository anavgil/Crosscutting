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
            //https://genericrepository.readthedocs.io/en/latest/getting-started/
            //

            services.TryAddScoped<ICurrentUserProvider, NullCurrentUserProvider>();
            services.TryAddSingleton(TimeProvider.System);
            services.TryAddScoped<SoftDeleteInterceptor>();
            services.TryAddScoped<AuditableEntityInterceptor>();

            services.AddScoped<IUnitOfWork, UnitOfWork<TContext>>();
            services.AddScoped<ITransactionalUnitOfWork>(serviceProvider =>
                (ITransactionalUnitOfWork)serviceProvider.GetRequiredService<IUnitOfWork>());

            services.AddDbContext<TContext>((serviceProvider, options) =>
            {
                options.AddInterceptors(
                    serviceProvider.GetRequiredService<SoftDeleteInterceptor>(),
                    serviceProvider.GetRequiredService<AuditableEntityInterceptor>());
            });

            return services;
        }

        public static IServiceCollection ConfigurePersistenceLayer<TContext, TContext1>(this IServiceCollection services)
            where TContext : DbContext
            where TContext1 : DbContext
        {

            services.ConfigurePersistenceLayer<TContext>();
            services.ConfigurePersistenceLayer<TContext1>();

            return services;
        }

        public static IServiceCollection ConfigurePersistenceLayer<TContext, TContext1, TContext2>(this IServiceCollection services)
            where TContext : DbContext
            where TContext1 : DbContext
            where TContext2 : DbContext
        {

            services.ConfigurePersistenceLayer<TContext>();
            services.ConfigurePersistenceLayer<TContext1>();
            services.ConfigurePersistenceLayer<TContext2>();

            return services;
        }
    }
}
