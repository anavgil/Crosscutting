namespace Crosscutting.Common.Correlation;

/// <summary>
/// Ambient correlation identifier shared across application layers within the same async flow.
/// </summary>
public static class CorrelationContext
{
    private static readonly AsyncLocal<string?> current = new();

    /// <summary>
    /// Correlation identifier active for the current async flow, if any.
    /// </summary>
    public static string? Current => current.Value;

    /// <summary>
    /// Sets the correlation identifier for the current async flow until the returned scope is disposed.
    /// </summary>
    /// <param name="correlationId">Correlation identifier to expose.</param>
    /// <returns>A scope that restores the previous value when disposed.</returns>
    public static IDisposable BeginScope(string correlationId)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(correlationId);

        var previous = current.Value;
        current.Value = correlationId;

        return new Scope(previous);
    }

    private sealed class Scope(string? previous) : IDisposable
    {
        private bool disposed;

        public void Dispose()
        {
            if (disposed)
            {
                return;
            }

            disposed = true;
            current.Value = previous;
        }
    }
}
