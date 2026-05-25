using System.Collections.Concurrent;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using StackExchange.Redis;

namespace Xiuxian.Infrastructure.Locking;

public sealed class DistributedLockService(
    IConfiguration configuration,
    ILogger<DistributedLockService> logger) : IDistributedLockService
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> LocalLocks = new();
    private ConnectionMultiplexer? _redis;
    private readonly object _redisGate = new();

    private ConnectionMultiplexer? GetRedis()
    {
        var cs = configuration["Redis:ConnectionString"];
        if (string.IsNullOrWhiteSpace(cs)) return null;
        lock (_redisGate)
        {
            if (_redis is { IsConnected: true }) return _redis;
            try
            {
                _redis = ConnectionMultiplexer.Connect(cs);
                logger.LogInformation("Redis 分布式锁已启用");
                return _redis;
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Redis 连接失败，回退本地锁");
                return null;
            }
        }
    }

    public async Task<IAsyncDisposable?> TryAcquireAsync(string key, TimeSpan ttl, CancellationToken cancellationToken = default)
    {
        var redis = GetRedis();
        if (redis is not null)
        {
            var db = redis.GetDatabase();
            var token = Guid.NewGuid().ToString("N");
            var ok = await db.StringSetAsync($"xiuxian:lock:{key}", token, ttl, When.NotExists);
            return ok ? new RedisLockHandle(db, $"xiuxian:lock:{key}", token) : null;
        }

        var sem = LocalLocks.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        if (!await sem.WaitAsync(0, cancellationToken))
            return null;
        return new LocalLockHandle(sem);
    }

    private sealed class LocalLockHandle(SemaphoreSlim sem) : IAsyncDisposable
    {
        public ValueTask DisposeAsync()
        {
            sem.Release();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class RedisLockHandle(IDatabase db, string key, string token) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync()
        {
            var val = await db.StringGetAsync(key);
            if (val == token)
                await db.KeyDeleteAsync(key);
        }
    }
}
