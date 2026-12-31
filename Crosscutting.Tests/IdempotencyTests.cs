using System.Security.Claims;
using System.Text;
using Crosscutting.Api.Middlewares;
using Crosscutting.Api.Options;
using Crosscutting.Cache.DependencyInjection;
using Crosscutting.Common.Exceptions;
using Crosscutting.Common.Idempotency;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace Crosscutting.Tests;

[TestClass]
public sealed class IdempotencyTests
{
    private const string IdempotencyHeader = "Idempotency-Key";

    [TestMethod]
    public async Task First_request_executes_and_replay_returns_same_status_content_type_and_body()
    {
        await using var provider = BuildProvider();
        var calls = 0;
        var middleware = CreateMiddleware(async context =>
        {
            calls++;
            context.Response.StatusCode = StatusCodes.Status201Created;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync("{\"id\":1}");
        });

        var firstContext = CreateContext(provider);
        await middleware.InvokeAsync(firstContext);

        Assert.AreEqual(1, calls);
        Assert.AreEqual(StatusCodes.Status201Created, firstContext.Response.StatusCode);
        Assert.AreEqual("application/json", firstContext.Response.ContentType);
        Assert.AreEqual("{\"id\":1}", await ReadResponseBodyAsync(firstContext));

        var replayContext = CreateContext(provider);
        await middleware.InvokeAsync(replayContext);

        Assert.AreEqual(1, calls);
        Assert.AreEqual(StatusCodes.Status201Created, replayContext.Response.StatusCode);
        Assert.AreEqual("application/json", replayContext.Response.ContentType);
        Assert.AreEqual("{\"id\":1}", await ReadResponseBodyAsync(replayContext));
    }

    [TestMethod]
    public async Task Request_body_is_available_to_next_delegate_after_fingerprinting()
    {
        await using var provider = BuildProvider();
        string? observed = null;
        var middleware = CreateMiddleware(async context =>
        {
            using var reader = new StreamReader(context.Request.Body, Encoding.UTF8, leaveOpen: true);
            observed = await reader.ReadToEndAsync();
            await context.Response.WriteAsync("ok");
        });

        await middleware.InvokeAsync(CreateContext(provider, body: "{\"x\":1}"));

        Assert.AreEqual("{\"x\":1}", observed);
    }

    [TestMethod]
    public async Task Reusing_key_with_different_payload_throws_conflict()
    {
        await using var provider = BuildProvider();
        var calls = 0;
        var middleware = CreateMiddleware(context =>
        {
            calls++;
            return context.Response.WriteAsync("ok");
        });

        await middleware.InvokeAsync(CreateContext(provider, body: "{\"name\":\"a\"}"));

        var exception = await Assert.ThrowsExactlyAsync<ConflictException>(
            () => middleware.InvokeAsync(CreateContext(provider, body: "{\"name\":\"b\"}")));

        StringAssert.Contains(exception.Message, "different request payload");
        Assert.AreEqual(1, calls);
    }

    [TestMethod]
    public async Task Expired_entry_allows_request_to_execute_again()
    {
        await using var provider = BuildProvider();
        var calls = 0;
        var options = Options.Create(new IdempotencyOptions
        {
            TimeToLive = TimeSpan.FromMilliseconds(100)
        });
        var middleware = CreateMiddleware(async context =>
        {
            calls++;
            context.Response.StatusCode = StatusCodes.Status200OK;
            await context.Response.WriteAsync($"call-{calls}");
        }, options);

        var first = CreateContext(provider);
        await middleware.InvokeAsync(first);
        Assert.AreEqual("call-1", await ReadResponseBodyAsync(first));

        await Task.Delay(400);

        var second = CreateContext(provider);
        await middleware.InvokeAsync(second);

        Assert.AreEqual(2, calls);
        Assert.AreEqual("call-2", await ReadResponseBodyAsync(second));
    }

    [TestMethod]
    public async Task Concurrent_duplicate_returns_conflict_while_first_is_in_progress()
    {
        await using var provider = BuildProvider();
        var handlerStarted = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var releaseHandler = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var middleware = CreateMiddleware(async context =>
        {
            Interlocked.Increment(ref calls);
            handlerStarted.TrySetResult(true);
            await releaseHandler.Task;
            context.Response.StatusCode = StatusCodes.Status201Created;
            await context.Response.WriteAsync("created");
        });

        var firstTask = middleware.InvokeAsync(CreateContext(provider));
        await handlerStarted.Task;

        var exception = await Assert.ThrowsExactlyAsync<ConflictException>(
            () => middleware.InvokeAsync(CreateContext(provider)));
        StringAssert.Contains(exception.Message, "still in progress");

        releaseHandler.TrySetResult(true);
        await firstTask;

        Assert.AreEqual(1, calls);
    }

