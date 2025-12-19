using EmployeeWellness.API.Extensions;
using EmployeeWellness.API.Middleware;
using EmployeeWellness.Application;
using EmployeeWellness.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

// Add controllers
builder.Services.AddControllers();

// Add API Explorer and Swagger
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerDocumentation();

// Add CORS
builder.Services.AddCorsPolicy(builder.Configuration);

// Add Health Checks
builder.Services.AddHealthChecksConfiguration(builder.Configuration);

// Add Application layer services (MediatR, FluentValidation)
builder.Services.AddApplicationServices();

// Add Infrastructure layer services (EF Core, Redis, RabbitMQ)
builder.Services.AddInfrastructureServices(builder.Configuration);

var app = builder.Build();

// Apply migrations in development
if (app.Environment.IsDevelopment())
{
    await app.ApplyMigrationsAsync();
    app.UseSwaggerDocumentation();
}

// Global exception handling
app.UseMiddleware<ExceptionHandlingMiddleware>();

// CORS
app.UseCors("DefaultPolicy");

app.UseHttpsRedirection();
app.UseAuthorization();

// Health checks endpoint
app.MapHealthChecks("/health");

// Map controllers
app.MapControllers();

app.Run();

// Make the implicit Program class public for integration tests
public partial class Program { }
