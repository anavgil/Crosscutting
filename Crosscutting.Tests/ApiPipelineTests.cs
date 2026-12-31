using System.Diagnostics;
using System.Security.Claims;
using System.Text;
using Crosscutting.Api.DependencyInjection;
using Crosscutting.Common.Configurations.Global;
using Crosscutting.Common.Exceptions;
using Crosscutting.Common.Idempotency;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Primitives;
using Serilog;
using Serilog.Core;
using Serilog.Events;

namespace Crosscutting.Tests;

[TestClass]
public sealed class ApiPipelineTests
{
    [TestMethod]
    public async Task Exception_handler_maps_errors_with_correlation_id_and_security_headers()
    {
        var settings = new GlobalSettings();
        await using var provider = BuildApiProvider();
        var pipeline = BuildPipeline(provider, settings, _ => throw new NotFoundException("missing"));
        var context = CreateContext(provider, path: "/orders/1");

        await pipeline(context);

        Assert.AreEqual(StatusCodes.Status404NotFound, context.Response.StatusCode);
        Assert.AreEqual("nosniff", context.Response.Headers["X-Content-Type-Options"].ToString());
        Assert.AreEqual("DENY", context.Response.Headers["X-Frame-Options"].ToString());

        var correlationId = context.Response.Headers["X-Correlation-Id"].ToString();
        Assert.IsFalse(string.IsNullOrWhiteSpace(correlationId));

        var body = await ReadResponseBodyAsync(context);
        StringAssert.Contains(body, "correlationId");
        StringAssert.Contains(body, correlationId);
    }

    [TestMethod]
    public async Task Security_headers_are_applied_to_health_check_responses()
    {
        var settings = new GlobalSettings().SetHealthChecks();
        await using var provider = BuildApiProvider(configureSettings: s => s.SetHealthChecks());
        var pipeline = BuildPipeline(provider, settings, context =>
        {
            context.Response.StatusCode = StatusCodes.Status200OK;
            return Task.CompletedTask;
        });
        var context = CreateContext(provider, path: "/health");

        await pipeline(context);

        Assert.IsTrue(context.Response.StatusCode is StatusCodes.Status200OK or StatusCodes.Status503ServiceUnavailable);
        Assert.AreEqual("nosniff", context.Response.Headers["X-Content-Type-Options"].ToString());
        Assert.AreEqual("DENY", context.Response.Headers["X-Frame-Options"].ToString());
        Assert.IsFalse(string.IsNullOrWhiteSpace(context.Response.Headers["X-Correlation-Id"].ToString()));
    }

