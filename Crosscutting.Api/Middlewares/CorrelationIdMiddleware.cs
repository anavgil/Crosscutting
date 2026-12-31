using System.Diagnostics;
using Crosscutting.Api.Options;
using Crosscutting.Common.Correlation;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Serilog.Context;

namespace Crosscutting.Api.Middlewares;

public sealed class CorrelationIdMiddleware(RequestDelegate next, IOptions<CorrelationIdOptions> options)
{
    private readonly RequestDelegate next = next;
    private readonly CorrelationIdOptions options = options.Value;

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = ResolveCorrelationId(context);

        context.Items[CorrelationIdOptions.HttpContextItemKey] = correlationId;
        ApplyHeader(context, correlationId);

        // Re-apply the header if the exception handler clears the response before writing ProblemDetails.
        context.Response.OnStarting(() =>
        {
            ApplyHeader(context, correlationId);
            return Task.CompletedTask;
        });

        using (CorrelationContext.BeginScope(correlationId))
        using (LogContext.PushProperty(CorrelationIdOptions.LogPropertyName, correlationId))
        {
            try
            {
                await next(context);
            }
            finally
            {
                if (!context.Response.HasStarted)
                {
                    ApplyHeader(context, correlationId);
                }
            }
        }
    }

    private void ApplyHeader(HttpContext context, string correlationId)
        => context.Response.Headers[options.HeaderName] = correlationId;

    public static string? GetCorrelationId(HttpContext context)
    {
        if (context.Items.TryGetValue(CorrelationIdOptions.HttpContextItemKey, out var value) && value is string correlationId)
        {
            return correlationId;
        }

        return CorrelationContext.Current;
    }

    private string ResolveCorrelationId(HttpContext context)
    {
        if (context.Request.Headers.TryGetValue(options.HeaderName, out StringValues values) && values.Count == 1)
        {
            var supplied = values[0]?.Trim();

            if (IsValid(supplied))
            {
                return supplied!;
            }
        }

        var activityTraceId = Activity.Current?.TraceId.ToString();

        if (IsValid(activityTraceId))
        {
            return activityTraceId!;
        }

        return Guid.NewGuid().ToString("N");
    }

    private bool IsValid(string? value)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > options.MaxLength)
        {
            return false;
        }

        foreach (var character in value)
        {
            if (!char.IsAsciiLetterOrDigit(character) && character is not '-' and not '_' and not '.' and not ':')
            {
                return false;
            }
        }

        return true;
    }
}

public static class CorrelationIdMiddlewareExtensions
{
    public static IApplicationBuilder UseCorrelationId(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<CorrelationIdMiddleware>();
    }
}
