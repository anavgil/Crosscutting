using Crosscutting.Application.Caching;
using Crosscutting.Application.Caching.DependencyInjection;
using Crosscutting.Application.Messaging;
using Crosscutting.Base.DependencyInjection;
using Crosscutting.Cache.DependencyInjection;
using Crosscutting.Cache.Services.Abstraction;
using Crosscutting.Persistence.Abstractions.UoW;
using MediatR;
using Microsoft.Extensions.Caching.Hybrid;
using Microsoft.Extensions.DependencyInjection;

namespace Crosscutting.Tests;

[TestClass]
public sealed class QueryCachingTests
{
    [TestMethod]
    public async Task Cacheable_query_returns_cached_value_on_second_call()
    {
        var state = new QueryExecutionState();
        await using var provider = BuildProvider();
        var queryBus = provider.GetRequiredService<IQueryBus>();
        var query = new CacheableTestQuery("hit") { State = state };

        var first = await queryBus.SendAsync(query);
        state.Value = "v2";
        var second = await queryBus.SendAsync(query);

        Assert.AreEqual("hit:v1", first);
        Assert.AreEqual("hit:v1", second);
        Assert.AreEqual(1, state.Calls);
    }

    [TestMethod]
    public async Task Failed_handler_result_is_not_cached()
    {
        var state = new QueryExecutionState { ThrowOnNextCall = true };
        await using var provider = BuildProvider();
        var queryBus = provider.GetRequiredService<IQueryBus>();
        var query = new CacheableTestQuery("failure") { State = state };

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(() => queryBus.SendAsync(query));
        var result = await queryBus.SendAsync(query);

        Assert.AreEqual("failure:v1", result);
        Assert.AreEqual(2, state.Calls);
    }

    [TestMethod]
    public async Task Removing_tag_invalidates_cached_query()
    {
        var state = new QueryExecutionState();
        await using var provider = BuildProvider();
        var queryBus = provider.GetRequiredService<IQueryBus>();
        var cache = provider.GetRequiredService<ICacheService>();
        var query = new CacheableTestQuery("tagged") { State = state };

        var first = await queryBus.SendAsync(query);
        state.Value = "v2";
        var cached = await queryBus.SendAsync(query);
        await cache.RemoveByTagAsync("query:test");
        var refreshed = await queryBus.SendAsync(query);

        Assert.AreEqual("tagged:v1", first);
        Assert.AreEqual("tagged:v1", cached);
        Assert.AreEqual("tagged:v2", refreshed);
        Assert.AreEqual(2, state.Calls);
    }

    [TestMethod]
    public async Task Cache_behavior_propagates_key_tags_options_and_cancellation_token()
    {
        var cache = new RecordingCacheService();
        await using var provider = BuildProvider(cache);
        var queryBus = provider.GetRequiredService<IQueryBus>();
        var options = new HybridCacheEntryOptions
        {
            Expiration = TimeSpan.FromMinutes(7),
            LocalCacheExpiration = TimeSpan.FromMinutes(2)
        };
        using var cts = new CancellationTokenSource();
        var query = new CacheableTestQuery("options")
        {
            State = new QueryExecutionState(),
            CacheTags = ["query:test", "query:tenant:42"],
            EntryOptions = options
        };

        var result = await queryBus.SendAsync(query, cts.Token);

        Assert.AreEqual("options:v1", result);
        Assert.AreEqual("query:test:options", cache.LastKey);
        CollectionAssert.AreEqual(new[] { "query:test", "query:tenant:42" }, cache.LastTags);
        Assert.AreSame(options, cache.LastOptions);
        Assert.AreEqual(cts.Token, cache.LastToken);
    }

    [TestMethod]
    public async Task Invalidating_command_removes_declared_tags_after_success()
    {
        var state = new QueryExecutionState();
        await using var provider = BuildProvider();
        var queryBus = provider.GetRequiredService<IQueryBus>();
        var commandBus = provider.GetRequiredService<ICommandBus>();

        await queryBus.SendAsync(new CacheableTestQuery("invalidate") { State = state });
        await commandBus.SendAsync(new CacheInvalidatingTestCommand("invalidate") { State = state });
        var refreshed = await queryBus.SendAsync(new CacheableTestQuery("invalidate") { State = state });

        Assert.AreEqual("invalidate:updated", refreshed);
        Assert.AreEqual(2, state.Calls);
    }

