using System.Text.Json;
using EmployeeWellness.Caching.Services.Interfaces;
using StackExchange.Redis;

namespace EmployeeWellness.Caching.Services;

public class RedisCacheService : ICacheService
{
    private readonly IDatabase _db;
    private readonly IDistributedLock _lock;
    private readonly JsonSerializerOptions _jsonOptions;

    public RedisCacheService(IConnectionMultiplexer redis, IDistributedLock distributedLock)
    {
        _db = redis.GetDatabase();
        _lock = distributedLock;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };
    }

    public async Task<T?> GetAsync<T>(string key) where T : class
    {
        var value = await _db.StringGetAsync(key);

        if (!value.HasValue)
            return null;

        return JsonSerializer.Deserialize<T>(value!, _jsonOptions);
    }

    public async Task SetAsync<T>(string key, T value, TimeSpan? expiry = null) where T : class
    {
        var serialized = JsonSerializer.Serialize(value, _jsonOptions);
        await _db.StringSetAsync(key, serialized, expiry);
    }

    public async Task<T?> GetOrSetAsync<T>(string key, Func<Task<T>> factory, TimeSpan ttl) where T : class
    {
        // Try to get from cache first
        var cached = await GetAsync<T>(key);
        if (cached != null)
            return cached;

        // Acquire lock to prevent cache stampede
        var lockKey = $"lock:{key}";
        await using var lockHandle = await _lock.AcquireAsync(lockKey, TimeSpan.FromSeconds(30), TimeSpan.FromSeconds(10));

        if (lockHandle == null)
        {
            // Could not acquire lock, wait briefly and retry from cache
            await Task.Delay(100);
            cached = await GetAsync<T>(key);
            if (cached != null)
                return cached;

            // If still null, execute factory without lock (fallback)
            var fallbackValue = await factory();
            await SetAsync(key, fallbackValue, ttl);
            return fallbackValue;
        }

        // Double-check cache after acquiring lock
        cached = await GetAsync<T>(key);
        if (cached != null)
            return cached;

        // Fetch from source and cache
        var value = await factory();
        await SetAsync(key, value, ttl);

        return value;
    }

    public async Task RemoveAsync(string key)
    {
        await _db.KeyDeleteAsync(key);
    }

    public async Task<bool> ExistsAsync(string key)
    {
        return await _db.KeyExistsAsync(key);
    }
}
