using System.Net;
using System.Text.Json;
using EmployeeWellness.Domain.DTOs.Common;
using EmployeeWellness.Domain.Exceptions;
using FluentValidation;

namespace EmployeeWellness.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        HttpStatusCode statusCode;
        object response;

        switch (exception)
        {
            case NotFoundException notFoundEx:
                statusCode = HttpStatusCode.NotFound;
                response = new
                {
                    success = false,
                    message = notFoundEx.Message,
                    errors = new List<string> { notFoundEx.Message }
                };
                break;

            case Domain.Exceptions.ValidationException domainValidationEx:
                statusCode = HttpStatusCode.BadRequest;
                response = new
                {
                    success = false,
                    message = string.Join(", ", domainValidationEx.Errors),
                    errors = domainValidationEx.Errors
                };
                break;

            case FluentValidation.ValidationException fluentValidationEx:
                var fluentErrors = fluentValidationEx.Errors.Select(e => e.ErrorMessage).ToList();
                statusCode = HttpStatusCode.BadRequest;
                response = new
                {
                    success = false,
                    message = string.Join(", ", fluentErrors),
                    errors = fluentErrors
                };
                break;

            case UnauthorizedAccessException unauthorizedEx:
                statusCode = HttpStatusCode.Forbidden;
                response = new
                {
                    success = false,
                    message = unauthorizedEx.Message,
                    errors = new List<string> { unauthorizedEx.Message }
                };
                break;

            case ArgumentException argEx:
                statusCode = HttpStatusCode.BadRequest;
                response = new
                {
                    success = false,
                    message = argEx.Message,
                    errors = new List<string> { argEx.Message }
                };
                break;

            case InvalidOperationException invalidOpEx:
                statusCode = HttpStatusCode.BadRequest;
                response = new
                {
                    success = false,
                    message = invalidOpEx.Message,
                    errors = new List<string> { invalidOpEx.Message }
                };
                break;

            case DomainException domainEx:
                statusCode = HttpStatusCode.BadRequest;
                response = new
                {
                    success = false,
                    message = domainEx.Message,
                    errors = new List<string> { domainEx.Message }
                };
                break;

            default:
                statusCode = HttpStatusCode.InternalServerError;
                response = new
                {
                    success = false,
                    message = "An unexpected error occurred. Please try again later.",
                    errors = new List<string> { "An unexpected error occurred. Please try again later." }
                };
                _logger.LogError(exception, "An unhandled exception occurred: {Message}", exception.Message);
                break;
        }

        if (statusCode != HttpStatusCode.InternalServerError)
        {
            _logger.LogWarning("A handled exception occurred: {ExceptionType} - {Message}",
                exception.GetType().Name, exception.Message);
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(response, jsonOptions));
    }
}
