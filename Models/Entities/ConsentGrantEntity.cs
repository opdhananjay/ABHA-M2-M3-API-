namespace WEBABDMM2API.Models.Entities;

public sealed class ConsentGrantEntity
{
    public long Id { get; set; }

    public string ConsentId { get; set; } = string.Empty;

    public string? RequestId { get; set; }

    public string PatientAbhaAddress { get; set; } = string.Empty;

    public string? HipId { get; set; }

    public string? HiuId { get; set; }

    /// <summary>
    /// GRANTED / REVOKED
    /// </summary>
    public string Status { get; set; } = string.Empty;

    public string? PurposeCode { get; set; }

    public string? PurposeText { get; set; }

    public string? PurposeRefUri { get; set; }

    /// <summary>
    /// Serialized JSON array.
    /// Example: ["Prescription","DiagnosticReport"]
    /// </summary>
    public string? HiTypesJson { get; set; }

    public string? AccessMode { get; set; }

    public DateTime? PermissionFromUtc { get; set; }

    public DateTime? PermissionToUtc { get; set; }

    public DateTime? DataEraseAtUtc { get; set; }

    public string? FrequencyUnit { get; set; }

    public int? FrequencyValue { get; set; }

    public int? FrequencyRepeats { get; set; }

    public string? Signature { get; set; }

    /// <summary>
    /// Indicates if HIP acknowledged receipt of consent notification.
    /// </summary>
    public bool IsAcknowledgedByHip { get; set; }

    public DateTime CreatedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    public DateTime? RevokedAtUtc { get; set; }

    public string? RequestPayload { get; set; }

    public string? ResponsePayload { get; set; }
}