    [TestMethod]
    public async Task Failed_invalidating_command_does_not_remove_tags()
    {
        var state = new QueryExecutionState();
        await using var provider = BuildProvider();
        var queryBus = provider.GetRequiredService<IQueryBus>();
        var commandBus = provider.GetRequiredService<ICommandBus>();

        var query = new CacheableTestQuery("failed-command") { State = state };
        await queryBus.SendAsync(query);

        await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => commandBus.SendAsync(new CacheInvalidatingTestCommand("failed-command")
            {
                State = state,
                Throw = true
            }));

        var cached = await queryBus.SendAsync(query);

        Assert.AreEqual("failed-command:v1", cached);
        Assert.AreEqual(1, state.Calls);
    }

    [TestMethod]
    public async Task Cancellation_prevents_handler_execution()
    {
        var state = new QueryExecutionState();
        await using var provider = BuildProvider();
        var queryBus = provider.GetRequiredService<IQueryBus>();
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(
            () => queryBus.SendAsync(new CacheableTestQuery("cancel") { State = state }, cts.Token));

        Assert.AreEqual(0, state.Calls);
    }

    [TestMethod]
    public async Task Non_cacheable_query_passes_through_without_caching()
    {
        var state = new QueryExecutionState();
        await using var provider = BuildProvider();
        var queryBus = provider.GetRequiredService<IQueryBus>();
        var query = new NonCacheableTestQuery("plain") { State = state };

        var first = await queryBus.SendAsync(query);
        state.Value = "v2";
        var second = await queryBus.SendAsync(query);

        Assert.AreEqual("plain:v1", first);
        Assert.AreEqual("plain:v2", second);
        Assert.AreEqual(2, state.Calls);
    }

    [TestMethod]
    public async Task Empty_cache_key_fails_clearly()
    {
        await using var provider = BuildProvider();
        var queryBus = provider.GetRequiredService<IQueryBus>();

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => queryBus.SendAsync(new EmptyKeyCacheableQuery()));

        StringAssert.Contains(exception.Message, "CacheKey");
    }

    [TestMethod]
    public void AddApplicationCaching_requires_AddApplicationCrosscutting_first()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddCache(settings => settings.UseRedis = false);

        var exception = Assert.ThrowsExactly<InvalidOperationException>(
            () => services.AddApplicationCaching());

        StringAssert.Contains(exception.Message, "AddApplicationCrosscutting");
    }

    [TestMethod]
    public async Task Cache_invalidation_runs_after_transaction_commit()
    {
        var recorder = new TransactionTestRecorder();
        var unitOfWork = new FakeTransactionalUnitOfWork(recorder);
        var cache = new OrderRecordingCacheService(recorder);
        await using var provider = BuildOrderedProvider(cache, unitOfWork);
        var commandBus = provider.GetRequiredService<ICommandBus>();

        var result = await commandBus.SendAsync(
            new TransactionalCacheInvalidatingCommand("ok") { Recorder = recorder });

        Assert.AreEqual("ok", result);
        CollectionAssert.AreEqual(
            new[] { "begin", "handler", "complete", "commit", "dispose", "invalidate:query:test" },
            recorder.Events.ToArray());
    }

    [TestMethod]
    public async Task Cache_invalidation_is_skipped_when_transaction_commit_fails()
    {
        var recorder = new TransactionTestRecorder();
        var unitOfWork = new FakeTransactionalUnitOfWork(recorder) { ThrowOnCommit = true };
        var cache = new OrderRecordingCacheService(recorder);
        await using var provider = BuildOrderedProvider(cache, unitOfWork);
        var commandBus = provider.GetRequiredService<ICommandBus>();

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => commandBus.SendAsync(
                new TransactionalCacheInvalidatingCommand("fail") { Recorder = recorder }));

        Assert.AreEqual("commit failure", exception.Message);
        CollectionAssert.AreEqual(
            new[] { "begin", "handler", "complete", "commit-failed", "tx-rollback", "rollback", "dispose" },
            recorder.Events.ToArray());
        Assert.IsFalse(recorder.Events.Any(item => item.StartsWith("invalidate:", StringComparison.Ordinal)));
    }

    [TestMethod]
    public async Task Cache_hit_skips_transaction_for_transactional_query()
    {
        var recorder = new TransactionTestRecorder();
        var unitOfWork = new FakeTransactionalUnitOfWork(recorder);
        var cache = new OrderRecordingCacheService(recorder);
        await using var provider = BuildOrderedProvider(cache, unitOfWork);
        var queryBus = provider.GetRequiredService<IQueryBus>();
        var state = new QueryExecutionState();
        var query = new TransactionalCacheableQuery("hit") { State = state };

        var first = await queryBus.SendAsync(query);
        var eventsAfterFirstCall = recorder.Events.Count;
        var second = await queryBus.SendAsync(query);

        Assert.AreEqual("hit:v1", first);
        Assert.AreEqual("hit:v1", second);
        Assert.AreEqual(1, state.Calls);
        Assert.AreEqual(eventsAfterFirstCall, recorder.Events.Count);
        CollectionAssert.AreEqual(
            new[] { "begin", "complete", "commit", "dispose" },
            recorder.Events.ToArray());
    }

    private static ServiceProvider BuildOrderedProvider(
        ICacheService cache,
        FakeTransactionalUnitOfWork unitOfWork)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton(cache);
        services.AddSingleton<ITransactionalUnitOfWork>(unitOfWork);
        services.AddApplicationCrosscutting(typeof(QueryCachingTests).Assembly);
        services.AddApplicationCaching();
        return services.BuildServiceProvider();
    }

    private static ServiceProvider BuildProvider(ICacheService? cache = null)
    {
        var services = new ServiceCollection();
        services.AddLogging();

        if (cache is null)
        {
            services.AddCache(settings => settings.UseRedis = false);
        }
        else
        {
            services.AddSingleton(cache);
        }

        services.AddApplicationCrosscutting(typeof(QueryCachingTests).Assembly);
        services.AddApplicationCaching();
        return services.BuildServiceProvider();
    }
}

