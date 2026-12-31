using System.Reflection;
using Crosscutting.Common.Exceptions;
using Crosscutting.Common.Results;
using FluentResults;
using FluentValidation;
using FluentValidation.Results;
using MediatR;

namespace Crosscutting.Application.Behaviours;

internal sealed class ValidationPipelineBehavior<TRequest, TResponse>(
    IEnumerable<IValidator<TRequest>> validators)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : class
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        ValidationFailure[] validationFailures = await ValidateAsync(request, cancellationToken);

        if (validationFailures.Length == 0)
        {
            return await next();
        }

        if (TryCreateValidationResult(validationFailures, out var fluentResult))
        {
            return fluentResult!;
        }


        //var arr = errors.Select(x => $"{Environment.NewLine} -- {x.PropertyName}: {x.ErrorMessage} Severity: {x.Severity.ToString()}");
        var errorsItemCollection = validationFailures.Select(v => new ValidationErrorExceptionItem
        {
            Property = v.PropertyName,
            Error = v.ErrorMessage,
            Severity = v.Severity.ToString()
        });

        //throw new ValidationException(validationFailures);
        throw new CustomValidationException(errorsItemCollection);
    }

    private bool TryCreateValidationResult(ValidationFailure[] validationFailures, out TResponse? result)
    {
        var responseType = typeof(TResponse);

        var errors = validationFailures
            .GroupBy(failure => failure.PropertyName, StringComparer.Ordinal)
            .ToDictionary(
                group => group.Key,
                group => group.Select(failure => failure.ErrorMessage).Distinct().ToArray(),
                StringComparer.Ordinal);

        var validationError = new ValidationResultError(
            "One or more validation errors occurred.",
            errors);

        if (responseType == typeof(Result))
        {
            result = (TResponse)(object)Result.Fail(validationError);
            return true;
        }

        if (responseType.IsGenericType &&
            responseType.GetGenericTypeDefinition() == typeof(Result<>))
        {
            var valueType = responseType.GetGenericArguments()[0];
            var failMethod = typeof(Result)
                .GetMethods(BindingFlags.Public | BindingFlags.Static)
                .Single(method =>
                    method.Name == nameof(Result.Fail) &&
                    method.IsGenericMethodDefinition &&
                    method.GetParameters().Length == 1 &&
                    method.GetParameters()[0].ParameterType == typeof(IError));

            var genericFail = failMethod.MakeGenericMethod(valueType);
            result = (TResponse)genericFail.Invoke(null, [validationError])!;
            return true;
        }

        result = default;
        return false;
    }

    private async Task<ValidationFailure[]> ValidateAsync(TRequest request, CancellationToken cancellationToken)
    {
        if (!validators.Any())
        {
            return [];
        }

        var context = new ValidationContext<TRequest>(request);

        ValidationResult[] validationResults = await Task.WhenAll(
                            validators.Select(validator => validator.ValidateAsync(context, cancellationToken))).ConfigureAwait(false);

        ValidationFailure[] validationFailures = [.. validationResults
            .Where(validationResult => !validationResult.IsValid)
            .SelectMany(validationResult => validationResult.Errors)];

        return validationFailures;
    }

    //private static ValidationError CreateValidationError(ValidationFailure[] validationFailures) =>
    //    new(validationFailures.Select(f => Error.Problem(f.ErrorCode, f.ErrorMessage)).ToArray());
}
