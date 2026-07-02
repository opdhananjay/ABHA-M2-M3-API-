namespace WEBABDMM2API.Logging;

/// <summary>
/// Structured logger implementation that wraps ILogger with ABDM-specific
/// contextual logging methods for requests, callbacks, and workflow tracking.
/// </summary>
public sealed class AppLogger : IAppLogger
{
    private readonly ILogger<AppLogger> _logger;

    public AppLogger(ILogger<AppLogger> logger)
    {
        _logger = logger;
    }

    public void LogInformation(string message, params object[] args)
        => _logger.LogInformation(message, args);

    public void LogWarning(string message, params object[] args)
        => _logger.LogWarning(message, args);

    public void LogError(Exception exception, string message, params object[] args)
        => _logger.LogError(exception, message, args);

    public void LogError(string message, params object[] args)
        => _logger.LogError(message, args);

    public void LogDebug(string message, params object[] args)
        => _logger.LogDebug(message, args);

    public void LogCritical(Exception exception, string message, params object[] args)
        => _logger.LogCritical(exception, message, args);

    public void LogAbdmRequest(string endpoint, string requestId, string? abhaAddress = null)
    {
        _logger.LogInformation(
            "ABDM Request | Endpoint: {Endpoint} | RequestId: {RequestId} | AbhaAddress: {AbhaAddress}",
            endpoint, requestId, abhaAddress ?? "N/A");
    }

    public void LogAbdmCallback(string callbackType, string requestId, bool success)
    {
        if (success)
        {
            _logger.LogInformation(
                "ABDM Callback Received | Type: {CallbackType} | RequestId: {RequestId} | Status: Success",
                callbackType, requestId);
        }
        else
        {
            _logger.LogWarning(
                "ABDM Callback Received | Type: {CallbackType} | RequestId: {RequestId} | Status: Failed",
                callbackType, requestId);
        }
    }

    public void LogWorkflowStep(string transactionId, string step, string status)
    {
        _logger.LogInformation(
            "Workflow Update | TransactionId: {TransactionId} | Step: {Step} | Status: {Status}",
            transactionId, step, status);
    }

    public void LogAbdmResponse(string endpoint, string requestId, int statusCode, long elapsedMs)
    {
        _logger.LogInformation(
            "ABDM Response | Endpoint: {Endpoint} | RequestId: {RequestId} | StatusCode: {StatusCode} | Elapsed: {ElapsedMs}ms",
            endpoint, requestId, statusCode, elapsedMs);
    }

    public void LogTokenEvent(string action, string requestId, int expiresIn)
    {
        _logger.LogInformation(
            "Token Event | Action: {Action} | RequestId: {RequestId} | ExpiresIn: {ExpiresIn}s",
            action, requestId, expiresIn);
    }
}
