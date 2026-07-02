using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace WEBABDMM2API.Models.Request;

/// <summary>
/// Wrapper for consent callback request from ABDM.
/// Root object that contains the notification wrapper.
/// API: {callbackURL}/api/v3/consent/request/hip/notify
/// </summary>
public sealed class ConsentHipNotifyRequest
{
    [JsonPropertyName("notification")]
    public ConsentHipNotifyNotification? Notification { get; set; }
}

/// <summary>
/// The actual notification object containing consent details.
/// Sent by ABDM when consent is GRANTED or REVOKED.
/// </summary>
public sealed class ConsentHipNotifyNotification
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty; // GRANTED or REVOKED

    [JsonPropertyName("consentId")]
    public string ConsentId { get; set; } = string.Empty;

    [JsonPropertyName("consentDetail")]
    public ConsentDetail? ConsentDetail { get; set; }

    [JsonPropertyName("signature")]
    public string Signature { get; set; } = string.Empty;

    [JsonPropertyName("grantAcknowledgement")]
    public bool GrantAcknowledgement { get; set; }
}

/// <summary>
/// Detailed consent information including patient, care contexts, and permissions.
/// </summary>
public sealed class ConsentDetail
{
    [JsonPropertyName("schemaVersion")]
    public string SchemaVersion { get; set; } = string.Empty; // "v3"

    [JsonPropertyName("consentId")]
    public string ConsentId { get; set; } = string.Empty;

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("patient")]
    public PatientInfo? Patient { get; set; }

    [JsonPropertyName("careContexts")]
    public List<CareContext> CareContexts { get; set; } = [];

    [JsonPropertyName("purpose")]
    public Purpose? Purpose { get; set; }

    [JsonPropertyName("hip")]
    public HipInfo? Hip { get; set; }

    [JsonPropertyName("consentManager")]
    public ConsentManagerInfo? ConsentManager { get; set; }

    [JsonPropertyName("hiTypes")]
    public List<string> HiTypes { get; set; } = [];

    [JsonPropertyName("permission")]
    public Permission? Permission { get; set; }
}

/// <summary>
/// Care context reference with patient and context identifiers.
/// </summary>
public sealed class CareContext
{
    [JsonPropertyName("patientReference")]
    public string PatientReference { get; set; } = string.Empty;

    [JsonPropertyName("careContextReference")]
    public string CareContextReference { get; set; } = string.Empty;
}

/// <summary>
/// HIP (Health Information Provider) information.
/// </summary>
public sealed class HipInfo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty; // HIP identifier
}

/// <summary>
/// Consent Manager information.
/// </summary>
public sealed class ConsentManagerInfo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty; // CM identifier like "sbx"
}

public sealed class PatientInfo
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty; // ABHA address like abc@abdm
}

public sealed class Purpose
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;

    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("refUri")]
    public string? RefUri { get; set; }
}

public sealed class Requester
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("identifier")]
    public RequesterIdentifier? Identifier { get; set; }
}

public sealed class RequesterIdentifier
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public string Value { get; set; } = string.Empty;

    [JsonPropertyName("system")]
    public string System { get; set; } = string.Empty;
}

public sealed class Permission
{
    [JsonPropertyName("accessMode")]
    public string AccessMode { get; set; } = string.Empty; // VIEW, etc.

    [JsonPropertyName("dateRange")]
    public ConsentDateRange? DateRange { get; set; }

    [JsonPropertyName("dataEraseAt")]
    public DateTime? DataEraseAt { get; set; }

    [JsonPropertyName("frequency")]
    public ConsentFrequency? Frequency { get; set; }
}

public sealed class ConsentDateRange
{
    [JsonPropertyName("from")]
    public DateTime From { get; set; }

    [JsonPropertyName("to")]
    public DateTime To { get; set; }
}

public sealed class ConsentFrequency
{
    [JsonPropertyName("unit")]
    public string Unit { get; set; } = string.Empty; // HOUR, DAY, MONTH, etc.

    [JsonPropertyName("value")]
    public int Value { get; set; }

    [JsonPropertyName("repeats")]
    public int Repeats { get; set; }
}

/// <summary>
/// HIP response to consent HIP notify callback.
/// API: /api/hiecm/consent/v3/request/hip/on-notify
/// </summary>
public sealed class ConsentHipOnNotifyRequest
{
    [JsonPropertyName("acknowledgement")]
    public ConsentAcknowledgement? Acknowledgement { get; set; }

    [JsonPropertyName("error")]
    public ErrorDetail? Error { get; set; }

    [JsonPropertyName("response")]
    public ConsentResponseDetail? Response { get; set; }
}

public sealed class ConsentAcknowledgement
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = string.Empty; // OK or error status

    [JsonPropertyName("consentId")]
    public string ConsentId { get; set; } = string.Empty;
}

public sealed class ErrorDetail
{
    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty; // e.g., ABDM-1001

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
}

public sealed class ConsentResponseDetail
{
    [JsonPropertyName("requestId")]
    public string RequestId { get; set; } = string.Empty;
}
