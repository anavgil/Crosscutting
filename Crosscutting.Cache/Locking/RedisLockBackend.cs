using StackExchange.Redis;

namespace Crosscutting.Cache.Locking;

internal sealed class RedisLockBackend : IDistributedLockBackend
{
    private const string ReleaseScript =
        "if redis.call('get', KEYS[1]) == ARGV[1] then return redis.call('del', KEYS[1]) else return 0 end";

    private readonly IConnectionMultiplexer connection;

    public RedisLockBackend(IConnectionMultiplexer connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        this.connection = connection;
    }

    public async ValueTask<bool> TryAcquireAsync(string key, string token, TimeSpan leaseTime, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var database = connection.GetDatabase();
        return await database
            .StringSetAsync(key, token, leaseTime, When.NotExists)
            .WaitAsync(ct);
    }

    public async ValueTask ReleaseAsync(string key, string token, CancellationToken ct)
    {
        ct.ThrowIfCancellationRequested();
        var database = connection.GetDatabase();
        await database
            .ScriptEvaluateAsync(
                ReleaseScript,
                new RedisKey[] { key },
                new RedisValue[] { token })
            .WaitAsync(ct);
    }
}
