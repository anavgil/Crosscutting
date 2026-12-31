using Crosscutting.Application.Messaging;
using Crosscutting.Base.DependencyInjection;
using Crosscutting.Common.Exceptions;
using Crosscutting.Persistence.Abstractions.Repositories;
using Crosscutting.Persistence.Abstractions.UoW;
using Crosscutting.Persistence.DependencyInjection;
using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Crosscutting.Tests;

[TestClass]
public sealed class TransactionalPipelineTests
{
    [TestMethod]
    public async Task Transactional_request_commits_after_handler_and_completes_with_same_token()
    {
        var recorder = new TransactionTestRecorder();
        var unitOfWork = new FakeTransactionalUnitOfWork(recorder);
        await using var provider = BuildProvider(unitOfWork);
        var commandBus = provider.GetRequiredService<ICommandBus>();
        using var cts = new CancellationTokenSource();

        var result = await commandBus.SendAsync(
            new TransactionalTestCommand("commit") { Recorder = recorder },
            cts.Token);

        Assert.AreEqual("handled:commit", result);
        CollectionAssert.AreEqual(
            new[] { "begin", "handler:commit", "complete", "commit", "dispose" },
            recorder.Events.ToArray());
        Assert.AreEqual(cts.Token, unitOfWork.BeginToken);
        Assert.AreEqual(cts.Token, recorder.LastHandlerToken);
        Assert.AreEqual(cts.Token, unitOfWork.CompleteToken);
        Assert.AreEqual(cts.Token, unitOfWork.CommitToken);
    }

    [TestMethod]
    public async Task Handler_failure_rolls_back_transaction_and_unit_of_work()
    {
        var recorder = new TransactionTestRecorder();
        var unitOfWork = new FakeTransactionalUnitOfWork(recorder);
        await using var provider = BuildProvider(unitOfWork);
        var commandBus = provider.GetRequiredService<ICommandBus>();

        var exception = await Assert.ThrowsExactlyAsync<InvalidOperationException>(
            () => commandBus.SendAsync(new TransactionalTestCommand("rollback", ShouldThrow: true) { Recorder = recorder }));

        Assert.AreEqual("handler failure", exception.Message);
        CollectionAssert.AreEqual(
            new[] { "begin", "handler:rollback", "tx-rollback", "rollback", "dispose" },
            recorder.Events.ToArray());
        Assert.IsFalse(recorder.Events.Contains("complete"));
        Assert.IsFalse(recorder.Events.Contains("commit"));
        Assert.AreEqual(CancellationToken.None, unitOfWork.TransactionRollbackToken);
        Assert.AreEqual(CancellationToken.None, unitOfWork.RollbackToken);
    }