    [TestMethod]
    public async Task Security_headers_are_applied_to_idempotency_validation_errors()
    {
        var settings = new GlobalSettings().SetIdempotency();
        await using var provider = BuildApiProvider(configureSettings: s => s.SetIdempotency());
        var pipeline = BuildPipeline(provider, settings, _ => Task.CompletedTask);
        var context = CreateContext(provider, "POST", "/orders", "{}");
        context.Request.Headers["Idempotency-Key"] = new StringValues(["first", "second"]);

        await pipeline(context);

        Assert.AreEqual(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.AreEqual("nosniff", context.Response.Headers["X-Content-Type-Options"].ToString());
        Assert.AreEqual("DENY", context.Response.Headers["X-Frame-Options"].ToString());
        Assert.IsFalse(string.IsNullOrWhiteSpace(context.Response.Headers["X-Correlation-Id"].ToString()));
    }

    [TestMethod]
    public async Task Split_pipeline_wraps_authentication_and_runs_idempotency_after_it()
    {
        var settings = new GlobalSettings().SetIdempotency();
        var store = new RecordingIdempotencyStore();
        await using var provider = BuildApiProvider(
            configureSettings: s => s.SetIdempotency(),
            configureServices: services => services.AddSingleton<IIdempotencyStore>(store));
        var calls = 0;
        var pipeline = BuildSplitPipeline(provider, settings, context =>
        {
            calls++;
            context.Response.StatusCode = StatusCodes.Status200OK;
            return context.Response.WriteAsync("ok");
        });

        var unauthorized = CreateContext(provider, "POST", "/orders", "{}");
        await pipeline(unauthorized);

        Assert.AreEqual(StatusCodes.Status401Unauthorized, unauthorized.Response.StatusCode);
        Assert.AreEqual("nosniff", unauthorized.Response.Headers["X-Content-Type-Options"].ToString());
        Assert.IsFalse(string.IsNullOrWhiteSpace(unauthorized.Response.Headers["X-Correlation-Id"].ToString()));
        Assert.AreEqual(0, calls);

        var alice = CreateContext(provider, "POST", "/orders", "{}");
        alice.Request.Headers["X-Test-User"] = "alice";
        alice.Request.Headers["Idempotency-Key"] = "same-key";
        await pipeline(alice);

        var bob = CreateContext(provider, "POST", "/orders", "{}");
        bob.Request.Headers["X-Test-User"] = "bob";
        bob.Request.Headers["Idempotency-Key"] = "same-key";
        await pipeline(bob);

        Assert.AreEqual(2, calls);
        Assert.AreEqual(2, store.Keys.Count);
        Assert.AreNotEqual(store.Keys[0], store.Keys[1]);
    }

    [TestMethod]
    public void AddCrosscuttingApi_preserves_host_serilog_logger()
    {
        var sink = new CollectingSink();
        var logger = new LoggerConfiguration()
            .MinimumLevel.Debug()
            .WriteTo.Sink(sink)
            .CreateLogger();

        using var host = Host.CreateDefaultBuilder()
            .UseSerilog(logger)
            .ConfigureServices((context, services) => services.AddCrosscuttingApi(context.Configuration))
            .Build();

        host.Services.GetRequiredService<ILoggerFactory>()
            .CreateLogger("test")
            .LogInformation("hello-logger");

        Assert.IsTrue(sink.Messages.Any(message => message.Contains("hello-logger", StringComparison.Ordinal)));
    }

    private static ServiceProvider BuildApiProvider(
        Action<GlobalSettings>? configureSettings = null,
        Action<IServiceCollection>? configureServices = null)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["CorsOptions:AllowedOrigins:0"] = "https://example.com"
            })
            .Build();

        var settings = new GlobalSettings();
        configureSettings?.Invoke(settings);

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(new DiagnosticListener("Microsoft.AspNetCore"));
        services.AddSingleton<IHostApplicationLifetime, TestHostApplicationLifetime>();
        services.AddCrosscuttingApi(configuration, settings);
        configureServices?.Invoke(services);
        return services.BuildServiceProvider();
    }

    private static RequestDelegate BuildPipeline(
        IServiceProvider provider,
        GlobalSettings settings,
        RequestDelegate terminal)
    {
        var app = new ApplicationBuilder(provider);
        app.UseCrosscuttingApi(settings);
        app.Run(terminal);
        return app.Build();
    }

    private static RequestDelegate BuildSplitPipeline(
        IServiceProvider provider,
        GlobalSettings settings,
        RequestDelegate terminal)
    {
        var app = new ApplicationBuilder(provider);
        app.UseCrosscuttingApiEarly();
        app.Use(async (context, next) =>
        {
            var user = context.Request.Headers["X-Test-User"].ToString();

            if (string.IsNullOrWhiteSpace(user))
            {
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                return;
            }

            context.User = new ClaimsPrincipal(new ClaimsIdentity(
                [new Claim(ClaimTypes.NameIdentifier, user)],
                "test"));

            await next(context);
        });
        app.UseCrosscuttingApiLate(settings);
        app.Run(terminal);
        return app.Build();
    }

    private static DefaultHttpContext CreateContext(
        IServiceProvider services,
        string method = "GET",
        string path = "/test",
        string? body = null)
    {
        var context = new DefaultHttpContext
        {
            RequestServices = services
        };
        context.Request.Method = method;
        context.Request.Path = path;
        context.Request.QueryString = QueryString.Empty;

        if (body is not null)
        {
            context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
            context.Request.ContentLength = Encoding.UTF8.GetByteCount(body);
        }

        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<string> ReadResponseBodyAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body, Encoding.UTF8, leaveOpen: true);
        return await reader.ReadToEndAsync();
    }

    private sealed class RecordingIdempotencyStore : IIdempotencyStore
    {
        public List<string> Keys { get; } = [];

        public ValueTask<IdempotencyBeginResult> TryBeginAsync(
            string key,
            string requestFingerprint,
            TimeSpan timeToLive,
            CancellationToken ct = default)
        {
            Keys.Add(key);
            return ValueTask.FromResult(IdempotencyBeginResult.Acquired);
        }

        public ValueTask CompleteAsync(
            string key,
            string requestFingerprint,
            IdempotencyResponseSnapshot response,
            TimeSpan timeToLive,
            CancellationToken ct = default)
            => ValueTask.CompletedTask;

        public ValueTask AbortAsync(string key, CancellationToken ct = default)
            => ValueTask.CompletedTask;
    }

    private sealed class TestHostApplicationLifetime : IHostApplicationLifetime
    {
        public CancellationToken ApplicationStarted { get; } = CancellationToken.None;

        public CancellationToken ApplicationStopping { get; } = CancellationToken.None;

        public CancellationToken ApplicationStopped { get; } = CancellationToken.None;

        public void StopApplication()
        {
        }
    }

    private sealed class CollectingSink : ILogEventSink
    {
        public List<string> Messages { get; } = [];

        public void Emit(LogEvent logEvent)
        {
            Messages.Add(logEvent.RenderMessage());
        }
    }
}