public sealed class QueryExecutionState
{
    public int Calls { get; private set; }

    public string Value { get; set; } = "v1";

    public bool ThrowOnNextCall { get; set; }

    public string Execute(string marker)
    {
        Calls++;

        if (ThrowOnNextCall)
        {
            ThrowOnNextCall = false;
            throw new InvalidOperationException("handler failure");
        }

        return $"{marker}:{Value}";
    }
}

public sealed class RecordingCacheService : ICacheService
{
    public string? LastKey { get; private set; }

    public string[]? LastTags { get; private set; }

    public HybridCacheEntryOptions? LastOptions { get; private set; }

    public CancellationToken LastToken { get; private set; }

    public async ValueTask<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, ValueTask<T>> factory,
        HybridCacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken ct = default)
    {
        LastKey = key;
        LastOptions = options;
        LastTags = tags?.ToArray();
        LastToken = ct;
        return await factory(ct);
    }

    public ValueTask SetAsync<T>(
        string key,
        T value,
        HybridCacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken ct = default)
        => ValueTask.CompletedTask;

    public ValueTask RemoveAsync(string key, CancellationToken ct = default)
        => ValueTask.CompletedTask;

    public ValueTask RemoveByTagAsync(string tag, CancellationToken ct = default)
        => ValueTask.CompletedTask;
}

public sealed record CacheableTestQuery(string Marker)
    : IQuery<string>, IRequest<string>, ICacheableQuery
{
    public string CacheKey => $"query:test:{Marker}";

    public IReadOnlyCollection<string> CacheTags { get; init; } = ["query:test"];

    public HybridCacheEntryOptions? EntryOptions { get; init; }

    public QueryExecutionState State { get; init; } = new();
}

public sealed class CacheableTestQueryHandler : IRequestHandler<CacheableTestQuery, string>
{
    public Task<string> Handle(CacheableTestQuery request, CancellationToken ct)
        => Task.FromResult(request.State.Execute(request.Marker));
}

