using System.Security.Cryptography;
using System.Text;
using Crosscutting.Api.Idempotency;
using Crosscutting.Api.Options;
using Crosscutting.Common.Exceptions;
using Crosscutting.Common.Idempotency;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Primitives;

namespace Crosscutting.Api.Middlewares;

/// <summary>
/// Handles the HTTP <c>Idempotency-Key</c> header for mutating requests: reserves the key, replays a
/// completed response snapshot, and rejects conflicting payloads or concurrent duplicates.
/// </summary>
public sealed class IdempotencyMiddleware(
    RequestDelegate next,
    IOptions<IdempotencyOptions> options,
    IIdempotencyScopeProvider? scopeProvider = null)
{
    private readonly RequestDelegate next = next ?? throw new ArgumentNullException(nameof(next));
    private readonly IdempotencyOptions options = options?.Value ?? throw new ArgumentNullException(nameof(options));
    private readonly IIdempotencyScopeProvider scopeProvider = scopeProvider ?? new DefaultIdempotencyScopeProvider();

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!IsMutatingMethod(context.Request.Method))
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        if (!context.Request.Headers.TryGetValue(options.HeaderName, out StringValues values))
        {
            await next(context).ConfigureAwait(false);
            return;
        }

        if (values.Count != 1)
        {
            throw new BadHttpRequestException(
                $"The {options.HeaderName} header must contain a single value.");
        }

        var clientKey = values[0]?.Trim();

        if (string.IsNullOrWhiteSpace(clientKey))
        {
            throw new BadHttpRequestException(
                $"The {options.HeaderName} header cannot be empty.");
        }

        if (clientKey.Length > options.MaxKeyLength)
        {
            throw new BadHttpRequestException(
                $"The {options.HeaderName} header cannot exceed {options.MaxKeyLength} characters.");
        }

        var store = context.RequestServices.GetService<IIdempotencyStore>();

        if (store is null)
        {
            throw new ServiceUnavailableException(
                "Idempotency storage is not configured. Register an IIdempotencyStore implementation (for example AddCache).");
        }

        var ct = context.RequestAborted;
        var scope = scopeProvider.GetScope(context);
        var storeKey = BuildStoreKey(scope, clientKey);
        var fingerprint = await ComputeFingerprintAsync(context.Request, ct).ConfigureAwait(false);

        IdempotencyBeginResult result;

        try
        {
            result = await store
                .TryBeginAsync(storeKey, fingerprint, options.TimeToLive, ct)
                .ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            throw new ServiceUnavailableException("Idempotency storage is unavailable.", exception);
        }

        switch (result.Status)
        {
            case IdempotencyBeginStatus.Acquired:
                await ExecuteAndStoreAsync(context, store, storeKey, fingerprint, ct).ConfigureAwait(false);
                return;

            case IdempotencyBeginStatus.Replay when result.Snapshot is not null:
                await WriteSnapshotAsync(context, result.Snapshot, ct).ConfigureAwait(false);
                return;

            case IdempotencyBeginStatus.InProgress:
                throw new ConflictException(
                    "A request with the same Idempotency-Key is still in progress.");

            case IdempotencyBeginStatus.Conflict:
                throw new ConflictException(
                    "The Idempotency-Key was already used with a different request payload.");

            default:
                throw new ServiceUnavailableException("Idempotency store returned an invalid result.");
        }
    }

    private bool IsMutatingMethod(string method)
        => options.MutatingMethods.Contains(method, StringComparer.OrdinalIgnoreCase);

    private async Task ExecuteAndStoreAsync(
        HttpContext context,
        IIdempotencyStore store,
        string storeKey,
        string fingerprint,
        CancellationToken ct)
    {
        var originalBody = context.Response.Body;
        await using var buffer = new MemoryStream();
        context.Response.Body = buffer;
        var completed = false;

        try
        {
            await next(context).ConfigureAwait(false);

            var snapshot = new IdempotencyResponseSnapshot(
                context.Response.StatusCode,
                context.Response.ContentType,
                buffer.ToArray());

            if (snapshot.StatusCode < 500)
            {
                try
                {
                    await store
                        .CompleteAsync(storeKey, fingerprint, snapshot, options.TimeToLive, ct)
                        .ConfigureAwait(false);
                    completed = true;
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    throw;
                }
                catch (Exception exception)
                {
                    throw new ServiceUnavailableException("Idempotency storage is unavailable.", exception);
                }
            }
            else
            {
                await TryAbortAsync(store, storeKey).ConfigureAwait(false);
                completed = true;
            }

            context.Response.Body = originalBody;
            await WriteSnapshotAsync(context, snapshot, ct).ConfigureAwait(false);
        }
        catch
        {
            context.Response.Body = originalBody;

            if (!completed)
            {
                await TryAbortAsync(store, storeKey).ConfigureAwait(false);
            }

            throw;
        }
    }

    private static async Task WriteSnapshotAsync(
        HttpContext context,
        IdempotencyResponseSnapshot snapshot,
        CancellationToken ct)
    {
        context.Response.StatusCode = snapshot.StatusCode;
        context.Response.ContentType = snapshot.ContentType;

        if (snapshot.Body.Length > 0)
        {
            await context.Response.Body.WriteAsync(snapshot.Body, ct).ConfigureAwait(false);
        }
    }

    private static async Task TryAbortAsync(IIdempotencyStore store, string storeKey)
    {
        try
        {
            await store.AbortAsync(storeKey, CancellationToken.None).ConfigureAwait(false);
        }
        catch
        {
            // Preserve the original failure; the reservation expires with its TTL.
        }
    }

    private static async Task<string> ComputeFingerprintAsync(HttpRequest request, CancellationToken ct)
    {
        request.EnableBuffering();

        if (request.Body.CanSeek)
        {
            request.Body.Position = 0;
        }

        byte[] body;

        using (var buffer = new MemoryStream())
        {
            await request.Body.CopyToAsync(buffer, ct).ConfigureAwait(false);
            body = buffer.ToArray();
        }

        if (request.Body.CanSeek)
        {
            request.Body.Position = 0;
        }

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        hash.AppendData(Encoding.UTF8.GetBytes(
            $"{request.Method}\n{request.Path.Value}\n{request.QueryString.Value}\n"));
        hash.AppendData(body);
        return Convert.ToHexString(hash.GetHashAndReset()).ToLowerInvariant();
    }

    private static string BuildStoreKey(string? scope, string clientKey)
    {
        var normalizedScope = string.IsNullOrWhiteSpace(scope) ? "global" : scope;
        var bytes = Encoding.UTF8.GetBytes($"{normalizedScope}\n{clientKey}");
        return Convert.ToHexString(SHA256.HashData(bytes)).ToLowerInvariant();
    }
}

public static class IdempotencyMiddlewareExtensions
{
    public static IApplicationBuilder UseIdempotency(this IApplicationBuilder builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        return builder.UseMiddleware<IdempotencyMiddleware>();
    }
}
