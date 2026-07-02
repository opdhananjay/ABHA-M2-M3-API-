namespace WEBABDMM2API.Models.Entities;

/// <summary>
/// Represents a patient profile share transaction.
/// Records all profile share attempts for audit and compliance.
/// </summary>
public sealed class ProfileShareTransactionEntity
{
    public long Id { get; set; }

    public string RequestId { get; set; } = string.Empty;

    public string TransactionId { get; set; } = string.Empty;

    // Patient info
    public string AbhaAddress { get; set; } = string.Empty;

    public string AbhaNumber { get; set; } = string.Empty;

    public string PatientName { get; set; } = string.Empty;

    public string PatientGender { get; set; } = string.Empty;

    public int DayOfBirth { get; set; }

    public int MonthOfBirth { get; set; }

    public int YearOfBirth { get; set; }

    public string PhoneNumber { get; set; } = string.Empty;

    public string? AddressLine { get; set; }

    public string? District { get; set; }

    public string? State { get; set; }

    public string? Pincode { get; set; }

    // Context info
    public string HipId { get; set; } = string.Empty;

    public string Context { get; set; } = string.Empty; // Counter ID

    public string HprId { get; set; } = string.Empty;

    public string Intent { get; set; } = string.Empty; // PROFILE_SHARE, PAYMENT, HEALTH_RECORD_SHARING

    // Location
    public string Latitude { get; set; } = string.Empty;

    public string Longitude { get; set; } = string.Empty;

    // Status tracking
    public string ShareStatus { get; set; } = string.Empty; // PENDING, SHARED, FAILED

    public string? TokenNumber { get; set; }

    public int ExpirySeconds { get; set; }

    // Timestamps
    public DateTime ShareInitiatedAtUtc { get; set; }

    public DateTime? SharedAtUtc { get; set; }

    public DateTime? AcknowledgedAtUtc { get; set; }

    public DateTime? UpdatedAtUtc { get; set; }

    // Full payloads for audit
    public string? RequestPayload { get; set; }

    public string? CallbackPayload { get; set; }

    public string? ResponsePayload { get; set; }

    public string? OnSharePayload { get; set; }

    public string? ErrorMessage { get; set; }
}