    [TestMethod]
    public async Task Cancellation_during_handler_rolls_back_and_propagates_cancellation()
    {
        var recorder = new TransactionTestRecorder();
        var unitOfWork = new FakeTransactionalUnitOfWork(recorder);
        await using var provider = BuildProvider(unitOfWork);
        var commandBus = provider.GetRequiredService<ICommandBus>();
        using var cts = new CancellationTokenSource();

        var sendTask = commandBus.SendAsync(
            new TransactionalTestCommand("cancel", ObserveCancellation: true) { Recorder = recorder },
            cts.Token);
        await Task.Delay(30);
        cts.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() => sendTask);
        CollectionAssert.AreEqual(
            new[] { "begin", "handler:cancel", "tx-rollback", "rollback", "dispose" },
            recorder.Events.ToArray());
        Assert.AreEqual(cts.Token, unitOfWork.BeginToken);
        Assert.AreEqual(CancellationToken.None, unitOfWork.TransactionRollbackToken);
    }

    [TestMethod]
    public async Task Non_transactional_request_does_not_open_transaction()
    {
        var recorder = new TransactionTestRecorder();
        var unitOfWork = new FakeTransactionalUnitOfWork(recorder);
        await using var provider = BuildProvider(unitOfWork);
        var commandBus = provider.GetRequiredService<ICommandBus>();

        var result = await commandBus.SendAsync(new MediatRTests.TestCommand(2));

        Assert.AreEqual(4, result);
        Assert.AreEqual(0, recorder.Events.Count);
    }

    [TestMethod]
    public async Task Validation_runs_before_transaction_begins()
    {
        var recorder = new TransactionTestRecorder();
        var unitOfWork = new FakeTransactionalUnitOfWork(recorder);
        await using var provider = BuildProvider(unitOfWork);
        var commandBus = provider.GetRequiredService<ICommandBus>();

        await Assert.ThrowsExactlyAsync<CustomValidationException>(
            () => commandBus.SendAsync(new ValidatedTransactionalCommand("") { Recorder = recorder }));

        Assert.AreEqual(0, recorder.Events.Count);
    }

    [TestMethod]
    public async Task Nested_transactional_requests_execute_in_behavior_order()
    {
        var recorder = new TransactionTestRecorder();
        var unitOfWork = new FakeTransactionalUnitOfWork(recorder);
        await using var provider = BuildProvider(unitOfWork);
        var commandBus = provider.GetRequiredService<ICommandBus>();

        var result = await commandBus.SendAsync(new OuterTransactionalCommand { Recorder = recorder });

        Assert.AreEqual("inner", result);
        CollectionAssert.AreEqual(
            new[]
            {
                "begin",
                "handler:outer",
                "begin",
                "handler:inner",
                "complete",
                "commit",
                "dispose",
                "handler:outer-after-inner",
                "complete",
                "commit",
                "dispose"
            },
            recorder.Events.ToArray());
    }

    [TestMethod]
    public async Task Transactional_request_without_unit_of_work_registration_fails_clearly()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplicationCrosscutting(typeof(TransactionalPipelineTests).Assembly);
        await using var provider = services.BuildServiceProvider();
        var commandBus = provider.GetRequiredService<ICommandBus>();

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => commandBus.SendAsync(new TransactionalTestCommand("missing")));

        StringAssert.Contains(exception.Message, "ITransactionalUnitOfWork");
    }

    [TestMethod]
    public void Persistence_layer_registers_same_instance_as_unit_of_work_and_transactional_unit_of_work()
    {
        var services = new ServiceCollection();
        services.AddDbContext<TransactionTestContext>(options => options.UseInMemoryDatabase(Guid.NewGuid().ToString()));
        services.ConfigurePersistenceLayer<TransactionTestContext>();
        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
        var transactionalUnitOfWork = scope.ServiceProvider.GetRequiredService<ITransactionalUnitOfWork>();
        var typedUnitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork<TransactionTestContext>>();
        var typedTransactionalUnitOfWork = scope.ServiceProvider.GetRequiredService<ITransactionalUnitOfWork<TransactionTestContext>>();

        Assert.AreSame(unitOfWork, transactionalUnitOfWork);
        Assert.AreSame(unitOfWork, typedUnitOfWork);
        Assert.AreSame(unitOfWork, typedTransactionalUnitOfWork);
    }

    private static ServiceProvider BuildProvider(FakeTransactionalUnitOfWork unitOfWork)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<ITransactionalUnitOfWork>(unitOfWork);
        services.AddApplicationCrosscutting(typeof(TransactionalPipelineTests).Assembly);
        return services.BuildServiceProvider();
    }
}

public sealed class TransactionTestRecorder
{
    private readonly object gate = new();
    private readonly List<string> events = [];

    public IReadOnlyList<string> Events
    {
        get
        {
            lock (gate)
            {
                return [.. events];
            }
        }
    }

    public CancellationToken? LastHandlerToken { get; private set; }

    public void Add(string value)
    {
        lock (gate)
        {
            events.Add(value);
        }
    }

    public void SetHandlerToken(CancellationToken token)
    {
        LastHandlerToken = token;
    }
}

public sealed class FakeTransactionalUnitOfWork(TransactionTestRecorder recorder) : ITransactionalUnitOfWork
{
    private readonly TransactionTestRecorder recorder = recorder;

    public CancellationToken BeginToken { get; private set; }
    public CancellationToken CompleteToken { get; private set; }
    public CancellationToken CommitToken { get; private set; }
    public CancellationToken RollbackToken { get; private set; }
    public CancellationToken TransactionRollbackToken { get; private set; }
    public bool ThrowOnCommit { get; set; }

    public Task<IUnitOfWorkTransaction> BeginTransactionAsync(CancellationToken cancellationToken = default)
    {
        BeginToken = cancellationToken;
        recorder.Add("begin");
        return Task.FromResult<IUnitOfWorkTransaction>(new FakeTransaction(this));
    }

