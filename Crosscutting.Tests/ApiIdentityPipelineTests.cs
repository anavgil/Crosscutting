using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Crosscutting.Api.DependencyInjection;
using Crosscutting.Common.Configurations.Global;
using Crosscutting.Common.Identity;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Crosscutting.Tests;

[TestClass]
public sealed class ApiIdentityPipelineTests
{
    [TestMethod]
    public async Task No_configuration_disables_identity_with_warning_and_anonymous_access()
    {
        await using var host = await StartHostAsync();

        var protectedResponse = await host.Client.GetAsync("/protected");
        var currentUser = await host.Client.GetFromJsonAsync<CurrentUserResponse>("/me");

        Assert.AreEqual(HttpStatusCode.OK, protectedResponse.StatusCode, await protectedResponse.Content.ReadAsStringAsync());
        Assert.AreEqual("protected", await protectedResponse.Content.ReadAsStringAsync());
        Assert.IsNotNull(currentUser);
        Assert.IsFalse(currentUser.IsAuthenticated);
        Assert.IsNull(currentUser.UserId);
        Assert.IsTrue(host.WarningMessages.Any(message => message.Contains("authentication", StringComparison.OrdinalIgnoreCase)));
        Assert.IsTrue(host.WarningMessages.Any(message => message.Contains("authorization", StringComparison.OrdinalIgnoreCase)));
        Assert.AreEqual(1, host.Calls.ProtectedCalls);
    }

    [TestMethod]
    public async Task Production_startup_fails_when_identity_is_disabled_without_opt_out()
    {
        await using var host = BuildHost(environmentName: "Production");
        Exception? thrown = null;

        try
        {
            await host.App.StartAsync();
        }
        catch (Exception exception)
        {
            thrown = exception;
        }

        Assert.IsNotNull(thrown);
        StringAssert.Contains(thrown.ToString(), "AllowDisabledInProduction");
        Assert.AreEqual(0, host.Calls.ProtectedCalls);
    }

    [TestMethod]
    public async Task Production_with_explicit_opt_out_starts_with_warning()
    {
        await using var host = await StartHostAsync(
            new Dictionary<string, string?>
            {
                ["Crosscutting:Authentication:AllowDisabledInProduction"] = "true"
            },
            environmentName: "Production");

        var response = await host.Client.GetAsync("/protected");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
        Assert.IsTrue(host.WarningMessages.Any(message => message.Contains("disabled", StringComparison.OrdinalIgnoreCase)));
    }

