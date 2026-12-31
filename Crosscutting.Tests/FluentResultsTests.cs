using Crosscutting.Api.Middlewares;
using Crosscutting.Application.Messaging;
using Crosscutting.Base.DependencyInjection;
using Crosscutting.Common.Results;
using FluentResults;
using FluentValidation;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Crosscutting.Tests;

[TestClass]
public sealed class FluentResultsTests
{
    [TestMethod]
    public async Task Validation_returns_Result_failure_instead_of_exception()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddValidatorsFromAssembly(typeof(FluentResultsTests).Assembly);
        services.AddApplicationCrosscutting(typeof(FluentResultsTests).Assembly);

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var bus = scope.ServiceProvider.GetRequiredService<ICommandBus>();

        var result = await bus.SendAsync(new ResultValidationCommand(""));

        Assert.IsTrue(result.IsFailed);
        Assert.IsInstanceOfType<ValidationResultError>(result.Errors.Single());
    }

    [TestMethod]
    public async Task Validation_returns_typed_Result_failure()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddValidatorsFromAssembly(typeof(FluentResultsTests).Assembly);
        services.AddApplicationCrosscutting(typeof(FluentResultsTests).Assembly);

        await using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var bus = scope.ServiceProvider.GetRequiredService<IQueryBus>();

        var result = await bus.SendAsync(new TypedResultValidationQuery(""));

        Assert.IsTrue(result.IsFailed);
        Assert.IsInstanceOfType<ValidationResultError>(result.Errors.Single());
    }

    [TestMethod]
    public void FluentResults_mapper_returns_stable_status_and_validation_metadata()
    {
        var context = new DefaultHttpContext();
        context.Request.Method = "POST";
        context.Request.Path = "/products";

        var validation = ResultErrorFactory.Validation(
            "Validation failed",
            new Dictionary<string, string[]>(StringComparer.Ordinal)
            {
                ["Name"] = ["Name is required"]
            });

        var result = Result.Fail<Guid>(validation);
        var problem = FluentResultsProblemDetailsMapper.Map(context, result);

        Assert.AreEqual(StatusCodes.Status400BadRequest, problem.Status);
        Assert.AreEqual("Bad request", problem.Title);
        Assert.IsTrue(problem.Extensions.ContainsKey("errors"));

        var notFound = Result.Fail<Guid>(ResultErrorFactory.NotFound("Product missing"));
        Assert.AreEqual(StatusCodes.Status404NotFound,
            FluentResultsProblemDetailsMapper.GetStatusCode(notFound));
    }
}

public sealed record ResultValidationCommand(string Name)
    : ICommand<Result>, IRequest<Result>;

public sealed class ResultValidationCommandHandler
    : IRequestHandler<ResultValidationCommand, Result>
{
    public Task<Result> Handle(ResultValidationCommand request, CancellationToken ct)
        => Task.FromResult(Result.Ok());
}

public sealed class ResultValidationCommandValidator : AbstractValidator<ResultValidationCommand>
{
    public ResultValidationCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty();
    }
}

public sealed record TypedResultValidationQuery(string Name)
    : IQuery<Result<Guid>>, IRequest<Result<Guid>>;

public sealed class TypedResultValidationQueryHandler
    : IRequestHandler<TypedResultValidationQuery, Result<Guid>>
{
    public Task<Result<Guid>> Handle(TypedResultValidationQuery request, CancellationToken ct)
        => Task.FromResult(Result.Ok(Guid.Empty));
}

public sealed class TypedResultValidationQueryValidator : AbstractValidator<TypedResultValidationQuery>
{
    public TypedResultValidationQueryValidator()
    {
        RuleFor(x => x.Name).NotEmpty();
    }
}
