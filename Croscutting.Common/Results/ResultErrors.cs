using FluentResults;

namespace Crosscutting.Common.Results;

public abstract class CrosscuttingResultError : Error
{
    protected CrosscuttingResultError(string message) : base(message)
    {
    }
}

public sealed class NotFoundResultError(string message) : CrosscuttingResultError(message);

public sealed class ConflictResultError(string message) : CrosscuttingResultError(message);

public sealed class ForbiddenResultError(string message) : CrosscuttingResultError(message);

public sealed class UnauthorizedResultError(string message) : CrosscuttingResultError(message);

public sealed class ValidationResultError(string message, IReadOnlyDictionary<string, string[]>? errors = null)
    : CrosscuttingResultError(message)
{
    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors ??
        new Dictionary<string, string[]>(StringComparer.Ordinal);
}

public sealed class UnavailableResultError(string message) : CrosscuttingResultError(message);

public static class ResultErrorFactory
{
    public static NotFoundResultError NotFound(string message) => new(message);
    public static ConflictResultError Conflict(string message) => new(message);
    public static ForbiddenResultError Forbidden(string message) => new(message);
    public static UnauthorizedResultError Unauthorized(string message) => new(message);
    public static ValidationResultError Validation(string message, IReadOnlyDictionary<string, string[]>? errors = null)
        => new(message, errors);
    public static UnavailableResultError Unavailable(string message) => new(message);
}
