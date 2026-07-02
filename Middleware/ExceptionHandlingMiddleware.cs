using System.Net;
using System.Text.Json;
using WEBABDMM2API.Models.Response;

namespace WEBABDMM2API.Middleware;

/// <summary>
/// Global exception handler middleware.
/// Catches unhandled exceptions, logs them, and returns a safe error response
/// without leaking internal details (OWASP A09:2021 - Security Logging and Monitoring Failures).
/// </summary>
public sealed class ExceptionHandlingMiddleware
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
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogWarning("Request was cancelled by the client. Path: {Path}", context.Request.Path);
            context.Response.StatusCode = 499; // Client Closed Request
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Unauthorized access attempt. Path: {Path}", context.Request.Path);
            await WriteErrorResponseAsync(context, HttpStatusCode.Unauthorized, "Unauthorized access.");
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid argument. Path: {Path}", context.Request.Path);
            await WriteErrorResponseAsync(context, HttpStatusCode.BadRequest, "Invalid request parameters.");
        }
        catch (Exception ex)
        {
            var correlationId = context.Items["CorrelationId"]?.ToString() ?? "N/A";
            _logger.LogError(ex,
                "Unhandled exception | CorrelationId: {CorrelationId} | Path: {Path} | Method: {Method}",
                correlationId, context.Request.Path, context.Request.Method);

            await WriteErrorResponseAsync(context, HttpStatusCode.InternalServerError,
                "An unexpected error occurred. Please contact support with correlation ID: " + correlationId);
        }
    }

    private static async Task WriteErrorResponseAsync(HttpContext context, HttpStatusCode statusCode, string message)
    {
        context.Response.StatusCode = (int)statusCode;

        context.Response.ContentType = "application/json";

        var correlationId = context.Items["CorrelationId"]?.ToString();

        var response = new ApiResponse<object>(
            false,
            (int)statusCode,
            message,
            null,
            correlationId
        );

        var json = JsonSerializer.Serialize(
          response, new JsonSerializerOptions
          {
              PropertyNamingPolicy = JsonNamingPolicy.CamelCase
         });

        await context.Response.WriteAsync(json);
    }
}
