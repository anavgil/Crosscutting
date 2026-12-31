using Crosscutting.Application.Dtos;

namespace Crosscutting.Application.Messages.Base;

/// <summary>
/// Factory helpers for consistent API response envelopes.
/// </summary>
public static class ApiResponses
{
    public static ApiResponseBase<T> Success<T>(T? data) where T : class?
        => new()
        {
            IsSuccess = true,
            Data = data,
            ErrorMessages = []
        };

    public static ApiResponseBase<T> Failure<T>(params ApiError[] errors) where T : class?
    {
        ArgumentNullException.ThrowIfNull(errors);

        return new()
        {
            IsSuccess = false,
            ErrorMessages = [.. errors]
        };
    }

    public static ApiResponseBaseScalar<T> SuccessScalar<T>(T? data) where T : struct
        => new()
        {
            IsSuccess = true,
            Data = data,
            ErrorMessages = []
        };

    public static ApiResponseBaseScalar<T> FailureScalar<T>(params ApiError[] errors) where T : struct
    {
        ArgumentNullException.ThrowIfNull(errors);

        return new()
        {
            IsSuccess = false,
            ErrorMessages = [.. errors]
        };
    }

    public static ApiResponseBasePaged<IReadOnlyList<T?>> Paged<T>(
        IEnumerable<T?> items,
        int pageNumber,
        int pageSize,
        int totalCount)
        where T : class?
    {
        var paged = PagedResult<T>.Create(items, pageNumber, pageSize, totalCount);
        return FromPaged(paged);
    }

    public static ApiResponseBasePaged<IReadOnlyList<T?>> FromPaged<T>(IPagedResult<T> paged) where T : class?
    {
        ArgumentNullException.ThrowIfNull(paged);

        return new()
        {
            IsSuccess = true,
            Data = paged.Items,
            ErrorMessages = [],
            PageNumber = paged.PageNumber,
            TotalPages = paged.TotalPages,
            IsFirstPage = paged.IsFirstPage,
            IsLastPage = paged.IsLastPage,
            Count = paged.Count
        };
    }

    public static ApiResponseBasePaged<IReadOnlyList<T?>> FailurePaged<T>(params ApiError[] errors) where T : class?
    {
        ArgumentNullException.ThrowIfNull(errors);

        return new()
        {
            IsSuccess = false,
            Data = [],
            ErrorMessages = [.. errors]
        };
    }
}
