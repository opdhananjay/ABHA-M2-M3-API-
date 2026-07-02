namespace WEBABDMM2API.Models.Entities;

/// <summary>
/// Entity representing a HIU-initiated consent request with complete lifecycle tracking.
/// Maps to ConsentRequests table in ABDM_Middleware database.
/// </summary>
public sealed class ConsentRequestEntity
{
    /// <summary>
    /// Primary key identifier.
    /// </summary>
    public long Id { get; set; }

    /// <summary>
    /// ABDM RequestId for tracking the consent request flow.
    /// </summary>
    public string RequestId { get; set; } = string.Empty;

    /// <summary>
    /// ABDM ConsentRequestId returned from on-init callback.
    /// Uniquely identifies the consent request in ABDM system.
    /// </summary>
    public string? ConsentRequestId { get; set; }

    /// <summary>
    /// ABDM ConsentId returned from on-notify callback.
    /// Set after patient approves the consent.
    /// </summary>
    public string? ConsentId { get; set; }

    /// <summary>
    /// Patient ABHA address (e.g., john@sbx).
    /// </summary>
    public string PatientAbhaAddress { get; set; } = string.Empty;

    /// <summary>
    /// Patient ABHA number (optional).
    /// </summary>
    public string? PatientAbhaNumber { get; set; }

    /// <summary>
    /// HIP (Health Information Provider) identifier.
    /// </summary>
    public string HipId { get; set; } = string.Empty;

    /// <summary>
    /// HIU (Health Information User) identifier.
    /// </summary>
    public string? HiuId { get; set; }

    /// <summary>
    /// Purpose code for the consent (e.g., TREATMENT, RESEARCH).
    /// </summary>
    public string? PurposeCode { get; set; }

    /// <summary>
    /// Purpose text describing why consent is being requested.
    /// </summary>
    public string? PurposeText { get; set; }

    /// <summary>
    /// JSON array of health information types being requested.
    /// Example: ["DiagnosticReport", "Prescription"]
    /// </summary>
    public string? HiTypesJson { get; set; }

    /// <summary>
    /// Permission start date (inclusive).
    /// </summary>
    public DateTime? PermissionFromUtc { get; set; }

    /// <summary>
    /// Permission end date (inclusive).
    /// </summary>
    public DateTime? PermissionToUtc { get; set; }

    /// <summary>
    /// Access mode (e.g., VIEW, STORE).
    /// </summary>
    public string? AccessMode { get; set; }

    /// <summary>
    /// Frequency unit for repeated access (e.g., HOUR, DAY, MONTH).
    /// </summary>
    public string? FrequencyUnit { get; set; }

    /// <summary>
    /// Frequency value (e.g., 1 for daily, 2 for twice daily).
    /// </summary>
    public int? FrequencyValue { get; set; }

    /// <summary>
    /// Number of times the frequency repeats.
    /// </summary>
    public int? FrequencyRepeats { get; set; }

    /// <summary>
    /// Current status of the consent request.
    /// Values: CREATED, REQUESTED, INITIATED, PENDING, GRANTED, DENIED, ARTEFACT_FETCHED, FAILED
    /// </summary>
    public string Status { get; set; } = "CREATED";

    /// <summary>
    /// Flag indicating if artefact has been fetched (true when Status = ARTEFACT_FETCHED).
    /// </summary>
    public bool ArtefactFetched { get; set; }

    /// <summary>
    /// Timestamp when the consent request was created.
    /// </summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>
    /// Timestamp when the request was last updated.
    /// </summary>
    public DateTime? UpdatedAtUtc { get; set; }

    /// <summary>
    /// Timestamp when the patient approved the consent.
    /// </summary>
    public DateTime? ApprovedAtUtc { get; set; }

    /// <summary>
    /// Timestamp when the patient rejected the consent.
    /// </summary>
    public DateTime? RejectedAtUtc { get; set; }

    /// <summary>
    /// Complete request payload sent to ABDM (for audit trail).
    /// </summary>
    public string? RequestPayload { get; set; }

    /// <summary>
    /// Complete response payload received from ABDM (for audit trail).
    /// </summary>
    public string? ResponsePayload { get; set; }
}
