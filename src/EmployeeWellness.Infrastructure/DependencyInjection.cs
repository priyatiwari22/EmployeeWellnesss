using EmployeeWellness.Caching;
using EmployeeWellness.Infrastructure.BackgroundServices;
using EmployeeWellness.Infrastructure.Messaging.Consumers;
using EmployeeWellness.Infrastructure.Persistence;
using EmployeeWellness.Infrastructure.Persistence.Interfaces;
using EmployeeWellness.Infrastructure.Persistence.Repositories;
using EmployeeWellness.Infrastructure.Persistence.Repositories.Interfaces;
using EmployeeWellness.Messaging;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EmployeeWellness.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Add Entity Framework Core with SQL Server
        services.AddDbContext<AppDbContext>(options =>
        {
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sqlOptions =>
                {
                    sqlOptions.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                    sqlOptions.EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(30),
                        errorNumbersToAdd: null);
                });
        });

        // Register UnitOfWork 
        services.AddScoped<IUnitOfWork>(provider => provider.GetRequiredService<AppDbContext>());

        // Register Repositories
        services.AddScoped<IChallengeRepository, ChallengeRepository>();
        services.AddScoped<IParticipantRepository, ParticipantRepository>();
        services.AddScoped<IProgressEntryRepository, ProgressEntryRepository>();
        services.AddScoped<IOutboxRepository, OutboxRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IRoleRepository, RoleRepository>();

        // Add Caching services (Redis)
        services.AddCachingServices(configuration);

        // Add Messaging services (MassTransit with RabbitMQ)
        services.AddMessagingServices(configuration, busConfig =>
        {
            // Register consumers from Infrastructure
            busConfig.AddConsumer<ProgressSubmittedConsumer>();
            busConfig.AddConsumer<ChallengeCreatedConsumer>();
        });

        // Add background services
        services.AddHostedService<OutboxProcessorService>();
        services.AddHostedService<LeaderboardSyncService>();

        return services;
    }
}
