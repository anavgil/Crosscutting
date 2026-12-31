using Crosscutting.Application.Messages.Base;
using Microsoft.Extensions.Options;

namespace Crosscutting.Application.Validations;

public sealed class ApiPagingOptionsValidator : IValidateOptions<ApiPagingOptions>
{
    public ValidateOptionsResult Validate(string? name, ApiPagingOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        if (options.DefaultPageSize < 1)
        {
            return ValidateOptionsResult.Fail("ApiPagingOptions.DefaultPageSize must be greater than or equal to 1.");
        }

        if (options.MaxPageSize is < 1 or > 1000)
        {
            return ValidateOptionsResult.Fail("ApiPagingOptions.MaxPageSize must be between 1 and 1000.");
        }

        if (options.DefaultPageSize > options.MaxPageSize)
        {
            return ValidateOptionsResult.Fail("ApiPagingOptions.DefaultPageSize must not exceed MaxPageSize.");
        }

        return ValidateOptionsResult.Success;
    }
}
