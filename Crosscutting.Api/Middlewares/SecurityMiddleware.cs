using Crosscutting.Api.Options;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;
using Microsoft.Net.Http.Headers;

namespace Crosscutting.Api.Middlewares;

public sealed class SecurityMiddleware(RequestDelegate next, IOptions<SecurityHeadersOptions> options)
{
    private readonly RequestDelegate _next = next;
    private readonly SecurityHeadersOptions _options = options.Value;

    public async Task InvokeAsync(HttpContext context)
    {
        ApplyHeaders(context);

        // Re-apply headers if the exception handler clears the response before writing ProblemDetails.
        context.Response.OnStarting(() =>
        {
            ApplyHeaders(context);
            return Task.CompletedTask;
        });

        try
        {
            await _next(context);
        }
        finally
        {
            if (!context.Response.HasStarted)
            {
                ApplyHeaders(context);
            }
        }
    }

    private void ApplyHeaders(HttpContext context)
    {
        if (_options.RemoveServerHeaders)
        {
            context.Response.Headers.Remove("Server");
            context.Response.Headers.Remove("X-Powered-By");
            context.Response.Headers.Remove("X-AspNet-Version");
            context.Response.Headers.Remove("X-AspNetMvc-Version");
        }

        if (!string.IsNullOrWhiteSpace(_options.FrameOptions))
        {
            context.Response.Headers["X-Frame-Options"] = new StringValues(_options.FrameOptions);
        }

        if (!string.IsNullOrWhiteSpace(_options.ContentTypeOptions))
        {
            context.Response.Headers["X-Content-Type-Options"] = new StringValues(_options.ContentTypeOptions);
        }

        if (_options.UseLegacyXssProtection)
        {
            context.Response.Headers["X-Xss-Protection"] = "1; mode=block";
        }

        if (!string.IsNullOrWhiteSpace(_options.ReferrerPolicy))
        {
            context.Response.Headers["Referrer-Policy"] = new StringValues(_options.ReferrerPolicy);
        }

        if (!string.IsNullOrWhiteSpace(_options.CacheControl))
        {
            context.Response.Headers[HeaderNames.CacheControl] = _options.CacheControl;
        }

        if (_options.UseContentSecurityPolicy && !string.IsNullOrWhiteSpace(_options.ContentSecurityPolicy))
        {
            var headerName = _options.ContentSecurityPolicyReportOnly
                ? "Content-Security-Policy-Report-Only"
                : "Content-Security-Policy";

            context.Response.Headers[headerName] = new StringValues(_options.ContentSecurityPolicy);
        }
    }
}

public static class SecurityMiddlewareExtension
{
    public static IApplicationBuilder UseRequestSecurity(this IApplicationBuilder builder)
    {
        return builder.UseMiddleware<SecurityMiddleware>();
    }
}
