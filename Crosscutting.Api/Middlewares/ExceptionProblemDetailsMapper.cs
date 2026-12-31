using Crosscutting.Api.Middlewares;
using Crosscutting.Common.Exceptions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace Crosscutting.Api.Middlewares;

public static class ExceptionProblemDetailsMapper
{
    private const string ValidationTitle = "One or more validation errors occurred.";

    public static ProblemDetails Map(HttpContext httpContext, Exception exception)
    {
        var statusCode = GetStatusCode(exception);
        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = GetTitle(exception, statusCode),
            Type = GetType(exception, statusCode),
            Detail = exception.Message,
            Instance = $"{httpContext.Request.Method} {httpContext.Request.Path}"
        };

        if (exception is CustomValidationException validationException)
        {
            problemDetails.Title = ValidationTitle;
            problemDetails.Type = "https://tools.ietf.org/html/rfc7231#section-6.5.1";
            problemDetails.Extensions.Add("errors", validationException.Errors
                .Select(error => new ValidationProblemItem(error.Property, error.Error, error.Severity))
                .ToArray());
        }

        var correlationId = CorrelationIdMiddleware.GetCorrelationId(httpContext);

        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            problemDetails.Extensions.Add("correlationId", correlationId);
        }

        problemDetails.Extensions.TryAdd("traceId", httpContext.TraceIdentifier);

        return problemDetails;
    }

    public static int GetStatusCode(Exception exception) => exception switch
    {
        BadHttpRequestException => StatusCodes.Status400BadRequest,
        CustomValidationException => StatusCodes.Status400BadRequest,
        UnauthorizedException => StatusCodes.Status401Unauthorized,
        ForbiddenException => StatusCodes.Status403Forbidden,
        NotFoundException => StatusCodes.Status404NotFound,
        ConflictException => StatusCodes.Status409Conflict,
        ServiceUnavailableException => StatusCodes.Status503ServiceUnavailable,
        ArgumentException => StatusCodes.Status400BadRequest,
        InvalidOperationException => StatusCodes.Status409Conflict,
        _ => StatusCodes.Status500InternalServerError
    };

    private static string GetTitle(Exception exception, int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "Bad request",
        StatusCodes.Status401Unauthorized => "Unauthorized",
        StatusCodes.Status403Forbidden => "Forbidden",
        StatusCodes.Status404NotFound => "Resource not found",
        StatusCodes.Status409Conflict => "Conflict",
        StatusCodes.Status503ServiceUnavailable => "Service unavailable",
        _ => "An unexpected error occurred"
    };

    private static string GetType(Exception exception, int statusCode) => statusCode switch
    {
        StatusCodes.Status400BadRequest => "https://tools.ietf.org/html/rfc7231#section-6.5.1",
        StatusCodes.Status401Unauthorized => "https://tools.ietf.org/html/rfc7235#section-3.1",
        StatusCodes.Status403Forbidden => "https://tools.ietf.org/html/rfc7231#section-6.5.3",
        StatusCodes.Status404NotFound => "https://tools.ietf.org/html/rfc7231#section-6.5.4",
        StatusCodes.Status409Conflict => "https://tools.ietf.org/html/rfc7231#section-6.5.8",
        StatusCodes.Status503ServiceUnavailable => "https://tools.ietf.org/html/rfc7231#section-6.6.4",
        _ => "https://tools.ietf.org/html/rfc7231#section-6.6.1"
    };

    private sealed record ValidationProblemItem(string Property, string Error, string Severity);
}
