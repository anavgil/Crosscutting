namespace Crosscutting.Cache.Locking;

/// <summary>
/// Thrown when distributed locking is requested while Redis is disabled.
/// </summary>
public sealed class DistributedLockUnavailableException : InvalidOperationException
{
    public DistributedLockUnavailableException()
        : base("Distributed locking is unavailable because Redis is disabled. Configure redis.UseRedis=true and provide RedisConnectionString.")
    {
    }

    public DistributedLockUnavailableException(string message)
        : base(message)
    {
    }

    public DistributedLockUnavailableException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
