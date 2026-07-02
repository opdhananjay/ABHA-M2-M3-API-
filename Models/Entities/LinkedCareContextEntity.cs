namespace WEBABDMM2API.Models.Entities;

/// <summary>
/// Represents a successfully linked care context record.
/// Stores ONE ROW per ABDM link callback with all patients/care contexts as JSON arrays.
/// 
/// Payload Structure from ABDM:
/// {
///   "abhaNumber": "91536782361862",
///   "abhaAddress": "abdulkalam.vthree@sbx",
///   "patient": [
///     {
///       "referenceNumber": "91178386101731@sbx",
///       "display": "HIP-HOSPITAL_Encounter_1...",
///       "careContexts": [
///         { "referenceNumber": "guid", "display": "Sugar Test" }
///       ],
///       "hiType": "Prescription",
///       "count": 1
///     }
///   ]
/// }
/// </summary>
public sealed class LinkedCareContextEntity
{
    public long Id { get; set; }

    // ========== ABHA PATIENT IDENTITY ==========
    /// <summary>ABHA address (e.g., "abdulkalam.vthree@sbx")</summary>
    public string AbhaAddress { get; set; } = string.Empty;

    /// <summary>ABHA number (e.g., "91536782361862")</summary>
    public string? AbhaNumber { get; set; }

    // ========== HIP REFERENCE ==========
    /// <summary>HIP ID that linked this care context</summary>
    public string HipId { get; set; } = string.Empty;

    // ========== PATIENTS & CARE CONTEXTS (stored as JSON arrays) ==========
    /// <summary>
    /// JSON array of all patients with their care contexts.
    /// Format: [{"referenceNumber":"...", "display":"...", "hiType":"...", "count":1, "careContexts":[...]}]
    /// </summary>
    public string? PatientsJson { get; set; }

    /// <summary>
    /// Total count of patients in this link request
    /// </summary>
    public int PatientCount { get; set; }

    /// <summary>
    /// Total count of care contexts across all patients
    /// </summary>
    public int CareContextCount { get; set; }

    // ========== ABDM LINKING METADATA ==========
    /// <summary>
    /// Request ID from ABDM link response (used for callback tracking)
    /// </summary>
    public string? LinkRequestId { get; set; }

    /// <summary>
    /// Reference number returned by ABDM in the link response
    /// </summary>
    public string? LinkReferenceNumber { get; set; }

    // ========== STATUS ==========
    /// <summary>Whether this care context is currently linked and active</summary>
    public bool IsLinked { get; set; } = true;

    // ========== TIMESTAMPS ==========
    /// <summary>When this care context was linked</summary>
    public DateTime LinkedAtUtc { get; set; }

    /// <summary>When this record was created in the system</summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>When this record was last updated</summary>
    public DateTime? UpdatedAtUtc { get; set; }

    /// <summary>When this care context was unlinked (soft delete)</summary>
    public DateTime? UnlinkedAtUtc { get; set; }

    // ========== AUDIT & DEBUG ==========
    /// <summary>
    /// Complete original LinkCareContextReq payload as JSON (for audit trail)
    /// </summary>
    public string? RawPayload { get; set; }
}