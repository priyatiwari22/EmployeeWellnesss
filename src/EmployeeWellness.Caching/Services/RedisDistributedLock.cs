using System.Diagnostics;
using EmployeeWellness.Caching.Services.Interfaces;
using StackExchange.Redis;

namespace EmployeeWellness.Caching.Services;

public class RedisDistributedLock : IDistributedLock
{
    private readonly IDatabase _db;

    // Lua script for safe lock release (only release if we still own it)
    private const string ReleaseLockScript = @"
        if redis.call('get', KEYS[1]) == ARGV[1] then
            return redis.call('del', KEYS[1])
        else
            return 0
        end";

    public RedisDistributedLock(IConnectionMultiplexer redis)
    {
        _db = redis.GetDatabase();
    }

    public async Task<IAsyncDisposable?> AcquireAsync(
        string resource,
        TimeSpan expiry,
        TimeSpan? wait = null,
        CancellationToken cancellationToken = default)
    {
        var lockKey = $"dlock:{resource}";
        var lockValue = Guid.NewGuid().ToString();
        var waitTime = wait ?? TimeSpan.FromSeconds(5);
        var stopwatch = Stopwatch.StartNew();

        while (stopwatch.Elapsed < waitTime)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Try to acquire the lock with SET NX EX (atomic operation)
            var acquired = await _db.StringSetAsync(
                lockKey,
                lockValue,
                expiry,
                When.NotExists
            );

            if (acquired)
            {
                return new LockHandle(_db, lockKey, lockValue);
            }

            // Wait a bit before retrying
            await Task.Delay(50, cancellationToken);
        }

        // Could not acquire lock within wait time
        return null;
    }

    private sealed class LockHandle : IAsyncDisposable
    {
        private readonly IDatabase _db;
        private readonly string _lockKey;
        private readonly string _lockValue;
        private bool _disposed;

        public LockHandle(IDatabase db, string lockKey, string lockValue)
        {
            _db = db;
            _lockKey = lockKey;
            _lockValue = lockValue;
        }

        public async ValueTask DisposeAsync()
        {
            if (_disposed)
                return;

            _disposed = true;

            // Use Lua script to safely release the lock
            // Only releases if we still own it (prevents releasing someone else's lock)
            try
            {
                await _db.ScriptEvaluateAsync(
                    ReleaseLockScript,
                    new RedisKey[] { _lockKey },
                    new RedisValue[] { _lockValue }
                );
            }
            catch
            {
                // Ignore errors during lock release (lock may have expired)
            }
        }
    }
}
