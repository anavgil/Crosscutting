using System.Reflection;
using Crosscutting.Application.Behaviours;
using Crosscutting.Application.Messaging;
using Crosscutting.Application.Messaging.MediatR;
using FluentValidation;
using Mapster;
using Microsoft.Extensions.DependencyInjection;

namespace Crosscutting.Base.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationCrosscutting(this IServiceCollection services, Assembly configurationAssembly)
    {
        return services.AddApplicationCrosscutting(configurationAssembly, configureLogging: null);
    }

    public static IServiceCollection AddApplicationCrosscutting(
        this IServiceCollection services,
        Assembly configurationAssembly,
        Action<RequestResponseLoggingOptions>? configureLogging)
    {
        services.AddOptions<RequestResponseLoggingOptions>();

        if (configureLogging is not null)
        {
            services.Configure(configureLogging);
        }

        services.AddMediatR(configuration =>
        {
            configuration.RegisterServicesFromAssembly(configurationAssembly);
            configuration.AddOpenBehavior(typeof(ValidationPipelineBehavior<,>));
            configuration.AddOpenBehavior(typeof(RequestResponseLoggingBehavior<,>));
            configuration.AddOpenBehavior(typeof(TransactionalPipelineBehavior<,>));
        });

        services.AddValidatorsFromAssembly(configurationAssembly)
                .AddMapsterConfiguration(configurationAssembly)
                .AddMapster();

        services.AddScoped<ICommandBus, MediatRCommandBus>();
        services.AddScoped<IQueryBus, MediatRQueryBus>();
        services.AddScoped<IEventBus, MediatREventBus>();

        services.AddSingleton<Microsoft.Extensions.Hosting.IHostedService>(
            serviceProvider => new MediatRMessageContractValidator(configurationAssembly, serviceProvider));

        return services;
    }

    private static IServiceCollection AddMapsterConfiguration(this IServiceCollection services, Assembly configurationAssembly)
    {
        var config = TypeAdapterConfig.GlobalSettings;

        if (configurationAssembly is not null)
            config.Scan(configurationAssembly);

        return services;
    }
}
