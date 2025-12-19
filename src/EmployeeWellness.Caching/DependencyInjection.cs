using EmployeeWellness.Caching.Configuration;
using EmployeeWellness.Caching.Services;
using EmployeeWellness.Caching.Services.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;

namespace EmployeeWellness.Caching;

public static class DependencyInjection
{
    public static IServiceCollection AddCachingServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Bind Redis configuration
        var redisOptions = new RedisOptions();
        configuration.GetSection(RedisOptions.SectionName).Bind(redisOptions);
        services.Configure<RedisOptions>(configuration.GetSection(RedisOptions.SectionName));

        // Add Redis ConnectionMultiplexer
        services.AddSingleton<IConnectionMultiplexer>(provider =>
        {
            var configOptions = ConfigurationOptions.Parse(redisOptions.ConnectionString);
            configOptions.AbortOnConnectFail = redisOptions.AbortOnConnectFail;
            configOptions.ConnectRetry = redisOptions.ConnectRetry;
            configOptions.ConnectTimeout = redisOptions.ConnectTimeout;
            return ConnectionMultiplexer.Connect(configOptions);
        });

        // Register Redis services (order matters - lock must be registered before cache)
        services.AddSingleton<IDistributedLock, RedisDistributedLock>();
        services.AddSingleton<ILeaderboardService, RedisLeaderboardService>();
        services.AddSingleton<ICacheService, RedisCacheService>();

        return services;
    }
}
