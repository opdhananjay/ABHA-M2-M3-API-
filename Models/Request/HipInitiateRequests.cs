using System.ComponentModel.DataAnnotations;

namespace WEBABDMM2API.Models.Request;

/// <summary>
/// Request body for ABDM link token generation (HIP initiated linking).
/// </summary>
public sealed class LinkTokenGenerationRequest
{
    public string? abhaAddress { get; set; }

    public long? abhaNumber { get; set; }

    public string name { get; set; } = string.Empty;

    public string gender { get; set; } = string.Empty;

    public int yearOfBirth { get; set; }
}

/// <summary>
/// Request body for linking a care context with an ABHA address.
/// </summary>
public sealed class LinkCareContextRequest
{
    [Required]
    public string RequestId { get; set; } = Guid.NewGuid().ToString();

    [Required]
    public string Timestamp { get; set; } = DateTimeOffset.UtcNow.ToString("o");

    [Required]
    public string LinkToken { get; set; } = string.Empty;

    [Required]
    public string AbhaAddress { get; set; } = string.Empty;

    [Required]
    public string PatientReference { get; set; } = string.Empty;

    [Required]
    public string PatientDisplay { get; set; } = string.Empty;

    [Required]
    public string CareContextReference { get; set; } = string.Empty;

    [Required]
    public string CareContextDisplay { get; set; } = string.Empty;

    [Required]
    public string HipId { get; set; } = string.Empty;
}


// Added by Dhananjay 20260516 

public sealed class LinkCareContextReq
{
    public string? AbhaAddress { get; set; }
    public string? AbhaNumber { get; set; }
    //public string HipId { get; set; } = string.Empty;
    public string LinkToken { get; set; } = string.Empty;
    public List<PatientLinkRequest> Patient { get; set; } = new();
}

public sealed class PatientLinkRequest
{
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Display { get; set; } = string.Empty;
    public List<CareContextRequest> CareContexts { get; set; } = new();
    public string HiType { get; set; } = string.Empty;
    public int Count { get; set; }
}

public sealed class CareContextRequest
{
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Display { get; set; } = string.Empty;
}



/// <summary>
/// Request to fetch all patient links for a given patient identifier.
/// </summary>
public sealed class GetAllPatientLinksRequest
{
    [Required]
    public string RequestId { get; set; } = Guid.NewGuid().ToString();

    [Required]
    public string Timestamp { get; set; } = DateTimeOffset.UtcNow.ToString("o");

    [Required]
    public string PatientId { get; set; } = string.Empty;
}

/// <summary>
/// Request body for notifying ABDM about a care context update.
/// Called after HIP updates a health record to notify subscribed HIUs.
/// 
/// ABDM API: POST /api/hiecm/hip/v3/link/context/notify
/// 
/// Example JSON payload:
/// {
///   "notification": {
///     "patient": {
///       "id": "user_122@sbx"
///     },
///     "careContext": {
///       "patientReference": "batman@tmh",
///       "careContextReference": "Episode1"
///     },
///     "hiTypes": ["Prescription", "OPConsultation"],
///     "date": "2024-05-30T05:21:34.155Z",
///     "hip": {
///       "id": "demo-hip-261222"
///     }
///   }
/// }
/// </summary>
public sealed class NotifyCareContextRequest
{
    [Required]
    public NotifyCareContextNotification Notification { get; set; } = new();
}

/// <summary>
/// Nested notification object containing care context update details.
/// </summary>
public sealed class NotifyCareContextNotification
{
    /// <summary>
    /// Patient whose record was updated
    /// </summary>
    [Required]
    public NotifyPatient Patient { get; set; } = new();

    /// <summary>
    /// Care context that was updated
    /// </summary>
    [Required]
    public NotifyCareContext CareContext { get; set; } = new();

    /// <summary>
    /// Types of health information that were updated.
    /// Valid values: Prescription, DiagnosticReport, OPConsultation, 
    /// DischargeSummary, ImmunizationRecord, HealthDocumentRecord, WellnessRecord
    /// </summary>
    [Required]
    public List<string> HiTypes { get; set; } = [];

    /// <summary>
    /// UTC timestamp when the update occurred (ISO 8601 format)
    /// Example: "2024-05-30T05:21:34.155Z"
    /// </summary>
    [Required]
    public DateTime Date { get; set; }

    /// <summary>
    /// HIP that performed the update
    /// </summary>
    [Required]
    public NotifyHip Hip { get; set; } = new();
}

/// <summary>
/// Patient information - contains ABHA address
/// </summary>
public sealed class NotifyPatient
{
    /// <summary>
    /// ABHA address of the patient (e.g., "user_122@sbx")
    /// </summary>
    [Required]
    public string Id { get; set; } = string.Empty;
}

/// <summary>
/// Care context details - which record was updated
/// </summary>
public sealed class NotifyCareContext
{
    /// <summary>
    /// Patient reference at the HIP (e.g., "batman@tmh", patient ID in your system)
    /// </summary>
    [Required]
    public string PatientReference { get; set; } = string.Empty;

    /// <summary>
    /// Care context reference (e.g., "Episode1", encounter ID, episode ID)
    /// </summary>
    [Required]
    public string CareContextReference { get; set; } = string.Empty;
}

/// <summary>
/// HIP information
/// </summary>
public sealed class NotifyHip
{
    /// <summary>
    /// HIP identifier (e.g., "demo-hip-261222", your HIP ID)
    /// </summary>
    [Required]
    public string Id { get; set; } = string.Empty;
}

/// <summary>
/// Request body for sending SMS notification to a patient.
/// </summary>
public sealed class SmsNotificationRequest
{
    public string? RequestId { get; set; } = Guid.NewGuid().ToString();
    public string? Timestamp { get; set; } = DateTimeOffset.UtcNow.ToString("o");

    [Required]
    public string AbhaAddress { get; set; }

    [Required]
    public SmsNotification Notification { get; set; } = new();

}

public sealed class SmsNotification
{
    public string PhoneNo { get; set; } = string.Empty;

    [Required]
    public SmsHip Hip { get; set; } = new();
}

public sealed class SmsHip
{
    [Required]
    public string Id { get; set; }
        = string.Empty;

    [Required]
    public string Name { get; set; }
        = string.Empty;
}