    [TestMethod]
    public async Task Disabled_identity_ignores_invalid_bearer_tokens_and_executes_as_anonymous()
    {
        await using var host = await StartHostAsync();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/protected");
        request.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", "not-a-token");

        var response = await host.Client.SendAsync(request);
        var currentUser = await host.Client.GetFromJsonAsync<CurrentUserResponse>("/me");

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode, await response.Content.ReadAsStringAsync());
        Assert.IsNotNull(currentUser);
        Assert.IsFalse(currentUser.IsAuthenticated);
    }

    [TestMethod]
    public async Task Enabled_authentication_without_identity_stage_fails_before_serving()
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = "Development",
            ApplicationName = "Crosscutting.Tests"
        });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Crosscutting:Authentication:Enabled"] = "true",
            ["Crosscutting:Authentication:Authority"] = "https://issuer.example.com",
            ["Crosscutting:Authentication:Audience"] = "orders-api"
        });
        builder.Logging.ClearProviders();
        builder.Services.AddCrosscuttingApi(builder.Configuration);
        await using var app = builder.Build();

        app.UseCrosscuttingApiEarly();

        var exception = Assert.ThrowsExactly<InvalidOperationException>(() => app.UseCrosscuttingApiLate(new GlobalSettings()));
        StringAssert.Contains(exception.Message, "UseCrosscuttingApiIdentity");
    }

    private static async Task<IdentityTestHost> StartHostAsync(
        Dictionary<string, string?>? configuration = null,
        string environmentName = "Development",
        Action<IServiceCollection>? configureServices = null,
        GlobalSettings? settings = null)
    {
        var host = BuildHost(configuration, environmentName, configureServices, settings);
        await host.App.StartAsync();
        host.Client = new HttpClient
        {
            BaseAddress = new Uri(GetAddress(host.App))
        };
        return host;
    }

    private static IdentityTestHost BuildHost(
        Dictionary<string, string?>? configuration = null,
        string environmentName = "Development",
        Action<IServiceCollection>? configureServices = null,
        GlobalSettings? settings = null)
    {
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            EnvironmentName = environmentName,
            ApplicationName = "Crosscutting.Tests"
        });
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var effectiveConfiguration = new Dictionary<string, string?>
        {
            ["CorsOptions:AllowedOrigins:0"] = "https://example.com"
        };

        if (configuration is not null)
        {
            foreach (var pair in configuration)
            {
                effectiveConfiguration[pair.Key] = pair.Value;
            }
        }

        builder.Configuration.AddInMemoryCollection(effectiveConfiguration);
        builder.Logging.ClearProviders();
        var warningMessages = new List<string>();
        builder.Logging.AddProvider(new WarningLoggerProvider(warningMessages));
        var calls = new EndpointCallCounter();
        builder.Services.AddSingleton(calls);
        var effectiveSettings = settings ?? new GlobalSettings();
        builder.Services.AddCrosscuttingApi(builder.Configuration, effectiveSettings);
        configureServices?.Invoke(builder.Services);

        var app = builder.Build();
        app.UseCrosscuttingApiEarly();
        app.UseRouting();
        app.UseCrosscuttingApiIdentity();
        app.UseCrosscuttingApiLate(effectiveSettings);
        app.MapGet("/public", () => Results.Text("public"));
        app.MapGet("/protected", (EndpointCallCounter counter) =>
        {
            counter.ProtectedCalls++;
            return Results.Text("protected");
        }).RequireAuthorization();
        app.MapGet("/me", (ICurrentUser currentUser) => Results.Json(new CurrentUserResponse(
            currentUser.IsAuthenticated,
            currentUser.UserId,
            currentUser.UserName,
            currentUser.TenantId,
            currentUser.Roles.ToArray(),
            currentUser.Permissions.ToArray())));

        return new IdentityTestHost(app, warningMessages, calls);
    }

    private static string GetAddress(WebApplication app)
    {
        return app.Services
            .GetRequiredService<IServer>()
            .Features
            .Get<IServerAddressesFeature>()!
            .Addresses
            .First();
    }

    private sealed class IdentityTestHost : IAsyncDisposable
    {
        public IdentityTestHost(WebApplication app, List<string> warningMessages, EndpointCallCounter calls)
        {
            App = app;
            WarningMessages = warningMessages;
            Calls = calls;
        }

        public WebApplication App { get; }

        public List<string> WarningMessages { get; }

        public EndpointCallCounter Calls { get; }

        public HttpClient Client { get; set; } = null!;

        public async ValueTask DisposeAsync()
        {
            Client?.Dispose();

            try
            {
                await App.StopAsync();
            }
            catch (InvalidOperationException)
            {
            }

            await App.DisposeAsync();
        }
    }

    private sealed class EndpointCallCounter
    {
        public int ProtectedCalls { get; set; }
    }

    private sealed record CurrentUserResponse(
        bool IsAuthenticated,
        string? UserId,
        string? UserName,
        string? TenantId,
        string[] Roles,
        string[] Permissions);

    private sealed class WarningLoggerProvider : ILoggerProvider
    {
        private readonly List<string> messages;

        public WarningLoggerProvider(List<string> messages)
        {
            this.messages = messages;
        }

        public ILogger CreateLogger(string categoryName)
        {
            return new WarningLogger(messages);
        }

        public void Dispose()
        {
        }

        private sealed class WarningLogger : ILogger
        {
            private readonly List<string> messages;

            public WarningLogger(List<string> messages)
            {
                this.messages = messages;
            }

            public IDisposable? BeginScope<TState>(TState state) where TState : notnull
            {
                return null;
            }

            public bool IsEnabled(LogLevel logLevel)
            {
                return true;
            }

            public void Log<TState>(
                LogLevel logLevel,
                EventId eventId,
                TState state,
                Exception? exception,
                Func<TState, Exception?, string> formatter)
            {
                if (logLevel == LogLevel.Warning)
                {
                    messages.Add(formatter(state, exception));
                }
            }
        }
    }
}
