using System.Diagnostics;
using System.Text.Json;
using Crosscutting.Common.Correlation;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Crosscutting.Application.Behaviours;

public class RequestResponseLoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : class
{
    private readonly ILogger<RequestResponseLoggingBehavior<TRequest, TResponse>> logger;
    private readonly RequestResponseLoggingOptions options;

    public RequestResponseLoggingBehavior(ILogger<RequestResponseLoggingBehavior<TRequest, TResponse>> logger)
        : this(logger, Options.Create(new RequestResponseLoggingOptions()))
    {
    }

    public RequestResponseLoggingBehavior(
        ILogger<RequestResponseLoggingBehavior<TRequest, TResponse>> logger,
        IOptions<RequestResponseLoggingOptions> options)
    {
        this.logger = logger;
        ArgumentNullException.ThrowIfNull(options);
        this.options = options.Value;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var correlationId = ResolveCorrelationId();

        using (logger.BeginScope(new Dictionary<string, object?>
        {
            ["CorrelationId"] = correlationId
        }))
        {
            if (options.LogPayloads)
            {
                logger.LogInformation(
                    "Handling request {CorrelationId} {RequestType}: {Request}",
                    correlationId,
                    typeof(TRequest).Name,
                    SerializePayload(request, options.MaxPayloadLength));
            }
            else
            {
                logger.LogInformation(
                    "Handling request {CorrelationId} {RequestType}",
                    correlationId,
                    typeof(TRequest).Name);
            }

            var response = await next();

            if (options.LogPayloads)
            {
                logger.LogInformation(
                    "Response for {CorrelationId} {ResponseType}: {Response}",
                    correlationId,
                    typeof(TResponse).Name,
                    SerializePayload(response, options.MaxPayloadLength));
            }
            else
            {
                logger.LogInformation(
                    "Response for {CorrelationId} {ResponseType}",
                    correlationId,
                    typeof(TResponse).Name);
            }

            return response;
        }
    }

    private static string ResolveCorrelationId()
    {
        var correlationId = CorrelationContext.Current;

        if (!string.IsNullOrWhiteSpace(correlationId))
        {
            return correlationId;
        }

        var activityTraceId = Activity.Current?.TraceId.ToString();

        if (!string.IsNullOrWhiteSpace(activityTraceId))
        {
            return activityTraceId;
        }

        return Guid.NewGuid().ToString("N");
    }

    private static string SerializePayload<T>(T payload, int maxLength)
    {
        string json;

        try
        {
            json = JsonSerializer.Serialize(payload);
        }
        catch (NotSupportedException)
        {
            json = payload?.ToString() ?? string.Empty;
        }

        if (maxLength > 0 && json.Length > maxLength)
        {
            return string.Concat(json.AsSpan(0, maxLength), "...[truncated]");
        }

        return json;
    }
}
