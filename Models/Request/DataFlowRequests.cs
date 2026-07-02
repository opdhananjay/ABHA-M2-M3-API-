using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace WEBABDMM2API.Models.Request;

/// <summary>
/// 5.3.1 - Health Information Request Initiated by HIU to ABDM/HIP
/// The HIU system initiates data request for a patient's health information 
/// to the HIP against a relevant consent-artefact through the CM.
/// </summary>
public sealed class HealthInformationInitiateRequest
{
    [Required]
    [JsonPropertyName("hiRequest")]
    public HealthInformationRequest? HiRequest { get; set; }
}

/// <summary>
/// Health Information Request Details
/// Contains consent ID, date range, data push URL, and encryption parameters
/// </summary>
public sealed class HealthInformationRequest
{
    [Required]
    [JsonPropertyName("consent")]
    public ConsentIdentifier? Consent { get; set; }

    [Required]
    [JsonPropertyName("dateRange")]
    public DateRange? DateRange { get; set; }

    [Required]
    [JsonPropertyName("dataPushUrl")]
    public string DataPushUrl { get; set; } = string.Empty;

    [Required]
    [JsonPropertyName("keyMaterial")]
    public KeyMaterial? KeyMaterial { get; set; }
}

/// <summary>
/// Consent identifier used in health information request
/// </summary>
public sealed class ConsentIdentifier
{
    [Required]
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
}

/// <summary>
/// 5.3.2 - On-Request Callback Response from ABDM/CM
/// Callback from CM to HIU with transaction ID or error
/// API: {callback_url}/api/v3/hiu/health-information/on-request
/// </summary>
public sealed class HealthInformationOnRequestCallbackRequest
{
    [JsonPropertyName("hiRequest")]
    public HealthInformationOnRequestDetail? HiRequest { get; set; }

    [JsonPropertyName("error")]
    public ErrorInfo? Error { get; set; }

    [JsonPropertyName("response")]
    public ResponseInfo? Response { get; set; }
}

/// <summary>
/// On-Request callback detail containing transaction ID
/// </summary>
public sealed class HealthInformationOnRequestDetail
{
    [Required]
    [JsonPropertyName("transactionId")]
    public string TransactionId { get; set; } = string.Empty;

    [Required]
    [JsonPropertyName("sessionStatus")]
    public string SessionStatus { get; set; } = "REQUESTED"; // REQUESTED
}

/// <summary>
/// Consent notification request from ABDM (HIP notify on consent APPROVED/REVOKED).
/// </summary>
public sealed class ConsentNotifyRequest
{
    [Required]
    public string RequestId { get; set; } = Guid.NewGuid().ToString();

    [Required]
    public string Timestamp { get; set; } = DateTimeOffset.UtcNow.ToString("o");

    public ConsentNotification? Notification { get; set; }
}

public sealed class ConsentNotification
{
    public string ConsentId { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public List<string> CareContexts { get; set; } = [];
}

/// <summary>
/// Health information request acknowledgement from HIP.
/// </summary>
public sealed class HealthInformationRequestModel
{
    [Required]
    public string RequestId { get; set; } = Guid.NewGuid().ToString();

    [Required]
    public string Timestamp { get; set; } = DateTimeOffset.UtcNow.ToString("o");

    public HealthInfoDetail? HiRequest { get; set; }
}

public sealed class HealthInfoDetail
{
    public string TransactionId { get; set; } = string.Empty;
    public string ConsentId { get; set; } = string.Empty;
    public DateRange? DateRange { get; set; }
    public string DataPushUrl { get; set; } = string.Empty;
    public KeyMaterial? KeyMaterial { get; set; }
}

public sealed class DateRange
{
    [JsonPropertyName("from")]
    public DateTime From { get; set; }

    [JsonPropertyName("to")]
    public DateTime To { get; set; }
}

public sealed class KeyMaterial
{
    [JsonPropertyName("cryptoAlg")]
    public string CryptoAlg { get; set; } = string.Empty;

    [JsonPropertyName("curve")]
    public string Curve { get; set; } = string.Empty;

    [JsonPropertyName("dhPublicKey")]
    public DhPublicKey? DhPublicKey { get; set; }

    [JsonPropertyName("nonce")]
    public string Nonce { get; set; } = string.Empty;
}

public sealed class DhPublicKey
{
    [JsonPropertyName("expiry")]
    public string Expiry { get; set; } = string.Empty;

    [JsonPropertyName("parameters")]
    public string Parameters { get; set; } = string.Empty;

