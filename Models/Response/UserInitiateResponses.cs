namespace WEBABDMM2API.Models.Response;

/// <summary>
/// Callback response for patient discovery.
/// </summary>
public sealed class DiscoveryCallbackResponse
{
    /// <summary>
    /// ABDM transaction identifier
    /// </summary>
    public string TransactionId { get; set; } = string.Empty;

    /// <summary>
    /// Patient details
    /// </summary>
    public DiscoveryPatient Patient { get; set; } = new();
}

public sealed class DiscoveryPatient
{
    /// <summary>
    /// ABHA Address
    /// Example: dhananjay07@sbx
    /// </summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>
    /// Verified identifiers from ABDM
    /// Example:
    /// MOBILE
    /// ABHA_NUMBER
    /// </summary>
    public List<DiscoveryIdentifier> VerifiedIdentifiers { get; set; } = new();

    /// <summary>
    /// Optional identifiers
    /// Example:
    /// MR Number
    /// </summary>
    public List<DiscoveryIdentifier>? UnverifiedIdentifiers { get; set; }

    /// <summary>
    /// Patient full name
    /// </summary>
    public string? Name { get; set; }

    /// <summary>
    /// M / F / O
    /// </summary>
    public string? Gender { get; set; }

    /// <summary>
    /// Example: 2002
    /// </summary>
    public int? YearOfBirth { get; set; }
}

public sealed class DiscoveryIdentifier
{
    /// <summary>
    /// MOBILE / ABHA_NUMBER / MR etc.
    /// </summary>
    public string Type { get; set; } = string.Empty;

    /// <summary>
    /// Identifier value
    /// </summary>
    public string Value { get; set; } = string.Empty;
}

public sealed class DiscoveryCareContext
{
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Display { get; set; } = string.Empty;
}

/// <summary>
/// HIE-CM callback response for on-discover.
/// POST /api/v3/hiu/patient/care-context/on-discover
/// </summary>
public sealed class OnDiscoverCallbackResponse
{
    /// <summary>
    /// Transaction Id to identify the unique transaction for user-initiated care context linking.
    /// </summary>
    public string TransactionId { get; set; } = string.Empty;

    /// <summary>
    /// List of patient records found as a result of the discovery.
    /// </summary>
    public List<OnDiscoverPatientItem>? Patient { get; set; }

    /// <summary>
    /// The time at which the on-discover API is invoked.
    /// </summary>
    public string? CreatedAt { get; set; }

    /// <summary>
    /// Response containing the request ID.
    /// </summary>
    public OnDiscoverResponseInfo? Response { get; set; }

    /// <summary>
    /// Error details if the request failed.
    /// </summary>
    public AbdmErrorResponse? Error { get; set; }
}

/// <summary>
/// Patient item in on-discover callback.
/// </summary>
public sealed class OnDiscoverPatientItem
{
    /// <summary>
    /// Reference number of the patient details.
    /// </summary>
    public string ReferenceNumber { get; set; } = string.Empty;

    /// <summary>
    /// Display name of the patient.
    /// </summary>
    public string Display { get; set; } = string.Empty;

    /// <summary>
    /// List of care contexts linked at the HIP end.
    /// </summary>
    public List<DiscoveryCareContext> CareContexts { get; set; } = [];

    /// <summary>
    /// HiType of the patient details (e.g., PRESCRIPTION).
    /// </summary>
    public string HiType { get; set; } = string.Empty;

    /// <summary>
    /// Count of care contexts found for the patient.
    /// </summary>
    public int Count { get; set; }
}

/// <summary>
/// Response info containing request ID.
/// </summary>
public sealed class OnDiscoverResponseInfo
{
    /// <summary>
    /// Request ID used to match the flow of linking care contexts.
    /// </summary>
    public string RequestId { get; set; } = string.Empty;
}

/// <summary>
/// Callback response for link init from HIE-CM.
/// POST /api/v3/hip/link/care-context/init
/// </summary>
public sealed class LinkInitCallbackResponse
{
    /// <summary>
    /// Transaction Id to identify the unique transaction for user-initiated care context linking.
    /// </summary>
    public string TransactionId { get; set; } = string.Empty;

    /// <summary>
    /// ABHA address for which linking should be initiated.
    /// </summary>
    public string AbhaAddress { get; set; } = string.Empty;

    /// <summary>
    /// List of patient records for linking.
    /// </summary>
    public List<LinkInitPatientItem> Patient { get; set; } = [];

    /// <summary>
    /// Error details if the request failed.
    /// </summary>
    public AbdmErrorResponse? Error { get; set; }

    // Legacy properties for backward compatibility
    public string RequestId { get; set; } = string.Empty;
    public string Timestamp { get; set; } = string.Empty;
    public LinkInitCallbackResult? Link { get; set; }
}

/// <summary>
/// Standard ABDM error response structure.
/// </summary>
public sealed class AbdmErrorResponse
{
    /// <summary>
    /// Error code (e.g., "ABDM-1010").
    /// </summary>
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Error message (e.g., "Patient not found").
    /// </summary>
    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Patient item in link init callback.
/// </summary>
public sealed class LinkInitPatientItem
{
    /// <summary>
    /// Reference number of the patient details.
    /// </summary>
    public string ReferenceNumber { get; set; } = string.Empty;

    /// <summary>
    /// List of care contexts linked at the HIP end.
    /// </summary>
    public List<LinkInitCareContextItem> CareContexts { get; set; } = [];

    /// <summary>
    /// HiType of the patient details (e.g., PRESCRIPTION).
    /// </summary>
    public string HiType { get; set; } = string.Empty;

