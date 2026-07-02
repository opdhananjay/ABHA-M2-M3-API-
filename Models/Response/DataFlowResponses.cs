namespace WEBABDMM2API.Models.Response;

/// <summary>
/// Callback response for consent notification (APPROVED/REVOKED).
/// </summary>
public sealed class ConsentNotifyCallbackResponse
{
    public string RequestId { get; set; } = string.Empty;
    public string Timestamp { get; set; } = string.Empty;
    public string? Error { get; set; }
    public ConsentNotifyAcknowledgement? Acknowledgement { get; set; }
}

public sealed class ConsentNotifyAcknowledgement
{
    public string Status { get; set; } = string.Empty;
    public string ConsentId { get; set; } = string.Empty;
}

/// <summary>
/// Callback response for health information request.
/// </summary>
public sealed class HealthInformationCallbackResponse
{
    public string RequestId { get; set; } = string.Empty;
    public string Timestamp { get; set; } = string.Empty;
    public string? Error { get; set; }
    public HealthInfoAcknowledgement? HiRequest { get; set; }
}

public sealed class HealthInfoAcknowledgement
{
    public string TransactionId { get; set; } = string.Empty;
    public string SessionStatus { get; set; } = string.Empty;
}

/// <summary>
/// Response for data push operation.
/// </summary>
public sealed class DataPushResponse
{
    public string Status { get; set; } = string.Empty;
}

/// <summary>
/// Callback response for health information notify.
/// </summary>
public sealed class HealthInformationNotifyCallbackResponse
{
    public string RequestId { get; set; } = string.Empty;
    public string Timestamp { get; set; } = string.Empty;
    public string? Error { get; set; }
    public HealthInfoNotifyAcknowledgement? Acknowledgement { get; set; }
}

public sealed class HealthInfoNotifyAcknowledgement
{
    public string Status { get; set; } = string.Empty;
}
