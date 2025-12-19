using System.Reflection;
using Microsoft.OpenApi.Models;

namespace EmployeeWellness.API.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddSwaggerDocumentation(this IServiceCollection services)
    {
        services.AddSwaggerGen(options =>
        {
            options.SwaggerDoc("v1", new OpenApiInfo
            {
                Title = "Employee Wellness API",
                Version = "v1",
                Description = "API for managing employee wellness challenges, tracking progress, and viewing leaderboards.",
                Contact = new OpenApiContact
                {
                    Name = "Employee Wellness Team",
                    Email = "wellness@company.com"
                }
            });

            // Add XML comments if available
            var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
            var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
            if (File.Exists(xmlPath))
            {
                options.IncludeXmlComments(xmlPath);
            }

            // Add response examples
            options.EnableAnnotations();
        });

        return services;
    }

    public static IServiceCollection AddCorsPolicy(this IServiceCollection services, IConfiguration configuration)
    {
        var allowedOrigins = configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? new[] { "*" };

        services.AddCors(options =>
        {
            options.AddPolicy("DefaultPolicy", builder =>
            {
                if (allowedOrigins.Contains("*"))
                {
                    builder.AllowAnyOrigin()
                           .AllowAnyMethod()
                           .AllowAnyHeader();
                }
                else
                {
                    builder.WithOrigins(allowedOrigins)
                           .AllowAnyMethod()
                           .AllowAnyHeader()
                           .AllowCredentials();
                }
            });
        });

        return services;
    }

    public static IServiceCollection AddHealthChecksConfiguration(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var rabbitHost = configuration["RabbitMQ:Host"] ?? "localhost";
        var rabbitPort = configuration["RabbitMQ:Port"] ?? "5672";
        var rabbitUsername = configuration["RabbitMQ:Username"] ?? "guest";
        var rabbitPassword = configuration["RabbitMQ:Password"] ?? "guest";
        var rabbitVirtualHost = configuration["RabbitMQ:VirtualHost"] ?? "/";

        // URL encode the virtual host (/ becomes %2F)
        var encodedVirtualHost = Uri.EscapeDataString(rabbitVirtualHost);

        services.AddHealthChecks()
            .AddSqlServer(
                configuration.GetConnectionString("DefaultConnection")!,
                name: "sqlserver",
                tags: new[] { "database", "sql" })
            .AddRedis(
                configuration["Redis:ConnectionString"] ?? "localhost:6379",
                name: "redis",
                tags: new[] { "cache", "redis" })
            .AddRabbitMQ(
                $"amqp://{rabbitUsername}:{rabbitPassword}@{rabbitHost}:{rabbitPort}/{encodedVirtualHost}",
                name: "rabbitmq",
                tags: new[] { "messaging", "rabbitmq" });

        return services;
    }
}