public sealed record CacheInvalidatingTestCommand(string Marker)
    : ICommand<string>, IRequest<string>, ICacheInvalidatingRequest
{
    public IReadOnlyCollection<string> CacheTags { get; init; } = ["query:test"];

    public bool Throw { get; init; }

    public QueryExecutionState State { get; init; } = new();
}

public sealed class CacheInvalidatingTestCommandHandler : IRequestHandler<CacheInvalidatingTestCommand, string>
{
    public Task<string> Handle(CacheInvalidatingTestCommand request, CancellationToken ct)
    {
        if (request.Throw)
        {
            throw new InvalidOperationException("command failure");
        }

        request.State.Value = "updated";
        return Task.FromResult("ok");
    }
}

public sealed record NonCacheableTestQuery(string Marker) : IQuery<string>, IRequest<string>
{
    public QueryExecutionState State { get; init; } = new();
}

public sealed class NonCacheableTestQueryHandler : IRequestHandler<NonCacheableTestQuery, string>
{
    public Task<string> Handle(NonCacheableTestQuery request, CancellationToken ct)
        => Task.FromResult(request.State.Execute(request.Marker));
}

public sealed record EmptyKeyCacheableQuery : IQuery<string>, IRequest<string>, ICacheableQuery
{
    public string CacheKey => " ";

    public IReadOnlyCollection<string> CacheTags => [];
}

public sealed class EmptyKeyCacheableQueryHandler : IRequestHandler<EmptyKeyCacheableQuery, string>
{
    public Task<string> Handle(EmptyKeyCacheableQuery request, CancellationToken ct)
        => Task.FromResult("x");
}

public sealed class OrderRecordingCacheService(TransactionTestRecorder recorder) : ICacheService
{
    private readonly Dictionary<string, object?> values = [];

    public async ValueTask<T> GetOrCreateAsync<T>(
        string key,
        Func<CancellationToken, ValueTask<T>> factory,
        HybridCacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken ct = default)
    {
        if (values.TryGetValue(key, out var cached))
        {
            return (T)cached!;
        }

        var value = await factory(ct);
        values[key] = value;
        return value;
    }

    public ValueTask SetAsync<T>(
        string key,
        T value,
        HybridCacheEntryOptions? options = null,
        IEnumerable<string>? tags = null,
        CancellationToken ct = default)
    {
        values[key] = value;
        return ValueTask.CompletedTask;
    }

    public ValueTask RemoveAsync(string key, CancellationToken ct = default)
    {
        values.Remove(key);
        return ValueTask.CompletedTask;
    }

    public ValueTask RemoveByTagAsync(string tag, CancellationToken ct = default)
    {
        recorder.Add($"invalidate:{tag}");
        return ValueTask.CompletedTask;
    }
}

public sealed record TransactionalCacheInvalidatingCommand(string Marker)
    : ICommand<string>, IRequest<string>, ITransactionalRequest, ICacheInvalidatingRequest
{
    public IReadOnlyCollection<string> CacheTags { get; init; } = ["query:test"];

    public TransactionTestRecorder? Recorder { get; init; }
}

public sealed class TransactionalCacheInvalidatingCommandHandler
    : IRequestHandler<TransactionalCacheInvalidatingCommand, string>
{
    public Task<string> Handle(TransactionalCacheInvalidatingCommand request, CancellationToken ct)
    {
        request.Recorder?.Add("handler");
        return Task.FromResult("ok");
    }
}

public sealed record TransactionalCacheableQuery(string Marker)
    : IQuery<string>, IRequest<string>, ICacheableQuery, ITransactionalRequest
{
    public string CacheKey => $"query:test:transactional:{Marker}";

    public IReadOnlyCollection<string> CacheTags { get; init; } = ["query:test"];

    public QueryExecutionState State { get; init; } = new();
}

public sealed class TransactionalCacheableQueryHandler : IRequestHandler<TransactionalCacheableQuery, string>
{
    public Task<string> Handle(TransactionalCacheableQuery request, CancellationToken ct)
        => Task.FromResult(request.State.Execute(request.Marker));
}
