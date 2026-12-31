using Crosscutting.Api.Endpoints;
using Crosscutting.Api.Middlewares;
using Crosscutting.Common.Configurations.Global;
using HealthChecks.UI.Client;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Serilog;
using Serilog.Extensions.Hosting;

namespace Crosscutting.Api.DependencyInjection;

public static class ApplicationBuilderExtensions
{
    public static IApplicationBuilder UseCrosscuttingApi(this IApplicationBuilder app)
    {
        GlobalSettings settings = new();

        app.UseCrosscuttingApi(settings);

        return app;
    }

    public static IApplicationBuilder UseCrosscuttingApi(this IApplicationBuilder app, Action<GlobalSettings>? setupSettings = null)
    {
        GlobalSettings settings = new();

        setupSettings?.Invoke(settings);

        app.UseCrosscuttingApi(settings);

        return app;
    }

    /// <summary>
    /// Registers the cross-cutting middleware that must run before routing, CORS and authentication:
    /// correlation ID, Serilog request logging (when Serilog is configured), security headers and exception handling.
    /// Correlation and security headers wrap exception handling so they are still present when an exception
    /// handler clears and rewrites the response.
    /// </summary>
    public static IApplicationBuilder UseCrosscuttingApiEarly(this IApplicationBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.UseCorrelationId();

        if (app.ApplicationServices.GetService<DiagnosticContext>() is not null)
        {
            app.UseSerilogRequestLogging();
        }

        app.UseRequestSecurity();
        app.UseExceptionHandler();

        return app;
    }

    public static IApplicationBuilder UseCrosscuttingApiLate(this IApplicationBuilder app)
    {
        GlobalSettings settings = new();

        app.UseCrosscuttingApiLate(settings);

        return app;
    }

    public static IApplicationBuilder UseCrosscuttingApiLate(this IApplicationBuilder app, Action<GlobalSettings>? setupSettings = null)
    {
        GlobalSettings settings = new();

        setupSettings?.Invoke(settings);

        app.UseCrosscuttingApiLate(settings);

        return app;
    }

    /// <summary>
    /// Registers middleware that must run after routing and authentication: idempotency,
    /// rate limiting and health checks.
    /// </summary>
    public static IApplicationBuilder UseCrosscuttingApiLate(this IApplicationBuilder app, GlobalSettings settings)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(settings);

        if (settings.UseIdempotency)
        {
            app.UseIdempotency();
        }

        if (settings.UseRateLimit)
        {
            app.UseRateLimiter();
        }

        //if (settings.UseCarter)
        //    app.UseCarterMiddleware();

        if (settings.UseHealthChecks)
        {
            app.UseHealthchecksMiddleware();
        }

        return app;
    }

    /// <summary>
    /// Convenience overload that registers the early and late cross-cutting middleware back-to-back.
    /// When using CORS, authentication or authorization, call <see cref="UseCrosscuttingApiEarly"/> before them
    /// and <see cref="UseCrosscuttingApiLate(IApplicationBuilder, GlobalSettings)"/> after them instead.
    /// </summary>
    public static IApplicationBuilder UseCrosscuttingApi(this IApplicationBuilder app, GlobalSettings settings)
    {
        ArgumentNullException.ThrowIfNull(app);
        ArgumentNullException.ThrowIfNull(settings);

        app.UseCrosscuttingApiEarly();
        app.UseCrosscuttingApiLate(settings);

        return app;
    }

    public static IApplicationBuilder MapEndpoints(this WebApplication app, RouteGroupBuilder? routeGroupBuilder = null)
    {
        IEnumerable<IEndpoint> endpoints = app.Services
                                            .GetRequiredService<IEnumerable<IEndpoint>>();

        IEndpointRouteBuilder builder = routeGroupBuilder is null ? app : routeGroupBuilder;

        foreach (IEndpoint endpoint in endpoints)
        {
            endpoint.MapEndpoint(builder);
        }

        return app;
    }

    #region Private methods
    //private static IApplicationBuilder UseCarterMiddleware(this IApplicationBuilder app)
    //{
    //    app.UseEndpoints(endpoints =>
    //    {
    //        endpoints.MapCarter();
    //    });

    //    return app;
    //}

    private static IApplicationBuilder UseHealthchecksMiddleware(this IApplicationBuilder app)
    {
        var healthCheckOptions = new HealthCheckOptions()
        {
            Predicate = _ => true,
            ResponseWriter = UIResponseWriter.WriteHealthCheckUIResponse,
            ResultStatusCodes =
                {
                    [HealthStatus.Healthy] = StatusCodes.Status200OK,
                    [HealthStatus.Degraded] = StatusCodes.Status503ServiceUnavailable,
                    [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable,
                }
        };
        app.UseHealthChecks("/health", healthCheckOptions);

        return app;
    }

    #endregion
}