    public Task CompleteAsync(CancellationToken cancellationToken = default)
    {
        CompleteToken = cancellationToken;
        recorder.Add("complete");
        return Task.CompletedTask;
    }

    public void Rollback()
    {
        recorder.Add("rollback-sync");
    }

    public Task RollbackAsync(CancellationToken cancellationToken = default)
    {
        RollbackToken = cancellationToken;
        recorder.Add("rollback");
        return Task.CompletedTask;
    }

    public IRepository<TEntity> GetRepository<TEntity>() where TEntity : class, new()
        => throw new NotSupportedException();

    public void Dispose()
    {
    }

    private sealed class FakeTransaction(FakeTransactionalUnitOfWork owner) : IUnitOfWorkTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken = default)
        {
            if (owner.ThrowOnCommit)
            {
                owner.recorder.Add("commit-failed");
                throw new InvalidOperationException("commit failure");
            }

            owner.CommitToken = cancellationToken;
            owner.recorder.Add("commit");
            return Task.CompletedTask;
        }

        public Task RollbackAsync(CancellationToken cancellationToken = default)
        {
            owner.TransactionRollbackToken = cancellationToken;
            owner.recorder.Add("tx-rollback");
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync()
        {
            owner.recorder.Add("dispose");
            return ValueTask.CompletedTask;
        }
    }
}

public sealed record TransactionalTestCommand(
    string Marker,
    bool ShouldThrow = false,
    bool ObserveCancellation = false)
    : ICommand<string>, IRequest<string>, ITransactionalRequest
{
    public TransactionTestRecorder? Recorder { get; init; }
}

public sealed class TransactionalTestCommandHandler : IRequestHandler<TransactionalTestCommand, string>
{
    public async Task<string> Handle(TransactionalTestCommand request, CancellationToken cancellationToken)
    {
        request.Recorder?.Add($"handler:{request.Marker}");
        request.Recorder?.SetHandlerToken(cancellationToken);

        if (request.ObserveCancellation)
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
        }

        if (request.ShouldThrow)
        {
            throw new InvalidOperationException("handler failure");
        }

        return $"handled:{request.Marker}";
    }
}

public sealed record ValidatedTransactionalCommand(string Name)
    : ICommand<int>, IRequest<int>, ITransactionalRequest
{
    public TransactionTestRecorder? Recorder { get; init; }
}

public sealed class ValidatedTransactionalCommandHandler : IRequestHandler<ValidatedTransactionalCommand, int>
{
    public Task<int> Handle(ValidatedTransactionalCommand request, CancellationToken cancellationToken)
        => Task.FromResult(request.Name.Length);
}

public sealed class ValidatedTransactionalCommandValidator : AbstractValidator<ValidatedTransactionalCommand>
{
    public ValidatedTransactionalCommandValidator()
    {
        RuleFor(command => command.Name).NotEmpty().WithMessage("Name is required.");
    }
}

public sealed record OuterTransactionalCommand
    : ICommand<string>, IRequest<string>, ITransactionalRequest
{
    public TransactionTestRecorder? Recorder { get; init; }
}

public sealed class OuterTransactionalCommandHandler(ICommandBus commandBus)
    : IRequestHandler<OuterTransactionalCommand, string>
{
    public async Task<string> Handle(OuterTransactionalCommand request, CancellationToken cancellationToken)
    {
        request.Recorder?.Add("handler:outer");
        var inner = await commandBus.SendAsync(
            new InnerTransactionalCommand { Recorder = request.Recorder },
            cancellationToken);
        request.Recorder?.Add("handler:outer-after-inner");
        return inner;
    }
}

public sealed record InnerTransactionalCommand
    : ICommand<string>, IRequest<string>, ITransactionalRequest
{
    public TransactionTestRecorder? Recorder { get; init; }
}

public sealed class InnerTransactionalCommandHandler : IRequestHandler<InnerTransactionalCommand, string>
{
    public Task<string> Handle(InnerTransactionalCommand request, CancellationToken cancellationToken)
    {
        request.Recorder?.Add("handler:inner");
        return Task.FromResult("inner");
    }
}

public sealed class TransactionTestContext(DbContextOptions<TransactionTestContext> options) : DbContext(options)
{
}
