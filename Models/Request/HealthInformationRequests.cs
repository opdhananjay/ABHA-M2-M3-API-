namespace WEBABDMM2API.Models.Request;

/// <summary>
/// Request to initiate health information request for a consent.
/// </summary>
public sealed class HealthInformationRequestDto
{
    /// <summary>Consent ID from ABDM notify callback.</summary>
    public string ConsentId { get; set; } = string.Empty;

    /// <summary>Patient ABHA address.</summary>
    public string PatientAbhaAddress { get; set; } = string.Empty;
}

/// <summary>
/// Health Information encrypted notification from HIP.
/// Received as callback at /api/v3/hiu/data/notification.
/// </summary>
public sealed class HealthInformationNotificationRequest
{
    /// <summary>Transaction ID for this transfer.</summary>
    public string TransactionId { get; set; } = string.Empty;

    /// <summary>Encrypted FHIR bundle (base64-encoded).</summary>
    public string Entries { get; set; } = string.Empty;

    /// <summary>Checksum for payload integrity.</summary>
    public string Checksum { get; set; } = string.Empty;

    /// <summary>Key material for decryption.</summary>
    public KeyMaterial? KeyMaterial { get; set; }
}

/// <summary>
/// Transfer status notification to ABDM.
/// </summary>
public sealed class HealthInformationTransferStatusRequest
{
    /// <summary>Session status (RECEIVED, FAILED, etc.).</summary>
    public string SessionStatus { get; set; } = "RECEIVED";

    /// <summary>Transfer ID from ABDM.</summary>
    public string TransferId { get; set; } = string.Empty;

    /// <summary>HIU status response.</summary>
    public HealthInformationStatusResponse? StatusResponse { get; set; }
}

/// <summary>
/// HIU status in transfer response.
/// </summary>
public sealed class HealthInformationStatusResponse
{
    /// <summary>HIU status (OK, ERROR).</summary>
    public string HiuStatus { get; set; } = "OK";

    /// <summary>Error message if HIU status is ERROR.</summary>
    public string? ErrorMessage { get; set; }
}
