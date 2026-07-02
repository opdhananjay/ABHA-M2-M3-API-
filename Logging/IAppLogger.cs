namespace WEBABDMM2API.Logging;

/// <summary>
/// Application-level logger abstraction providing structured, contextual logging
/// with correlation ID support for distributed tracing across ABDM callbacks.
/// </summary>
public interface IAppLogger
{
    void LogInformation(string message, params object[] args);
    void LogWarning(string message, params object[] args);
    void LogError(Exception exception, string message, params object[] args);
    void LogError(string message, params object[] args);
    void LogDebug(string message, params object[] args);
    void LogCritical(Exception exception, string message, params object[] args);
    void LogAbdmRequest(string endpoint, string requestId, string? abhaAddress = null);
    void LogAbdmResponse(string endpoint, string requestId, int statusCode, long elapsedMs);
    void LogAbdmCallback(string callbackType, string requestId, bool success);
    void LogWorkflowStep(string transactionId, string step, string status);
    void LogTokenEvent(string action, string requestId, int expiresIn);
}
