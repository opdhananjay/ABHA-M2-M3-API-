using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using WEBABDMM2API.Models.Request;

namespace WEBABDMM2API.Models.Response;

/// <summary>
/// Response wrapper for HIU consent init callback from ABDM.
/// Wraps the on-init notification.
/// </summary>
public sealed class HiuConsentInitCallbackResponse
{
    [JsonPropertyName("consentRequest")]
    public ConsentRequest? ConsentRequest { get; set; }

    [JsonPropertyName("response")]
    public ResponseConsent? Response { get; set; }

    [JsonPropertyName("error")]
    public CallbackError? Error { get; set; }
}

public sealed class ConsentRequest 
{ 
    public string? id { get; set; }
}

public sealed class ResponseConsent
{
    public string? requestId { get; set; }
}

/// <summary>
/// Acknowledgement for consent init callback.
/// </summary>
public sealed class ConsentInitAcknowledgement
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = "OK";

    [JsonPropertyName("consentRequestId")]
    public string ConsentRequestId { get; set; } = string.Empty;
}

/// <summary>
/// Response wrapper for HIU consent status callback from ABDM.
/// </summary>
public sealed class HiuConsentStatusCallbackResponse
{
    [JsonPropertyName("requestId")]
    public string RequestId { get; set; } = string.Empty;

    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; }

    [JsonPropertyName("consentRequest")]
    public ConsentStatusDetail? ConsentRequest { get; set; }

    [JsonPropertyName("error")]
    public CallbackError? Error { get; set; }
}

/// <summary>
/// Consent status detail in callback.
/// </summary>
public sealed class ConsentStatusDetail
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty;
}

/// <summary>
/// Response wrapper for HIU consent notify callback from ABDM.
/// Called when patient grants or denies consent.
/// </summary>
public sealed class HiuConsentNotifyCallbackRequest
{
    [JsonPropertyName("notification")]
    public ConsentNotification? Notification { get; set; }
}

/// <summary>
/// Consent notification from ABDM.
/// </summary>
public sealed class ConsentNotification
{
    [JsonPropertyName("consentRequestId")]
    public string ConsentRequestId { get; set; } = string.Empty;

    [JsonPropertyName("reason")]
    public string? Reason { get; set; }

    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty; // GRANTED or DENIED

    [JsonPropertyName("consentArtefacts")]
    public List<consentArtefacts>? ConsentArtefacts { get; set; }
}

public sealed class consentArtefacts
{
    public string? id { get; set; }
}

/// <summary>
/// Response to consent notify callback acknowledgement.
/// </summary>
public sealed class HiuConsentNotifyAcknowledgementRequest
{
    [JsonPropertyName("acknowledgement")]
    public List<HiuConsentNotifyAck> Acknowledgement { get; set; }

    [JsonPropertyName("error")]
    public CallbackError? Error { get; set; }

    [JsonPropertyName("response")]
    public ResponseHiuConsNotifyAcknReq Response { get; set; }

}

public sealed class ResponseHiuConsNotifyAcknReq
{
    [JsonPropertyName("requestId")]
    public string? RequestId { get; set; }
}


/// <summary>
/// Acknowledgement for consent notify.
/// </summary>
public sealed class HiuConsentNotifyAck
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = "OK";

    [JsonPropertyName("consentId")]
    public string ConsentId { get; set; } = string.Empty;
}

/// <summary>
/// Generic error detail in callback responses.
/// </summary>
public sealed class CallbackError
{
    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Generic API response wrapper for HIU consent operations.
/// </summary>
public sealed class HiuConsentApiResponse<T>
{
    [JsonPropertyName("success")]
    public bool Success { get; set; }

    [JsonPropertyName("statusCode")]
    public int StatusCode { get; set; }

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;

    [JsonPropertyName("data")]
    public T? Data { get; set; }

    [JsonPropertyName("correlationId")]
    public string? CorrelationId { get; set; }

    public HiuConsentApiResponse() { }

    public HiuConsentApiResponse(bool success, int statusCode, string message, T? data = default, string? correlationId = null)
    {
        Success = success;
        StatusCode = statusCode;
        Message = message;
        Data = data;
        CorrelationId = correlationId;
    }
}

/// <summary>
/// Frontend-friendly consent request summary for dashboard.
/// </summary>
public sealed class ConsentRequestSummary
{
    public long Id { get; set; }
    public string RequestId { get; set; } = string.Empty;
    public string ConsentRequestId { get; set; } = string.Empty;
    public string? ConsentId { get; set; }
    public string PatientAbhaAddress { get; set; } = string.Empty;
    public string HipId { get; set; } = string.Empty;
    public string? PurposeText { get; set; }
    public string Status { get; set; } = string.Empty;
    public bool ArtefactFetched { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ApprovedAtUtc { get; set; }
    public DateTime? RejectedAtUtc { get; set; }
    public List<string> HiTypes { get; set; } = [];
}
