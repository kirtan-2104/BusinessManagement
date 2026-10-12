using System.Net;
using System.Text.Json;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Exceptions;

namespace BusinessManagement.Api.Middleware;

/// <summary>
/// Global exception handling middleware.
/// Catches unhandled exceptions, maps them to standard HTTP status codes,
/// logs errors with correlation ID context, and returns consistent ApiResponse envelopes.
/// Never leaks internal stack traces in production.
/// </summary>
public class GlobalExceptionHandlerMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionHandlerMiddleware> _logger;
    private readonly IHostEnvironment _environment;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    public GlobalExceptionHandlerMiddleware(
        RequestDelegate next,
        ILogger<GlobalExceptionHandlerMiddleware> logger,
        IHostEnvironment environment)
    {
        _next = next;
        _logger = logger;
        _environment = environment;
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
        var correlationId = context.Items[CorrelationIdMiddleware.CorrelationIdHeader]?.ToString() ?? "N/A";

        var (statusCode, apiResponse) = exception switch
        {
            ValidationException validationEx => (
                HttpStatusCode.UnprocessableEntity,
                ApiResponse.Fail(validationEx.Errors.SelectMany(kv => kv.Value.Select(msg => new ApiError($"VALIDATION_{kv.Key.ToUpperInvariant()}", msg, kv.Key))))
            ),

            NotFoundException notFoundEx => (
                HttpStatusCode.NotFound,
                ApiResponse.Fail(notFoundEx.Code, notFoundEx.Message)
            ),

            ConflictException conflictEx => (
                HttpStatusCode.Conflict,
                ApiResponse.Fail(conflictEx.Code, conflictEx.Message)
            ),

            ForbiddenException forbiddenEx => (
                HttpStatusCode.Forbidden,
                ApiResponse.Fail("FORBIDDEN", forbiddenEx.Message)
            ),

            DomainException domainEx => (
                HttpStatusCode.BadRequest,
                ApiResponse.Fail(domainEx.Code, domainEx.Message)
            ),

            UnauthorizedAccessException unauthorizedEx => (
                HttpStatusCode.Unauthorized,
                ApiResponse.Fail("UNAUTHORIZED", unauthorizedEx.Message)
            ),

            _ => (
                HttpStatusCode.InternalServerError,
                ApiResponse.Fail(
                    "INTERNAL_SERVER_ERROR",
                    _environment.IsDevelopment()
                        ? exception.Message
                        : "An unexpected error occurred. Please contact support with Correlation ID: " + correlationId)
            )
        };

        if (statusCode == HttpStatusCode.InternalServerError)
        {
            _logger.LogError(exception, "Unhandled server error [CorrelationId: {CorrelationId}]: {Message}", correlationId, exception.Message);
        }
        else
        {
            _logger.LogWarning("Request failed with status {StatusCode} [CorrelationId: {CorrelationId}]: {Message}", (int)statusCode, correlationId, exception.Message);
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        await context.Response.WriteAsync(JsonSerializer.Serialize(apiResponse, JsonOptions));
    }
}
