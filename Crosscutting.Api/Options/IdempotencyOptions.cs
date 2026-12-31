namespace Crosscutting.Api.Options;

/// <summary>
/// Configures HTTP idempotency handling for mutating requests.
/// </summary>
public sealed class IdempotencyOptions
{
    public const string DefaultHeaderName = "Idempotency-Key";
    public const int DefaultMaxKeyLength = 255;

    public string HeaderName { get; set; } = DefaultHeaderName;

    public int MaxKeyLength { get; set; } = DefaultMaxKeyLength;

    public TimeSpan TimeToLive { get; set; } = TimeSpan.FromHours(24);

    public string[] MutatingMethods { get; set; } = ["POST", "PUT", "PATCH", "DELETE"];
}
