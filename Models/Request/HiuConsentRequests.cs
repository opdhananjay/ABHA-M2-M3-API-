using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace WEBABDMM2API.Models.Request;

/// <summary>
/// HIU request to initiate a consent request with HIP.
/// Maps to POST /api/hiecm/consent/v3/request/init
/// </summary>
public sealed class HiuConsentInitiateRequest
{
    [JsonPropertyName("consent")]
    [Required]
    public ConsentRequestDetail? Consent { get; set; }
}

/// <summary>
/// Detailed consent request information.
/// </summary>
public sealed class ConsentRequestDetail
{
    [JsonPropertyName("purpose")]
    [Required]
    public ConsentRequestPurpose? Purpose { get; set; }

    [JsonPropertyName("patient")]
    [Required]
    public ConsentRequestPatient? Patient { get; set; }

    [JsonPropertyName("hip")]
    public ConsentRequestHip? Hip { get; set; }

    [JsonPropertyName("hiu")]
    [Required]
    public ConsentRequestHiu? Hiu { get; set; }

    [JsonPropertyName("requester")]
    [Required]
    public ConsentRequestRequester? Requester { get; set; }

    [JsonPropertyName("hiTypes")]
    [Required]
    public List<string> HiTypes { get; set; } = [];

    [JsonPropertyName("permission")]
    [Required]
    public ConsentRequestPermission? Permission { get; set; }

    [JsonPropertyName("careContexts")]
    public List<ConsentRequestCareContext> CareContexts { get; set; } = [];
}

/// <summary>
/// Purpose of the consent request.
/// </summary>
public sealed class ConsentRequestPurpose
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;

    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("refUri")]
    public string? RefUri { get; set; }
}

/// <summary>
/// Patient information in consent request.
/// </summary>
public sealed class ConsentRequestPatient
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty; // ABHA address
}

public sealed class ConsentRequestHip
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
}
/// <summary>
/// HIU information in consent request.
/// </summary>
public sealed class ConsentRequestHiu
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
}

/// <summary>
/// Requester information (HIU details).
/// </summary>
public sealed class ConsentRequestRequester
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("identifier")]
    public ConsentRequestIdentifier? Identifier { get; set; }
}

/// <summary>
/// Requester identifier details.
/// </summary>
public sealed class ConsentRequestIdentifier
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public string Value { get; set; } = string.Empty;

    [JsonPropertyName("system")]
    public string System { get; set; } = string.Empty;
}

/// <summary>
/// Permission details for the consent.
/// </summary>
public sealed class ConsentRequestPermission
{
    [JsonPropertyName("accessMode")]
    public string AccessMode { get; set; } = "VIEW";

    [JsonPropertyName("dateRange")]
    public ConsentRequestDateRange? DateRange { get; set; }

    [JsonPropertyName("dataEraseAt")]
    public DateTime DataEraseAt { get; set; }

    [JsonPropertyName("frequency")]
    public ConsentRequestFrequency? Frequency { get; set; }
}

/// <summary>
/// Date range for permission validity.
/// </summary>
public sealed class ConsentRequestDateRange
{
    [JsonPropertyName("from")]
    public DateTime From { get; set; }

    [JsonPropertyName("to")]
    public DateTime To { get; set; }
}

/// <summary>
/// Frequency of access for repeated consent.
/// </summary>
public sealed class ConsentRequestFrequency
{
    [JsonPropertyName("unit")]
    public string Unit { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public int Value { get; set; }

    [JsonPropertyName("repeats")]
    public int Repeats { get; set; }
}

/// <summary>
/// Care Context information.
/// </summary>
public sealed class ConsentRequestCareContext
{
    [JsonPropertyName("patientReference")]
    public string PatientReference { get; set; } = string.Empty;

    [JsonPropertyName("careContextReference")]
    public string CareContextReference { get; set; } = string.Empty;
}

/// <summary>
/// HIU request to check current consent status.
/// Maps to POST /api/hiecm/consent/v3/request/status
/// </summary>
public sealed class HiuConsentStatusCheckRequest
{
    [JsonPropertyName("requestId")]
    public string RequestId { get; set; } = string.Empty;

