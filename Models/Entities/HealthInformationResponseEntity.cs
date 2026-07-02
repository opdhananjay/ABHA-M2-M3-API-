namespace WEBABDMM2API.Models.Entities;

/// <summary>
/// Represents a Health Information request/response transaction.
/// Tracks the complete flow: request → waiting → received → decrypted → parsed → completed.
/// </summary>
public sealed class HealthInformationResponseEntity
{
    /// <summary>Primary key - auto-incremented identity.</summary>
    public long Id { get; set; }

    /// <summary>Unique identifier for this request (UUID, generated during request).</summary>
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Transaction ID from ABDM (received in on-notify callback).</summary>
    public string? TransactionId { get; set; }

    /// <summary>Consent ID from ABDM (links to ConsentRequests table).</summary>
    public string ConsentId { get; set; } = string.Empty;

    /// <summary>Patient ABHA address.</summary>
    public string PatientAbhaAddress { get; set; } = string.Empty;

    /// <summary>HIP ID (Healthcare Information Provider).</summary>
    public string HipId { get; set; } = string.Empty;

    /// <summary>Current status: REQUESTED, WAITING, RECEIVED, DECRYPTED, FHIR_PARSED, COMPLETED, FAILED.</summary>
    public string Status { get; set; } = "REQUESTED";

    /// <summary>URL where HIP will POST encrypted FHIR bundle.</summary>
    public string? DataPushUrl { get; set; }

    /// <summary>Encryption algorithm (e.g., "ECDH", "RSA").</summary>
    public string? CryptoAlgorithm { get; set; }

    /// <summary>Elliptic curve used for ECDH (e.g., "P256", "P384").</summary>
    public string? Curve { get; set; }

    /// <summary>Public key for ECDH (PEM format).</summary>
    public string? PublicKey { get; set; }

    /// <summary>Nonce for encryption (random value sent with request).</summary>
    public string? Nonce { get; set; }

    /// <summary>Encrypted FHIR bundle received from HIP (base64-encoded).</summary>
    public string? EncryptedPayload { get; set; }

    /// <summary>Checksum of encrypted payload for integrity verification.</summary>
    public string? Checksum { get; set; }

    /// <summary>Decrypted and parsed FHIR bundle as JSON.</summary>
    public string? FhirBundleJson { get; set; }

    /// <summary>Timestamp when encrypted payload was received from HIP.</summary>
    public DateTime? ReceivedAtUtc { get; set; }

    /// <summary>Timestamp when payload was successfully decrypted.</summary>
    public DateTime? DecryptedAtUtc { get; set; }

    /// <summary>Timestamp when FHIR bundle was successfully parsed.</summary>
    public DateTime? ParsedAtUtc { get; set; }

    /// <summary>Timestamp when all processing completed and records saved.</summary>
    public DateTime? CompletedAtUtc { get; set; }

    /// <summary>Original request payload sent to ABDM (JSON).</summary>
    public string? RequestPayload { get; set; }

    /// <summary>Complete response/callback payload from HIP (JSON).</summary>
    public string? ResponsePayload { get; set; }

    /// <summary>Error message if status is FAILED.</summary>
    public string? ErrorMessage { get; set; }

    /// <summary>Timestamp when record was created.</summary>
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Timestamp when record was last updated.</summary>
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