    [JsonPropertyName("keyValue")]
    public string KeyValue { get; set; } = string.Empty;
}

/// <summary>
/// Data push request (HIP pushing data to HIU).
/// </summary>
public sealed class DataPushRequest
{
    [Required]
    public string TransactionId { get; set; } = string.Empty;

    public List<DataEntry> Entries { get; set; } = [];
    public KeyMaterial? KeyMaterial { get; set; }
}

public sealed class DataEntry
{
    public string Content { get; set; } = string.Empty;
    public string Media { get; set; } = string.Empty;
    public string CareContextReference { get; set; } = string.Empty;
}

/// <summary>
/// Health information request from HIE-CM to HIP (Callback).
/// API: {callback_URL}/api/v3/hip/health-information/request
/// </summary>
public sealed class HealthInformationRequestCallbackRequest
{
    [Required]
    public string Authorization { get; set; } = string.Empty;

    public HiRequest? HiRequest { get; set; }
}

public sealed class HiRequest
{
    public ConsentInfo? Consent { get; set; }
    public DateRange? DateRange { get; set; }
    public string DataPushUrl { get; set; } = string.Empty;
    public KeyMaterial? KeyMaterial { get; set; }
}

public sealed class ConsentInfo
{
    public string Id { get; set; } = string.Empty;
}

/// <summary>
/// HIP acknowledgement to health information request.
/// API: /api/hiecm/data-flow/v3/health-information/hip/on-request
/// </summary>
public sealed class HipOnRequestAcknowledgementRequest
{
    [Required]
    public string Authorization { get; set; } = string.Empty;

    public HiRequestAcknowledgement? HiRequest { get; set; }
    public ResponseInfo? Response { get; set; }
    public ErrorInfo? Error { get; set; }
}

public sealed class HiRequestAcknowledgement
{
    public string TransactionId { get; set; } = string.Empty;
    public string SessionStatus { get; set; } = string.Empty; // ACKNOWLEDGED
}

public sealed class ResponseInfo
{
    [JsonPropertyName("requestId")]
    public string RequestId { get; set; } = string.Empty;
}

public sealed class ErrorInfo
{
    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Data push from HIP to HIU.
/// API: /api-hiu/data/notification
/// </summary>
public sealed class DataNotificationRequest
{
    public int PageNumber { get; set; }
    public int PageCount { get; set; }
    public string TransactionId { get; set; } = string.Empty;
    public List<DataEntryNotification> Entries { get; set; } = [];
    public KeyMaterial? KeyMaterial { get; set; }
}

public sealed class DataEntryNotification
{
    public string Content { get; set; } = string.Empty;
    public string Media { get; set; } = string.Empty;
    public string Checksum { get; set; } = string.Empty;
    public string CareContextReference { get; set; } = string.Empty;
}

/// <summary>
/// 5.3.3 - Health information notify API request (HIU/HIP to CM)
/// Used to notify CM about data transfer status (TRANSFERRED, FAILED, RECEIVED)
/// API: /api/hiecm/data-flow/v3/health-information/notify
/// </summary>
public sealed class HealthInformationNotifyRequest
{
    [Required]
    [JsonPropertyName("consentId")]
    public string ConsentId { get; set; } = string.Empty;

    [Required]
    [JsonPropertyName("transactionId")]
    public string TransactionId { get; set; } = string.Empty;

    [Required]
    [JsonPropertyName("doneAt")]
    public DateTime DoneAt { get; set; } = DateTime.UtcNow;

    [Required]
    [JsonPropertyName("notifier")]
    public NotifierInfo? Notifier { get; set; }

    [Required]
    [JsonPropertyName("statusNotification")]
    public StatusNotification? StatusNotification { get; set; }
}

public sealed class NotifierInfo
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty; // HIP or HIU

    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
}

public sealed class StatusNotification
{
    [JsonPropertyName("sessionStatus")]
    public string SessionStatus { get; set; } = string.Empty; // TRANSFERRED, FAILED, RECEIVED

    [JsonPropertyName("hipId")]
    public string HipId { get; set; } = string.Empty;

    [JsonPropertyName("statusResponses")]
    public List<StatusResponse> StatusResponses { get; set; } = [];
}

public sealed class StatusResponse
{
    [JsonPropertyName("careContextReference")]
    public string CareContextReference { get; set; } = string.Empty;

    [JsonPropertyName("hiStatus")]
    public string HiStatus { get; set; } = string.Empty; // OK, DELIVERED, ERRORED

    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;
}
