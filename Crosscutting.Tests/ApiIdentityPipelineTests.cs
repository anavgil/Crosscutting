using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Crosscutting.Api.DependencyInjection;
using Crosscutting.Common.Configurations.Global;
using Crosscutting.Common.Idempotency;
using Crosscutting.Common.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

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

    [TestMethod]
    public async Task Authentication_enabled_rejects_missing_malformed_and_wrongly_signed_tokens()
    {
        await using var host = await StartHostAsync(
            EnabledAuthenticationConfiguration(),
            configureServices: services => ConfigureTestJwt(services));

        var missing = await host.Client.GetAsync("/protected");
        var malformedRequest = new HttpRequestMessage(HttpMethod.Get, "/protected");
        malformedRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-token");
        var malformed = await host.Client.SendAsync(malformedRequest);
        var wrongKeyRequest = new HttpRequestMessage(HttpMethod.Get, "/protected");
        wrongKeyRequest.Headers.Authorization = new AuthenticationHeaderValue(
            "Bearer",
            CreateToken([new Claim("sub", "user-123")], new string('x', 40)));
        var wrongKey = await host.Client.SendAsync(wrongKeyRequest);

        Assert.AreEqual(HttpStatusCode.Unauthorized, missing.StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, malformed.StatusCode);
        Assert.AreEqual(HttpStatusCode.Unauthorized, wrongKey.StatusCode);
        Assert.AreEqual(0, host.Calls.ProtectedCalls);
    }

    [TestMethod]
    public async Task Authentication_enabled_accepts_valid_token_and_populates_current_user()
    {
        await using var host = await StartHostAsync(
            EnabledAuthenticationConfiguration(),
            configureServices: services => ConfigureTestJwt(services));
        var token = CreateToken(
        [
            new Claim("sub", "user-123"),
            new Claim("name", "Alice"),
            new Claim("tenant_id", "tenant-9"),
            new Claim("role", "admin"),
            new Claim("permission", "orders.read")
        ]);
        using var request = CreateAuthorizedRequest(HttpMethod.Get, "/me", token);

        var response = await host.Client.SendAsync(request);
        var currentUser = await response.Content.ReadFromJsonAsync<CurrentUserResponse>();

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsNotNull(currentUser);
        Assert.IsTrue(currentUser.IsAuthenticated);
        Assert.AreEqual("user-123", currentUser.UserId);
        Assert.AreEqual("Alice", currentUser.UserName);
        Assert.AreEqual("tenant-9", currentUser.TenantId);
        CollectionAssert.Contains(currentUser.Roles, "admin");
        CollectionAssert.Contains(currentUser.Permissions, "orders.read");
    }

    [TestMethod]
    public async Task Authentication_enabled_uses_configured_role_and_name_claim_types()
    {
        var configuration = EnabledAuthenticationConfiguration();
        configuration["Crosscutting:Authentication:RoleClaimType"] = "roles";
        configuration["Crosscutting:Authentication:NameClaimType"] = "preferred_username";
        await using var host = await StartHostAsync(
            configuration,
            configureServices: services => ConfigureTestJwt(services, nameClaimType: "preferred_username", roleClaimType: "roles"));
        var token = CreateToken(
        [
            new Claim("sub", "user-7"),
            new Claim("preferred_username", "Bob"),
            new Claim("roles", "operator"),
            new Claim("permission", "orders.write")
        ]);
        using var request = CreateAuthorizedRequest(HttpMethod.Get, "/me", token);

        var response = await host.Client.SendAsync(request);
        var currentUser = await response.Content.ReadFromJsonAsync<CurrentUserResponse>();

        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.IsNotNull(currentUser);
        Assert.AreEqual("user-7", currentUser.UserId);
        Assert.AreEqual("Bob", currentUser.UserName);
        CollectionAssert.Contains(currentUser.Roles, "operator");
    }

    [TestMethod]
    public async Task Authentication_enabled_executes_protected_endpoint_before_idempotency_scope()
    {
        var store = new RecordingIdempotencyStore();
        var settings = new GlobalSettings().SetIdempotency();
        await using var host = await StartHostAsync(
            EnabledAuthenticationConfiguration(),
            configureServices: services =>
            {
                ConfigureTestJwt(services);
                services.AddSingleton<IIdempotencyStore>(store);
            },
            settings: settings);
        var aliceToken = CreateToken(
        [
            new Claim("sub", "alice"),
            new Claim("tenant_id", "tenant-a")
        ]);
        var bobToken = CreateToken(
        [
            new Claim("sub", "bob"),
            new Claim("tenant_id", "tenant-a")
        ]);
        using var alice = CreateAuthorizedRequest(HttpMethod.Post, "/orders", aliceToken);
        alice.Headers.Add("Idempotency-Key", "same-key");
        alice.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        using var bob = CreateAuthorizedRequest(HttpMethod.Post, "/orders", bobToken);
        bob.Headers.Add("Idempotency-Key", "same-key");
        bob.Content = new StringContent("{}", Encoding.UTF8, "application/json");

        var aliceResponse = await host.Client.SendAsync(alice);
        var bobResponse = await host.Client.SendAsync(bob);

        Assert.AreEqual(HttpStatusCode.OK, aliceResponse.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, bobResponse.StatusCode);
        Assert.AreEqual(2, host.Calls.OrdersCalls);
        Assert.AreEqual(2, store.Keys.Count);
        Assert.AreNotEqual(store.Keys[0], store.Keys[1]);
    }

    [TestMethod]
    public async Task Authorization_enabled_returns_403_without_required_permission_or_role()
    {
        await using var host = await StartHostAsync(
            EnabledAuthorizationConfiguration(),
            configureServices: services => ConfigureTestJwt(services));
        var noPermissionToken = CreateToken(
        [
            new Claim("sub", "user-1"),
            new Claim("role", "viewer"),
            new Claim("permission", "orders.write")
        ]);
        var noAdminRoleToken = CreateToken(
        [
            new Claim("sub", "user-2"),
            new Claim("role", "viewer")
        ]);
        using var permissionRequest = CreateAuthorizedRequest(HttpMethod.Get, "/permission", noPermissionToken);
        using var roleRequest = CreateAuthorizedRequest(HttpMethod.Get, "/role", noAdminRoleToken);

        var permissionResponse = await host.Client.SendAsync(permissionRequest);
        var roleResponse = await host.Client.SendAsync(roleRequest);

        Assert.AreEqual(HttpStatusCode.Forbidden, permissionResponse.StatusCode);
        Assert.AreEqual(HttpStatusCode.Forbidden, roleResponse.StatusCode);
        Assert.AreEqual(0, host.Calls.PermissionCalls);
        Assert.AreEqual(0, host.Calls.RoleCalls);
    }

    [TestMethod]
    public async Task Authorization_enabled_allows_token_with_required_permission_and_role()
    {
        await using var host = await StartHostAsync(
            EnabledAuthorizationConfiguration(),
            configureServices: services => ConfigureTestJwt(services));
        var token = CreateToken(
        [
            new Claim("sub", "user-3"),
            new Claim("role", "operator"),
            new Claim("role", "admin"),
            new Claim("permission", "orders.write"),
            new Claim("permission", "orders.read"),
            new Claim("permission", "orders.read")
        ]);
        using var permissionRequest = CreateAuthorizedRequest(HttpMethod.Get, "/permission", token);
        using var roleRequest = CreateAuthorizedRequest(HttpMethod.Get, "/role", token);
        using var meRequest = CreateAuthorizedRequest(HttpMethod.Get, "/me", token);

        var permissionResponse = await host.Client.SendAsync(permissionRequest);
        var roleResponse = await host.Client.SendAsync(roleRequest);
        var meResponse = await host.Client.SendAsync(meRequest);
        var currentUser = await meResponse.Content.ReadFromJsonAsync<CurrentUserResponse>();

        Assert.AreEqual(HttpStatusCode.OK, permissionResponse.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, roleResponse.StatusCode);
        Assert.AreEqual("permission", await permissionResponse.Content.ReadAsStringAsync());
        Assert.AreEqual("role", await roleResponse.Content.ReadAsStringAsync());
        Assert.AreEqual(1, host.Calls.PermissionCalls);
        Assert.AreEqual(1, host.Calls.RoleCalls);
        Assert.IsNotNull(currentUser);
        CollectionAssert.AreEqual(new[] { "admin", "operator" }, currentUser.Roles);
        CollectionAssert.AreEqual(new[] { "orders.read", "orders.write" }, currentUser.Permissions);
    }

    [TestMethod]
    public async Task Authentication_enabled_with_authorization_disabled_requires_token_but_skips_rbac()
    {
        await using var host = await StartHostAsync(
            EnabledAuthenticationConfiguration(),
            configureServices: services => ConfigureTestJwt(services));
        var tokenWithoutPermissions = CreateToken(
        [
            new Claim("sub", "user-4")
        ]);
        var anonymous = await host.Client.GetAsync("/permission");
        using var request = CreateAuthorizedRequest(HttpMethod.Get, "/permission", tokenWithoutPermissions);

        var response = await host.Client.SendAsync(request);

        Assert.AreEqual(HttpStatusCode.Unauthorized, anonymous.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, response.StatusCode);
        Assert.AreEqual(1, host.Calls.PermissionCalls);
    }

    [TestMethod]
    public async Task Authorization_enabled_without_authentication_fails_startup()
    {
        await using var host = BuildHost(new Dictionary<string, string?>
        {
            ["Crosscutting:Authorization:Enabled"] = "true"
        });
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
        StringAssert.Contains(thrown.ToString(), "Authorization requires authentication");
    }

    [TestMethod]
    public async Task Disabled_identity_executes_permission_and_role_protected_endpoints_as_anonymous()
    {
        await using var host = await StartHostAsync();

        var permissionResponse = await host.Client.GetAsync("/permission");
        var roleResponse = await host.Client.GetAsync("/role");

        Assert.AreEqual(HttpStatusCode.OK, permissionResponse.StatusCode);
        Assert.AreEqual(HttpStatusCode.OK, roleResponse.StatusCode);
        Assert.AreEqual(1, host.Calls.PermissionCalls);
        Assert.AreEqual(1, host.Calls.RoleCalls);
    }

    private const string TestIssuer = "https://issuer.test";
    private const string TestAudience = "orders-api";
    private const string TestSigningKey = "crosscutting-tests-signing-key-0123456789";

    private static Dictionary<string, string?> EnabledAuthenticationConfiguration()
    {
        return new Dictionary<string, string?>
        {
            ["Crosscutting:Authentication:Enabled"] = "true",
            ["Crosscutting:Authentication:Authority"] = TestIssuer,
            ["Crosscutting:Authentication:Audience"] = TestAudience
        };
    }

    private static Dictionary<string, string?> EnabledAuthorizationConfiguration()
    {
        var configuration = EnabledAuthenticationConfiguration();
        configuration["Crosscutting:Authorization:Enabled"] = "true";
        return configuration;
    }

    private static void ConfigureTestJwt(
        IServiceCollection services,
        string nameClaimType = "name",
        string roleClaimType = "role")
    {
        services.PostConfigure<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme, options =>
        {
            options.Authority = null;
            options.ConfigurationManager = null;
            options.RequireHttpsMetadata = false;
            options.MapInboundClaims = false;
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = TestIssuer,
                ValidateAudience = true,
                ValidAudience = TestAudience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(TestSigningKey)),
                ValidateLifetime = true,
                ClockSkew = TimeSpan.Zero,
                NameClaimType = nameClaimType,
                RoleClaimType = roleClaimType
            };
        });
    }

    private static string CreateToken(IEnumerable<Claim> claims, string signingKey = TestSigningKey)
    {
        var handler = new JsonWebTokenHandler();
        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = TestIssuer,
            Audience = TestAudience,
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(5),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                SecurityAlgorithms.HmacSha256)
        };

        return handler.CreateToken(descriptor);
    }

    private static HttpRequestMessage CreateAuthorizedRequest(HttpMethod method, string path, string token)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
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
        app.MapPost("/orders", (EndpointCallCounter counter) =>
        {
            counter.OrdersCalls++;
            return Results.Text("order");
        }).RequireAuthorization();
        app.MapGet("/permission", (EndpointCallCounter counter) =>
        {
            counter.PermissionCalls++;
            return Results.Text("permission");
        }).RequireAuthorization("permission:orders.read");
        app.MapGet("/role", (EndpointCallCounter counter) =>
        {
            counter.RoleCalls++;
            return Results.Text("role");
        }).RequireAuthorization(new AuthorizeAttribute { Roles = "admin" });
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

        public int OrdersCalls { get; set; }

        public int PermissionCalls { get; set; }

        public int RoleCalls { get; set; }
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
