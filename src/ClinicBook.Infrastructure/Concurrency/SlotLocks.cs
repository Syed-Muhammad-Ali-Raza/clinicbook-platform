using System.Collections.Concurrent;
using ClinicBook.Application.Common.Interfaces;
using StackExchange.Redis;

namespace ClinicBook.Infrastructure.Concurrency;

/// <summary>
/// In-process fallback lock used when Redis is not configured (unit/integration tests and local development).
/// </summary>
public sealed class InMemorySlotLock : ISlotLock
{
    private static readonly ConcurrentDictionary<string, string> HeldKeys = new(StringComparer.Ordinal);

    /// <inheritdoc />
    public Task<IDisposable?> AcquireAsync(string resourceKey, TimeSpan expiry, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var token = Guid.NewGuid().ToString("N");
        return Task.FromResult<IDisposable?>(
            HeldKeys.TryAdd(resourceKey, token) ? new ReleaseHandle(resourceKey, token) : null);
    }

    private sealed class ReleaseHandle(string key, string token) : IDisposable
    {
        public void Dispose()
            => ((ICollection<KeyValuePair<string, string>>)HeldKeys).Remove(new KeyValuePair<string, string>(key, token));
    }
}

/// <summary>
/// Redis-backed distributed lock using atomic SET NX and a compare-and-delete release script.
/// </summary>
public sealed class RedisSlotLock(IConnectionMultiplexer connection) : ISlotLock
{
    private const string ReleaseScript = """
        if redis.call('get', KEYS[1]) == ARGV[1] then
            return redis.call('del', KEYS[1])
        end
        return 0
        """;

    /// <inheritdoc />
    public async Task<IDisposable?> AcquireAsync(string resourceKey, TimeSpan expiry, CancellationToken cancellationToken)
    {
        var token = Guid.NewGuid().ToString("N");
        var database = connection.GetDatabase();
        var acquired = await database.StringSetAsync(
            resourceKey,
            token,
            expiry,
            When.NotExists,
            CommandFlags.None).ConfigureAwait(false);

        return acquired ? new ReleaseHandle(connection, resourceKey, token) : null;
    }

    private sealed class ReleaseHandle(IConnectionMultiplexer connection, string key, string token) : IDisposable
    {
        public void Dispose()
        {
            var database = connection.GetDatabase();
            database.ScriptEvaluate(ReleaseScript, [key], [token], CommandFlags.FireAndForget);
        }
    }
}
