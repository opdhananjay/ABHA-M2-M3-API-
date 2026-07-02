using System.ComponentModel.DataAnnotations;

namespace WEBABDMM2API.Models.Request;

/// <summary>
/// Request body for patient health record discovery (User initiated).
/// </summary>
public sealed class PatientDiscoveryRequest
{
    [Required]
    public string RequestId { get; set; } = Guid.NewGuid().ToString();

    [Required]
    public string Timestamp { get; set; } = DateTimeOffset.UtcNow.ToString("o");

    [Required]
    public string TransactionId { get; set; } = string.Empty;

    public PatientIdentifier? Patient { get; set; }
}

public sealed class PatientIdentifier
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public int YearOfBirth { get; set; }
}

/// <summary>
/// HMIS/LMIS response on health record discovery.
/// </summary>
public sealed class DiscoveryResponseRequest
{
    public string? RequestId { get; set; } = Guid.NewGuid().ToString();

    public string? Timestamp { get; set; } = DateTimeOffset.UtcNow.ToString("o");

    public string? TransactionId { get; set; } = string.Empty;

    public DiscoveryResult? Discovery { get; set; }
}

public sealed class DiscoveryResult
{
    public string PatientReference { get; set; } = string.Empty;
    public string PatientDisplay { get; set; } = string.Empty;
    public List<CareContextItem> CareContexts { get; set; } = [];
}

public sealed class CareContextItem
{
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Display { get; set; } = string.Empty;
}

/// <summary>
/// Patient item for on-discover response payload.
/// Matches ABDM structure: referenceNumber, display, careContexts[], hiType, count
/// </summary>
public sealed class DiscoveryPatientItem
{
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Display { get; set; } = string.Empty;
    public List<CareContextItem> CareContexts { get; set; } = [];
    public string HiType { get; set; } = string.Empty;
    public int Count { get; set; }
}

/// <summary>
/// Patient health record link init request (User initiated).
/// </summary>
public sealed class LinkInitRequest
{
    [Required]
    public string RequestId { get; set; } = Guid.NewGuid().ToString();

    [Required]
    public string Timestamp { get; set; } = DateTimeOffset.UtcNow.ToString("o");

    [Required]
    public string TransactionId { get; set; } = string.Empty;

    public LinkInitPatient? Patient { get; set; }
}

public sealed class LinkInitPatient
{
    public string Id { get; set; } = string.Empty;
    public string ReferenceNumber { get; set; } = string.Empty;
    public List<CareContextItem> CareContexts { get; set; } = [];
}

/// <summary>
/// HMIS/LMIS response on health record link init.
/// POST /api/hiecm/user-initiated-linking/v3/link/care-context/on-init
/// </summary>
public sealed class LinkInitResponseRequest
{
    [Required]
    public string TransactionId { get; set; } = string.Empty;

    [Required]
    public LinkInitResult Link { get; set; } = new();

    [Required]
    public LinkInitResponseInfo Response { get; set; } = new();
}

public sealed class LinkInitResult
{
    [Required]
    public string ReferenceNumber { get; set; } = string.Empty;

    [Required]
    public string AuthenticationType { get; set; } = string.Empty;

    public LinkInitMeta? Meta { get; set; }
}

public sealed class LinkInitMeta
{
    public string CommunicationMedium { get; set; } = string.Empty;
    public string CommunicationHint { get; set; } = string.Empty;
    public string CommunicationExpiry { get; set; } = string.Empty;
}

public sealed class LinkInitResponseInfo
{
    [Required]
    public string RequestId { get; set; } = string.Empty;
}

/// <summary>
/// Patient health record confirm request.
/// POST /api/hiecm/user-initiated-linking/v3/link/care-context/confirm
/// </summary>
public sealed class LinkConfirmRequest
{
    /// <summary>
    /// OTP token generated during init process to confirm the linking.
    /// </summary>
    [Required]
    public string Token { get; set; } = string.Empty;

    /// <summary>
    /// Link reference number used while initiating the linking of health records.
    /// </summary>
    [Required]
    public string LinkRefNumber { get; set; } = string.Empty;
}

/// <summary>
/// HMIS/LMIS response on health record confirm.
/// POST /api/hiecm/user-initiated-linking/v3/link/care-context/on-confirm
/// </summary>
public sealed class LinkConfirmResponseRequest
{
    /// <summary>
    /// List of patient records with care contexts.
    /// </summary>
    [Required]
    public List<LinkConfirmPatientItem> Patient { get; set; } = [];

    /// <summary>
    /// Response containing the request ID.
    /// </summary>
    [Required]
    public LinkConfirmResponseInfo Response { get; set; } = new();
}

/// <summary>
/// Patient item in link confirm response.
/// </summary>
public sealed class LinkConfirmPatientItem
{
    /// <summary>
    /// Link reference number used while initiating the linking.
    /// </summary>
    [Required]
    public string ReferenceNumber { get; set; } = string.Empty;

    /// <summary>
    /// Display text for patient reference.
    /// </summary>
    public string Display { get; set; } = string.Empty;

    /// <summary>
    /// List of care contexts linked at the HIP end.
    /// </summary>
    [Required]
    public List<CareContextItem> CareContexts { get; set; } = [];

    /// <summary>
    /// HiType of the patient details (e.g., PRESCRIPTION).
    /// </summary>
    [Required]
    public string HiType { get; set; } = string.Empty;

    /// <summary>
    /// Count of care contexts (must be between 1 and 20).
    /// </summary>
    [Required]
    public int Count { get; set; }
}

/// <summary>
/// Response info containing request ID for on-confirm.
/// </summary>
public sealed class LinkConfirmResponseInfo
{
    /// <summary>
    /// Request ID used to match the flow of linking care contexts.
    /// </summary>
    [Required]
    public string RequestId { get; set; } = string.Empty;
}
