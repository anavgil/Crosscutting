using Crosscutting.Api.Middlewares;
using Crosscutting.Common.Results;
using FluentResults;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Crosscutting.Api.Middlewares;

public static class FluentResultsProblemDetailsMapper
{
    public static int GetStatusCode(IResultBase result)
    {
        ArgumentNullException.ThrowIfNull(result);

        if (result.IsSuccess)
        {
            return StatusCodes.Status200OK;
        }

        foreach (var error in result.Errors)
        {
            var status = GetStatusCode(error);
            if (status != StatusCodes.Status500InternalServerError)
            {
                return status;
            }
        }

        return StatusCodes.Status500InternalServerError;
    }

    public static ProblemDetails Map(HttpContext httpContext, IResultBase result)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(result);

        var statusCode = GetStatusCode(result);
        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = GetTitle(statusCode),
            Type = GetType(statusCode),
            Detail = result.Errors.FirstOrDefault()?.Message,
            Instance = $"{httpContext.Request.Method} {httpContext.Request.Path}"
        };

        var validationError = result.Errors.OfType<ValidationResultError>().FirstOrDefault();
        if (validationError is not null)
        {
            problemDetails.Extensions["errors"] = validationError.Errors;
        }

        var correlationId = CorrelationIdMiddleware.GetCorrelationId(httpContext);
        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            problemDetails.Extensions["correlationId"] = correlationId;
        }

        problemDetails.Extensions["traceId"] = httpContext.TraceIdentifier;
        return problemDetails;
    }

    private static int GetStatusCode(IError error) => error switch
    {
        NotFoundResultError => StatusCodes.Status404NotFound,
        ConflictResultError => StatusCodes.Status409Conflict,
        ForbiddenResultError => StatusCodes.Status403Forbidden,
        UnauthorizedResultError => StatusCodes.Status401Unauthorized,
        ValidationResultError => StatusCodes.Status400BadRequest,
        UnavailableResultError => StatusCodes.Status503ServiceUnavailable,
        _ => StatusCodes.Status500InternalServerError
    };

    private static string GetTitle(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "Bad request",
        StatusCodes.Status401Unauthorized => "Unauthorized",
        StatusCodes.Status403Forbidden => "Forbidden",
        StatusCodes.Status404NotFound => "Resource not found",
        StatusCodes.Status409Conflict => "Conflict",
        StatusCodes.Status503ServiceUnavailable => "Service unavailable",
        _ => "An unexpected error occurred"
    };

    private static string GetType(int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "https://tools.ietf.org/html/rfc7231#section-6.5.1",
        StatusCodes.Status401Unauthorized => "https://tools.ietf.org/html/rfc7235#section-3.1",
        StatusCodes.Status403Forbidden => "https://tools.ietf.org/html/rfc7231#section-6.5.3",
        StatusCodes.Status404NotFound => "https://tools.ietf.org/html/rfc7231#section-6.5.4",
        StatusCodes.Status409Conflict => "https://tools.ietf.org/html/rfc7231#section-6.5.8",
        StatusCodes.Status503ServiceUnavailable => "https://tools.ietf.org/html/rfc7231#section-6.6.4",
        _ => "https://tools.ietf.org/html/rfc7231#section-6.6.1"
    };
}
