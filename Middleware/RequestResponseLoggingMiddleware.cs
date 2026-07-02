using System.Diagnostics;

namespace WEBABDMM2API.Middleware;

/// <summary>
/// Logs incoming HTTP requests and outgoing responses with timing information.
/// Sensitive data (Authorization headers, request bodies with credentials) is redacted.
/// </summary>
public sealed class RequestResponseLoggingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<RequestResponseLoggingMiddleware> _logger;

    private static readonly HashSet<string> s_sensitiveHeaders = new(StringComparer.OrdinalIgnoreCase)
    {
        "Authorization", "Cookie", "Set-Cookie", "X-Api-Key"
    };

    public RequestResponseLoggingMiddleware(RequestDelegate next, ILogger<RequestResponseLoggingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var correlationId = context.Items["CorrelationId"]?.ToString() ?? "N/A";
        var stopwatch = Stopwatch.StartNew();

        _logger.LogInformation(
            "HTTP Request | CorrelationId: {CorrelationId} | Method: {Method} | Path: {Path} | QueryString: {QueryString} | RemoteIP: {RemoteIP}",
            correlationId,
            context.Request.Method,
            context.Request.Path,
            RedactQueryString(context.Request.QueryString.ToString()),
            context.Connection.RemoteIpAddress?.ToString() ?? "Unknown");

        await _next(context);

        stopwatch.Stop();

        _logger.LogInformation(
            "HTTP Response | CorrelationId: {CorrelationId} | StatusCode: {StatusCode} | Duration: {Duration}ms",
            correlationId,
            context.Response.StatusCode,
            stopwatch.ElapsedMilliseconds);
    }

    private static string RedactQueryString(string queryString)
    {
        if (string.IsNullOrEmpty(queryString))
            return string.Empty;

        // Redact known sensitive query parameters
        return System.Text.RegularExpressions.Regex.Replace(
            queryString,
            @"(password|secret|token|key)=[^&]*",
            "$1=***REDACTED***",
            System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    }
}
