using System.Reflection;
using Crosscutting.Application.Messaging;
using Crosscutting.Base.DependencyInjection;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Crosscutting.Tests;

[TestClass]
public sealed class MediatRTests
{
    [TestMethod]
    public async Task Valid_command_query_event_pass_host_startup()
    {
        var host = Host.CreateDefaultBuilder()
            .ConfigureServices(services => services.AddApplicationCrosscutting(typeof(MediatRTests).Assembly))
            .Build();

        await host.StartAsync();

        var commandBus = host.Services.GetRequiredService<ICommandBus>();
        var queryBus = host.Services.GetRequiredService<IQueryBus>();
        var eventBus = host.Services.GetRequiredService<IEventBus>();

        Assert.AreEqual(4, await commandBus.SendAsync(new TestCommand(2)));
        Assert.AreEqual(6, await queryBus.SendAsync(new TestQuery(3)));
        await eventBus.PublishAsync(new TestEvent());

        await host.StopAsync();
    }

    [TestMethod]
    public async Task Scoped_handler_dependency_passes_host_startup()
    {
        var host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddScoped<ScopedTestDependency>();
                services.AddApplicationCrosscutting(typeof(MediatRTests).Assembly);
            })
            .Build();

        await host.StartAsync();
        var commandBus = host.Services.GetRequiredService<ICommandBus>();

        Assert.AreEqual(8, await commandBus.SendAsync(new ScopedTestCommand()));

        await host.StopAsync();
    }

    [TestMethod]
    public void Missing_handler_is_reported_by_validator()
    {
        var validatorType = typeof(ICommandBus).Assembly
            .GetType("Crosscutting.Application.Messaging.MediatR.MediatRMessageContractValidator");
        Assert.IsNotNull(validatorType);

        var services = new ServiceCollection();
        using var provider = services.BuildServiceProvider();
        var validator = Activator.CreateInstance(
            validatorType,
            new object[] { typeof(MediatRTests).Assembly, services });
        Assert.IsNotNull(validator);

        var method = validatorType.GetMethod("ValidateCommandsAndQueries", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic);
        Assert.IsNotNull(method);

        var exception = Assert.ThrowsExactly<TargetInvocationException>(() =>
            method.Invoke(null, new object[] { typeof(BadTestCommand), services }));

        Assert.IsInstanceOfType<InvalidOperationException>(exception.InnerException);
    }

    public sealed record TestCommand(int Value) : ICommand<int>, IRequest<int>;

    public sealed class TestCommandHandler : IRequestHandler<TestCommand, int>
    {
        public Task<int> Handle(TestCommand request, CancellationToken ct) => Task.FromResult(request.Value * 2);
    }

    public sealed record TestQuery(int Value) : IQuery<int>, IRequest<int>;

    public sealed class TestQueryHandler : IRequestHandler<TestQuery, int>
    {
        public Task<int> Handle(TestQuery request, CancellationToken ct) => Task.FromResult(request.Value * 2);
    }

    public sealed record TestEvent : IEvent, INotification;

    public sealed class TestEventHandler : INotificationHandler<TestEvent>
    {
        public Task Handle(TestEvent notification, CancellationToken ct) => Task.CompletedTask;
    }

    public sealed record ScopedTestCommand : ICommand<int>, IRequest<int>;

    public sealed class ScopedTestDependency
    {
        public int Value => 8;
    }

    public sealed class ScopedTestCommandHandler(ScopedTestDependency dependency)
        : IRequestHandler<ScopedTestCommand, int>
    {
        public Task<int> Handle(ScopedTestCommand request, CancellationToken ct)
            => Task.FromResult(dependency.Value);
    }

    public abstract record BadTestCommand : ICommand<int>, IRequest<int>;
}
