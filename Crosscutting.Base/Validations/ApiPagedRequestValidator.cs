using Crosscutting.Application.Messages.Base;
using FluentValidation;

namespace Crosscutting.Application.Validations;

public sealed class ApiPagedRequestValidator : AbstractValidator<ApiPagedRequest>
{
    public ApiPagedRequestValidator() : this(new ApiPagingOptions())
    {
    }

    public ApiPagedRequestValidator(ApiPagingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        RuleFor(request => request.Index)
            .GreaterThanOrEqualTo(1)
            .WithMessage("Index must be greater than or equal to 1.");

        RuleFor(request => request.PageSize)
            .GreaterThanOrEqualTo(1)
            .LessThanOrEqualTo(options.MaxPageSize)
            .WithMessage($"PageSize must be between 1 and {options.MaxPageSize}.");
    }
}