    [JsonPropertyName("consentRequestId")]
    public string ConsentRequestId { get; set; } = string.Empty;
}

/// <summary>
/// HIU request to fetch consent artefact.
/// Maps to POST /api/hiecm/consent/v3/fetch
/// </summary>
public sealed class HiuConsentFetchRequest
{
    [JsonPropertyName("consentId")]
    public string ConsentId { get; set; } = string.Empty;

    [JsonPropertyName("pageNumber")]
    public int PageNumber { get; set; } = 1;

    [JsonPropertyName("pageCount")]
    public int PageCount { get; set; } = 1;
}

/// <summary>
/// Response to HIU consent fetch request (callback from ABDM).
/// Maps to POST /api/v3/hiu/consent/on-fetch
/// </summary>
public sealed class HiuConsentFetchCallbackRequest
{
    [JsonPropertyName("requestId")]
    public string RequestId { get; set; } = string.Empty;

    [JsonPropertyName("timestamp")]
    public DateTime Timestamp { get; set; }

    [JsonPropertyName("consentArtefacts")]
    public List<ConsentArtefact> ConsentArtefacts { get; set; } = [];

    [JsonPropertyName("error")]
    public FetchErrorDetail? Error { get; set; }
}

/// <summary>
/// Consent artefact details from ABDM.
/// </summary>
public sealed class ConsentArtefact
{
    [JsonPropertyName("consentId")]
    public string ConsentId { get; set; } = string.Empty;

    [JsonPropertyName("createdAt")]
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("expiresAt")]
    public DateTime ExpiresAt { get; set; }

    [JsonPropertyName("patient")]
    public ArtefactPatient? Patient { get; set; }

    [JsonPropertyName("careContexts")]
    public List<ArtefactCareContext> CareContexts { get; set; } = [];

    [JsonPropertyName("purpose")]
    public ArtefactPurpose? Purpose { get; set; }

    [JsonPropertyName("hip")]
    public ArtefactHip? Hip { get; set; }

    [JsonPropertyName("hiTypes")]
    public List<string> HiTypes { get; set; } = [];

    [JsonPropertyName("permission")]
    public ArtefactPermission? Permission { get; set; }

    [JsonPropertyName("signature")]
    public string Signature { get; set; } = string.Empty;
}

/// <summary>
/// Patient information in consent artefact.
/// </summary>
public sealed class ArtefactPatient
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
}

/// <summary>
/// Care context in consent artefact.
/// </summary>
public sealed class ArtefactCareContext
{
    [JsonPropertyName("patientReference")]
    public string PatientReference { get; set; } = string.Empty;

    [JsonPropertyName("careContextReference")]
    public string CareContextReference { get; set; } = string.Empty;
}

/// <summary>
/// Purpose in consent artefact.
/// </summary>
public sealed class ArtefactPurpose
{
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;

    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("refUri")]
    public string? RefUri { get; set; }
}

/// <summary>
/// HIP information in consent artefact.
/// </summary>
public sealed class ArtefactHip
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;
}

/// <summary>
/// Permission details in consent artefact.
/// </summary>
public sealed class ArtefactPermission
{
    [JsonPropertyName("accessMode")]
    public string AccessMode { get; set; } = string.Empty;

    [JsonPropertyName("dateRange")]
    public ArtefactDateRange? DateRange { get; set; }

    [JsonPropertyName("dataEraseAt")]
    public DateTime? DataEraseAt { get; set; }

    [JsonPropertyName("frequency")]
    public ArtefactFrequency? Frequency { get; set; }
}

/// <summary>
/// Date range in consent artefact.
/// </summary>
public sealed class ArtefactDateRange
{
    [JsonPropertyName("from")]
    public DateTime From { get; set; }

    [JsonPropertyName("to")]
    public DateTime To { get; set; }
}

/// <summary>
/// Frequency in consent artefact.
/// </summary>
public sealed class ArtefactFrequency
{
    [JsonPropertyName("unit")]
    public string Unit { get; set; } = string.Empty;

    [JsonPropertyName("value")]
    public int Value { get; set; }

    [JsonPropertyName("repeats")]
    public int Repeats { get; set; }
}

/// <summary>
/// Error detail in callback response.
/// </summary>
public sealed class FetchErrorDetail
{
    [JsonPropertyName("code")]
    public string Code { get; set; } = string.Empty;

    [JsonPropertyName("message")]
    public string Message { get; set; } = string.Empty;
}