    /// <summary>
    /// Count of care contexts found for the patient.
    /// </summary>
    public int Count { get; set; }
}

/// <summary>
/// Care context item in link init callback.
/// </summary>
public sealed class LinkInitCareContextItem
{
    /// <summary>
    /// Reference number of the care context.
    /// </summary>
    public string ReferenceNumber { get; set; } = string.Empty;
}

public sealed class LinkInitCallbackResult
{
    public string ReferenceNumber { get; set; } = string.Empty;
    public string AuthenticationType { get; set; } = string.Empty;
}

/// <summary>
/// HIE-CM callback response for on-init (link init response).
/// POST /api/v3/hiu/patient/care-context/on-init
/// </summary>
public sealed class OnInitCallbackResponse
{
    /// <summary>
    /// Transaction Id to identify the unique transaction for user-initiated care context linking.
    /// </summary>
    public string TransactionId { get; set; } = string.Empty;

    /// <summary>
    /// Link details containing referenceNumber, authenticationType and meta.
    /// </summary>
    public OnInitLinkInfo? Link { get; set; }

    /// <summary>
    /// Response containing the request ID.
    /// </summary>
    public OnInitResponseInfo? Response { get; set; }

    /// <summary>
    /// Error details if the request failed.
    /// </summary>
    public AbdmErrorResponse? Error { get; set; }
}

/// <summary>
/// Link info in on-init callback.
/// </summary>
public sealed class OnInitLinkInfo
{
    /// <summary>
    /// Reference number for the link.
    /// </summary>
    public string ReferenceNumber { get; set; } = string.Empty;

    /// <summary>
    /// Authentication type (e.g., "MEDIATED").
    /// </summary>
    public string AuthenticationType { get; set; } = string.Empty;

    /// <summary>
    /// Meta information for authentication.
    /// </summary>
    public OnInitLinkMeta? Meta { get; set; }
}

/// <summary>
/// Meta info for link authentication.
/// </summary>
public sealed class OnInitLinkMeta
{
    /// <summary>
    /// Communication medium (e.g., "MOBILE").
    /// </summary>
    public string CommunicationMedium { get; set; } = string.Empty;

    /// <summary>
    /// Communication hint (e.g., "OTP").
    /// </summary>
    public string CommunicationHint { get; set; } = string.Empty;

    /// <summary>
    /// Communication expiry time.
    /// </summary>
    public string CommunicationExpiry { get; set; } = string.Empty;
}

/// <summary>
/// Response info containing request ID for on-init.
/// </summary>
public sealed class OnInitResponseInfo
{
    /// <summary>
    /// Request ID used to match the flow of linking care contexts.
    /// </summary>
    public string RequestId { get; set; } = string.Empty;
}

/// <summary>
/// HIE-CM callback for health record confirmation.
/// POST /api/v3/hip/link/care-context/confirm
/// </summary>
public sealed class LinkConfirmCallbackResponse
{
    /// <summary>
    /// Confirmation details containing token and link reference number.
    /// </summary>
    public LinkConfirmCallbackConfirmation? Confirmation { get; set; }

    /// <summary>
    /// Error details if the request failed.
    /// </summary>
    public AbdmErrorResponse? Error { get; set; }

    // Legacy properties for backward compatibility
    public string RequestId { get; set; } = string.Empty;
    public string Timestamp { get; set; } = string.Empty;
    public string TransactionId { get; set; } = string.Empty;
}

/// <summary>
/// Confirmation details in link confirm callback.
/// </summary>
public sealed class LinkConfirmCallbackConfirmation
{
    /// <summary>
    /// OTP token generated during init process.
    /// </summary>
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Link reference number used while initiating the linking.
    /// </summary>
    public string LinkRefNumber { get; set; } = string.Empty;
}

public sealed class LinkConfirmCallbackResult
{
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Display { get; set; } = string.Empty;
    public List<DiscoveryCareContext> CareContexts { get; set; } = [];
}

/// <summary>
/// HIE-CM callback response for on-confirm (link confirm response).
/// POST /api/v3/hiu/patient/care-context/on-confirm
/// </summary>
public sealed class OnConfirmCallbackResponse
{
    /// <summary>
    /// List of patient records with care contexts.
    /// </summary>
    public List<OnConfirmPatientItem>? Patient { get; set; }

    /// <summary>
    /// Response containing the request ID.
    /// </summary>
    public OnConfirmResponseInfo? Response { get; set; }

    /// <summary>
    /// Error details if the request failed.
    /// </summary>
    public AbdmErrorResponse? Error { get; set; }

    // Legacy/additional properties
    public string TransactionId { get; set; } = string.Empty;
}

/// <summary>
/// Patient item in on-confirm callback.
/// </summary>
public sealed class OnConfirmPatientItem
{
    /// <summary>   
    /// Link reference number used while initiating the linking.
    /// </summary>
    public string ReferenceNumber { get; set; } = string.Empty;

    /// <summary>
    /// Display text for patient reference.
    /// </summary>
    public string Display { get; set; } = string.Empty;

    /// <summary>
    /// List of care contexts linked at the HIP end.
    /// </summary>
    public List<DiscoveryCareContext> CareContexts { get; set; } = [];

    /// <summary>
    /// HiType of the patient details (e.g., PRESCRIPTION).
    /// </summary>
    public string HiType { get; set; } = string.Empty;

    /// <summary>
    /// Count of care contexts.
    /// </summary>
    public int Count { get; set; }
}

/// <summary>
/// Response info containing request ID for on-confirm.
/// </summary>
public sealed class OnConfirmResponseInfo
{
    /// <summary>
    /// Request ID used to match the flow of linking care contexts.
    /// </summary>
    public string RequestId { get; set; } = string.Empty;
}