    [TestMethod]
    public async Task Store_failure_throws_service_unavailable()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IIdempotencyStore>(new ThrowingIdempotencyStore());
        await using var provider = services.BuildServiceProvider();
        var middleware = CreateMiddleware(_ => Task.CompletedTask);

        var exception = await Assert.ThrowsExactlyAsync<ServiceUnavailableException>(
            () => middleware.InvokeAsync(CreateContext(provider)));

        Assert.IsInstanceOfType<InvalidOperationException>(exception.InnerException);
    }

    [TestMethod]
    public async Task Missing_store_throws_service_unavailable()
    {
        var services = new ServiceCollection();
        await using var provider = services.BuildServiceProvider();
        var middleware = CreateMiddleware(_ => Task.CompletedTask);

        var exception = await Assert.ThrowsExactlyAsync<ServiceUnavailableException>(
            () => middleware.InvokeAsync(CreateContext(provider)));

        StringAssert.Contains(exception.Message, "not configured");
    }

    [TestMethod]
    public async Task Invalid_idempotency_keys_are_rejected_before_handler()
    {
        await using var provider = BuildProvider();
        var calls = 0;
        var options = Options.Create(new IdempotencyOptions { MaxKeyLength = 5 });
        var middleware = CreateMiddleware(context =>
        {
            calls++;
            return Task.CompletedTask;
        }, options);

        await Assert.ThrowsExactlyAsync<BadHttpRequestException>(
            () => middleware.InvokeAsync(CreateContext(provider, idempotencyKey: "123456")));
        await Assert.ThrowsExactlyAsync<BadHttpRequestException>(
            () => middleware.InvokeAsync(CreateContext(provider, idempotencyKey: " ")));

        var multipleValues = CreateContext(provider, idempotencyKey: null);
        multipleValues.Request.Headers[IdempotencyHeader] = new StringValues(["a", "b"]);
        await Assert.ThrowsExactlyAsync<BadHttpRequestException>(
            () => middleware.InvokeAsync(multipleValues));

        Assert.AreEqual(0, calls);
    }

    [TestMethod]
    public async Task Non_mutating_or_missing_header_requests_pass_through()
    {
        await using var provider = BuildProvider();
        var calls = 0;
        var middleware = CreateMiddleware(context =>
        {
            calls++;
            return context.Response.WriteAsync("ok");
        });

        var getContext = CreateContext(provider, method: "GET");
        await middleware.InvokeAsync(getContext);
        Assert.AreEqual("ok", await ReadResponseBodyAsync(getContext));

        var noHeaderContext = CreateContext(provider, idempotencyKey: null);
        await middleware.InvokeAsync(noHeaderContext);
        Assert.AreEqual("ok", await ReadResponseBodyAsync(noHeaderContext));

        Assert.AreEqual(2, calls);
    }

    [TestMethod]
    public async Task Keys_are_scoped_by_tenant_and_user()
    {
        await using var provider = BuildProvider();
        var calls = 0;
        var middleware = CreateMiddleware(async context =>
        {
            calls++;
            context.Response.StatusCode = StatusCodes.Status200OK;
            await context.Response.WriteAsync($"call-{calls}");
        });

        await middleware.InvokeAsync(CreateContext(provider, user: "user-1", tenant: "tenant-a"));
        await middleware.InvokeAsync(CreateContext(provider, user: "user-2", tenant: "tenant-a"));
        await middleware.InvokeAsync(CreateContext(provider, user: "user-1", tenant: "tenant-b"));

        var replay = CreateContext(provider, user: "user-1", tenant: "tenant-a");
        await middleware.InvokeAsync(replay);

        Assert.AreEqual(3, calls);
        Assert.AreEqual("call-1", await ReadResponseBodyAsync(replay));
    }

    [TestMethod]
    public async Task Handler_failure_aborts_reservation_so_request_can_retry()
    {
        await using var provider = BuildProvider();
        var calls = 0;
        var middleware = CreateMiddleware(async context =>
        {
            calls++;

            if (calls == 1)
            {
                throw new InvalidOperationException("boom");
            }

            context.Response.StatusCode = StatusCodes.Status200OK;
            await context.Response.WriteAsync("ok");
        });

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => middleware.InvokeAsync(CreateContext(provider)));

        var retry = CreateContext(provider);
        await middleware.InvokeAsync(retry);

        Assert.AreEqual(2, calls);
        Assert.AreEqual("ok", await ReadResponseBodyAsync(retry));
    }

    [TestMethod]
    public async Task Server_error_response_is_not_replayed()
    {
        await using var provider = BuildProvider();
        var calls = 0;
        var middleware = CreateMiddleware(async context =>
        {
            calls++;
            context.Response.StatusCode = calls == 1
                ? StatusCodes.Status500InternalServerError
                : StatusCodes.Status200OK;
            await context.Response.WriteAsync($"call-{calls}");
        });

        var first = CreateContext(provider);
        await middleware.InvokeAsync(first);
        Assert.AreEqual(StatusCodes.Status500InternalServerError, first.Response.StatusCode);

        var retry = CreateContext(provider);
        await middleware.InvokeAsync(retry);

        Assert.AreEqual(2, calls);
        Assert.AreEqual(StatusCodes.Status200OK, retry.Response.StatusCode);
        Assert.AreEqual("call-2", await ReadResponseBodyAsync(retry));
    }

    [TestMethod]
    public void Options_validator_rejects_invalid_values()
    {
        var validator = new IdempotencyOptionsValidator();

        Assert.IsTrue(validator.Validate(Options.DefaultName, new IdempotencyOptions { HeaderName = " " }).Failed);
        Assert.IsTrue(validator.Validate(Options.DefaultName, new IdempotencyOptions { MaxKeyLength = 0 }).Failed);
        Assert.IsTrue(validator.Validate(Options.DefaultName, new IdempotencyOptions { TimeToLive = TimeSpan.Zero }).Failed);
        Assert.IsTrue(validator.Validate(Options.DefaultName, new IdempotencyOptions { MutatingMethods = [] }).Failed);
    }

    private static ServiceProvider BuildProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCache(settings => settings.UseRedis = false);
        return services.BuildServiceProvider();
    }

    private static IdempotencyMiddleware CreateMiddleware(
        RequestDelegate next,
        IOptions<IdempotencyOptions>? options = null)
        => new(next, options ?? Options.Create(new IdempotencyOptions()));

    private static DefaultHttpContext CreateContext(
        IServiceProvider services,
        string method = "POST",
        string path = "/orders",
        string body = "{\"name\":\"a\"}",
        string? idempotencyKey = "key-1",
        string? user = "user-1",
        string? tenant = "tenant-a")
    {
        var context = new DefaultHttpContext
        {
            RequestServices = services
        };
        context.Request.Method = method;
        context.Request.Path = path;
        context.Request.QueryString = QueryString.Empty;

        if (body.Length > 0)
        {
            context.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(body));
            context.Request.ContentLength = Encoding.UTF8.GetByteCount(body);
        }

        if (idempotencyKey is not null)
        {
            context.Request.Headers[IdempotencyHeader] = idempotencyKey;
        }

        var claims = new List<Claim>();

        if (user is not null)
        {
            claims.Add(new Claim(ClaimTypes.NameIdentifier, user));
        }

        if (tenant is not null)
        {
            claims.Add(new Claim("tenant_id", tenant));
        }

        context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static async Task<string> ReadResponseBodyAsync(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body, Encoding.UTF8, leaveOpen: true);
        return await reader.ReadToEndAsync();
    }

    private sealed class ThrowingIdempotencyStore : IIdempotencyStore
    {
        public ValueTask<IdempotencyBeginResult> TryBeginAsync(
            string key,
            string requestFingerprint,
            TimeSpan timeToLive,
            CancellationToken ct = default)
            => throw new InvalidOperationException("store unavailable");

        public ValueTask CompleteAsync(
            string key,
            string requestFingerprint,
            IdempotencyResponseSnapshot response,
            TimeSpan timeToLive,
            CancellationToken ct = default)
            => throw new InvalidOperationException("store unavailable");

        public ValueTask AbortAsync(string key, CancellationToken ct = default)
            => throw new InvalidOperationException("store unavailable");
    }
}
