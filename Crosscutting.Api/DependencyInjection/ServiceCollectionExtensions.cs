using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Globalization;
using System.Reflection;
using System.Threading.RateLimiting;
using Asp.Versioning;
using Crosscutting.Api.DependencyInjection;
using Crosscutting.Api.Endpoints;
using Crosscutting.Api.Idempotency;
using Crosscutting.Api.Identity;
using Crosscutting.Api.Middlewares;
using Crosscutting.Api.Options;
using Crosscutting.Common.Configurations.Global;
using Crosscutting.Common.Identity;
using HealthChecks.ApplicationStatus.DependencyInjection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using OpenTelemetry;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace Crosscutting.Api.DependencyInjection;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddCrosscuttingApi(this IServiceCollection services, IConfiguration configuration)
    {
        GlobalSettings settings = new();

        services.AddCrosscuttingApi(configuration, settings);

        return services;
    }

    public static IServiceCollection AddCrosscuttingApi(this IServiceCollection services, IConfiguration configuration, Action<GlobalSettings>? setupSettings = null)
    {
        GlobalSettings settings = new();

        setupSettings?.Invoke(settings);

        services.AddCrosscuttingApi(configuration, settings);

        return services;
    }

    public static IServiceCollection AddCrosscuttingApi(this IServiceCollection services, IConfiguration configuration, GlobalSettings settings)
    {
        services
            .AddOptions<CorsOptions>()
            .Bind(configuration.GetSection(nameof(CorsOptions)))
            .ValidateOnStart();

        services
            .AddOptions<SecurityHeadersOptions>()
            .Bind(configuration.GetSection(nameof(SecurityHeadersOptions)))
            .ValidateOnStart();

        services
            .AddOptions<CorrelationIdOptions>()
            .Bind(configuration.GetSection(nameof(CorrelationIdOptions)))
            .ValidateOnStart();

        services
            .AddOptions<IdempotencyOptions>()
            .Bind(configuration.GetSection(nameof(IdempotencyOptions)))
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<CorsOptions>, CorsOptionsValidator>();
        services.AddSingleton<IValidateOptions<SecurityHeadersOptions>, SecurityHeadersOptionsValidator>();
        services.AddSingleton<IValidateOptions<CorrelationIdOptions>, CorrelationIdOptionsValidator>();
        services.AddSingleton<IValidateOptions<IdempotencyOptions>, IdempotencyOptionsValidator>();
        services.TryAddSingleton<IIdempotencyScopeProvider, DefaultIdempotencyScopeProvider>();

        var authenticationSection = configuration.GetSection(AuthenticationOptions.SectionName);
        var authorizationSection = configuration.GetSection(AuthorizationOptions.SectionName);
        var authenticationOptions = authenticationSection.Get<AuthenticationOptions>() ?? new AuthenticationOptions();
        var authenticationEnabled = authenticationOptions.Enabled;
        var authorizationEnabled = authorizationSection.GetValue<bool>("Enabled");

        services
            .AddOptions<AuthenticationOptions>()
            .Bind(authenticationSection)
            .ValidateOnStart();

        services
            .AddOptions<AuthorizationOptions>()
            .Bind(authorizationSection)
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<AuthenticationOptions>, AuthenticationOptionsValidator>();
        services.AddSingleton<IValidateOptions<AuthenticationOptions>, IdentityStartupValidator>();
        services.AddSingleton<IValidateOptions<AuthorizationOptions>, AuthorizationOptionsValidator>();

        services.AddSingleton(new IdentityFeatureState(authenticationEnabled, authorizationEnabled));
        services.AddHttpContextAccessor();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IHostedService, IdentityStartupService>());

        if (authenticationEnabled)
        {
            services.TryAddScoped<ICurrentUser, HttpContextCurrentUser>();
            services
                .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
                .AddJwtBearer(options =>
                {
                    options.Authority = authenticationOptions.Authority;
                    options.Audience = authenticationOptions.Audience;
                    options.RequireHttpsMetadata = authenticationOptions.RequireHttpsMetadata;
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters = new TokenValidationParameters
                    {
                        ValidateIssuer = true,
                        ValidIssuer = authenticationOptions.Authority,
                        ValidateAudience = true,
                        ValidAudience = authenticationOptions.Audience,
                        ValidateIssuerSigningKey = true,
                        ValidateLifetime = true,
                        NameClaimType = authenticationOptions.NameClaimType,
                        RoleClaimType = authenticationOptions.RoleClaimType
                    };
                });
        }
        else
        {
            services.TryAddScoped<ICurrentUser>(_ => AnonymousCurrentUser.Instance);
            services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationMiddlewareResultHandler, AllowAnonymousAuthorizationMiddlewareResultHandler>();
        }

        services.AddSingleton<Microsoft.AspNetCore.Authorization.IAuthorizationPolicyProvider, PermissionPolicyProvider>();
        services.TryAddEnumerable(ServiceDescriptor.Scoped<
            Microsoft.AspNetCore.Authorization.IAuthorizationHandler,
            PermissionAuthorizationHandler>());
        services.AddAuthorization();
        services.AddSingleton<IConfigureOptions<Microsoft.AspNetCore.Cors.Infrastructure.CorsOptions>, CorsPolicyConfigureOptions>();

        services.AddAntiforgery(options => { options.SuppressXFrameOptionsHeader = true; })
                //.AddExceptionHandler<GlobalExceptionHandler>()
                .AddExceptionHandler<CustomExceptionHandler>()
                .AddProblemDetails(options =>
                {
                    options.CustomizeProblemDetails = context =>
                    {
                        context.ProblemDetails.Instance = $"{context.HttpContext.Request.Method} {context.HttpContext.Request.Path}";

                        context.ProblemDetails.Extensions.TryAdd("requestId", context.HttpContext.TraceIdentifier);

                        Activity? activity = context.HttpContext.Features.Get<IHttpActivityFeature>()?.Activity;
                        context.ProblemDetails.Extensions.TryAdd("traceId", activity?.Id);

                        var correlationId = CorrelationIdMiddleware.GetCorrelationId(context.HttpContext);
                        if (!string.IsNullOrWhiteSpace(correlationId))
                        {
                            context.ProblemDetails.Extensions.TryAdd("correlationId", correlationId);
                        }

                    };
                })
                .AddRouting()
                .AddCrosscuttingCors();

        if (settings.UseRateLimit)
            services.AddRateLimiter(_ =>
            {
                _.OnRejected = (context, _) =>
                {
                    if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                    {
                        context.HttpContext.Response.Headers.RetryAfter =
                            ((int)retryAfter.TotalSeconds).ToString(NumberFormatInfo.InvariantInfo);
                    }

                    context.HttpContext.Response.StatusCode = StatusCodes.Status429TooManyRequests;
                    context.HttpContext.Response.WriteAsync("Too many requests. Please try again later.", cancellationToken: _);

                    return new ValueTask();
                };

                _.AddFixedWindowLimiter(policyName: "fixed", options =>
                {
                    options.PermitLimit = 4;
                    options.Window = TimeSpan.FromSeconds(12);
                    options.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
                    options.QueueLimit = 2;
                });
            });

        if (settings.UseHealthChecks)
            services.AddHealthCheckDependencies();

        //if (settings.UseCarter)
        //    services.AddCarterDependencies();

        if (settings.UseOpenTelemetry)
            services.AddOpenTelemetryDependencies(configuration);

        if (settings.UseApiVersioning)
            services.AddApiVersioning();


        return services;
    }

    public static IServiceCollection AddEndpoints(this IServiceCollection services, Assembly assembly)
    {
        ServiceDescriptor[] serviceDescriptors = [.. assembly
                                                .DefinedTypes
                                                .Where(type => type is { IsAbstract: false, IsInterface: false } &&
                                                               type.IsAssignableTo(typeof(IEndpoint)))
                                                .Select(type => ServiceDescriptor.Transient(typeof(IEndpoint), type))];

        services.TryAddEnumerable(serviceDescriptors);

        return services;
    }

    #region Private methods
    private static IServiceCollection AddCrosscuttingCors(this IServiceCollection services)
    {
        return Microsoft.Extensions.DependencyInjection.CorsServiceCollectionExtensions.AddCors(services);
    }

    private static IServiceCollection AddHealthCheckDependencies(this IServiceCollection services)
    {
        services.AddHealthChecks()
                .AddApplicationStatus(name: "api_status", tags: ["api"]);
        //.AddRedis("", name: "redis_status", tags: ["redis"]);

        return services;
    }

    //private static IServiceCollection AddCarterDependencies(this IServiceCollection services)
    //{
    //    services.AddCarter(configurator: c =>
    //    {
    //        c.WithModules(GetCarterModules());
    //        //c.WithValidators(GetCarterValidation());
    //        c.WithEmptyValidators();
    //    });

    //    return services;
    //}

    //private static Type[] GetCarterModules()
    //{
    //    var assembly = Assembly.GetEntryAssembly();

    //    return assembly.GetTypes()
    //                .Where(t =>
    //                        !t.IsAbstract &&
    //                        typeof(ICarterModule).IsAssignableFrom(t) &&
    //                        t != typeof(ICarterModule) &&
    //                        t.IsPublic
    //                    ).ToArray();
    //}

    //private static Type[] GetCarterValidation()
    //{
    //    var assembly = Assembly.GetEntryAssembly();
    //    var applicationAssembly = assembly.GetReferencedAssemblies()
    //                                .Where(x => x.FullName.Contains("Application"))
    //                                .FirstOrDefault();

    //    if (applicationAssembly is null)
    //        return [];

    //    return Assembly.Load(applicationAssembly).GetTypes()
    //            .Where(t => !t.GetTypeInfo().IsAbstract && typeof(IValidator).IsAssignableFrom(t))
    //            .ToArray();
    //}

    private static IServiceCollection AddOpenTelemetryDependencies(this IServiceCollection services, IConfiguration configuration)
    {
        services
            .AddOptions<ObservabilityOptions>()
            .Bind(configuration.GetRequiredSection(nameof(ObservabilityOptions)))
            .ValidateOnStart();

        services.AddSingleton<IValidateOptions<ObservabilityOptions>, ObservabilityOptionsValidator>();

        var observabilityOptions = configuration
            .GetRequiredSection(nameof(ObservabilityOptions))
            .Get<ObservabilityOptions>() ?? new ObservabilityOptions();

        var validation = new ObservabilityOptionsValidator()
            .Validate(Microsoft.Extensions.Options.Options.DefaultName, observabilityOptions);

        if (validation.Failed)
        {
            throw new OptionsValidationException(
                nameof(ObservabilityOptions),
                typeof(ObservabilityOptions),
                validation.Failures);
        }

        services.AddOpenTelemetry()
                .AddTracing(observabilityOptions)
                .AddMetrics(observabilityOptions)
                ;

        return services;
    }

    private static IOpenTelemetryBuilder AddTracing(this IOpenTelemetryBuilder builder, ObservabilityOptions observabilityOptions)
    {
        builder.WithTracing(tracing =>
        {
            tracing
                     .AddSource(observabilityOptions.ServiceName)
                     .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService(observabilityOptions.ServiceName))
                     .SetErrorStatusOnException()
                     .SetSampler(new AlwaysOnSampler())
                     .AddHttpClientInstrumentation()
                     .AddAspNetCoreInstrumentation(options =>
                     {
                         //options.EnableGrpcAspNetCoreSupport = true;
                         options.RecordException = true;
                     });

            /* Add more instrument here: MassTransit, NgSql ... */

            /* ============== */
            /* Only export to OpenTelemetry collector */
            /* ============== */
            tracing
                    .AddOtlpExporter(options =>
                    {
                        options.Endpoint = observabilityOptions.CollectorUri;
                        options.ExportProcessorType = ExportProcessorType.Batch;
                        options.Protocol = OpenTelemetry.Exporter.OtlpExportProtocol.Grpc;
                    });
        });

        return builder;
    }

    private static IOpenTelemetryBuilder AddMetrics(this IOpenTelemetryBuilder builder, ObservabilityOptions observabilityOptions)
    {
        builder.WithMetrics(metrics =>
        {
            var meter = new Meter(observabilityOptions.ServiceName);

            metrics
                     .AddMeter(meter.Name)
                     .SetResourceBuilder(ResourceBuilder.CreateDefault().AddService(meter.Name))
                     .AddAspNetCoreInstrumentation();

            /* Add more instrument here */

            /* ============== */
            /* Only export to OpenTelemetry collector */
            /* ============== */

            metrics
                    .AddOtlpExporter(options =>
                    {
                        options.Endpoint = observabilityOptions.CollectorUri;
                        options.ExportProcessorType = ExportProcessorType.Batch;
                        options.Protocol = OpenTelemetry.Exporter.OtlpExportProtocol.Grpc;
                    });
        });

        return builder;
    }

    private static IServiceCollection AddApiVersioning(this IServiceCollection services)
    {
        services.AddApiVersioning(options =>
        {
            options.DefaultApiVersion = new ApiVersion(1);
            options.ReportApiVersions = true;
            options.AssumeDefaultVersionWhenUnspecified = true;
            options.ApiVersionReader = ApiVersionReader.Combine(
                new UrlSegmentApiVersionReader(),
                new HeaderApiVersionReader("X-Api-Version"));
        }).AddApiExplorer(options =>
        {
            options.GroupNameFormat = "'v'V";
            options.SubstituteApiVersionInUrl = true;
        });

        return services;
    }
    #endregion
}
