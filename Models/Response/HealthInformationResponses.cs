namespace WEBABDMM2API.Models.Response;

/// <summary>
/// Response for health information request initiation.
/// </summary>
public sealed class HealthInformationRequestResponse
{
    /// <summary>Unique request identifier.</summary>
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Current status of the request.</summary>
    public string Status { get; set; } = "REQUESTED";

    /// <summary>Timestamp when request was initiated.</summary>
    public DateTime CreatedAtUtc { get; set; }

    /// <summary>Expected date/time for data to be received.</summary>
    public DateTime? ExpectedByUtc { get; set; }
}

/// <summary>
/// Response for health information retrieval.
/// Contains decrypted and parsed FHIR bundle.
/// </summary>
public sealed class HealthInformationResponse
{
    /// <summary>Request ID for this transaction.</summary>
    public string RequestId { get; set; } = string.Empty;

    /// <summary>Transaction ID from ABDM.</summary>
    public string? TransactionId { get; set; }

    /// <summary>Consent ID used.</summary>
    public string ConsentId { get; set; } = string.Empty;

    /// <summary>Current processing status.</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Decrypted FHIR bundle (JSON).</summary>
    public object? FhirBundle { get; set; }

    /// <summary>Patient demographics extracted from bundle.</summary>
    public PatientDemographics? Patient { get; set; }

    /// <summary>List of diagnostic reports.</summary>
    public List<DiagnosticReportSummary> DiagnosticReports { get; set; } = [];

    /// <summary>List of observations.</summary>
    public List<ObservationSummary> Observations { get; set; } = [];

    /// <summary>List of prescriptions.</summary>
    public List<PrescriptionSummary> Prescriptions { get; set; } = [];

    /// <summary>List of encounters.</summary>
    public List<EncounterSummary> Encounters { get; set; } = [];

    /// <summary>Timestamp when data was received from HIP.</summary>
    public DateTime? ReceivedAtUtc { get; set; }

    /// <summary>Timestamp when data was decrypted.</summary>
    public DateTime? DecryptedAtUtc { get; set; }

    /// <summary>Timestamp when FHIR was parsed.</summary>
    public DateTime? ParsedAtUtc { get; set; }

    /// <summary>Timestamp when processing completed.</summary>
    public DateTime? CompletedAtUtc { get; set; }

    /// <summary>Error message if processing failed.</summary>
    public string? ErrorMessage { get; set; }
}

/// <summary>Patient demographics from FHIR.</summary>
public sealed class PatientDemographics
{
    public string? ResourceId { get; set; }
    public string? Identifier { get; set; }
    public string? Name { get; set; }
    public string? Gender { get; set; }
    public DateTime? DateOfBirth { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Email { get; set; }
    public string? Address { get; set; }
}

/// <summary>Summary of a diagnostic report.</summary>
public sealed class DiagnosticReportSummary
{
    public string? ResourceId { get; set; }
    public string? Status { get; set; }
    public string? Code { get; set; }
    public string? Title { get; set; }
    public DateTime? EffectiveDate { get; set; }
    public string? Conclusion { get; set; }
}

/// <summary>Summary of an observation.</summary>
public sealed class ObservationSummary
{
    public string? ResourceId { get; set; }
    public string? Status { get; set; }
    public string? Code { get; set; }
    public string? Value { get; set; }
    public string? Unit { get; set; }
    public DateTime? EffectiveDate { get; set; }
}

/// <summary>Summary of a prescription.</summary>
public sealed class PrescriptionSummary
{
    public string? ResourceId { get; set; }
    public string? Status { get; set; }
    public string? MedicationCode { get; set; }
    public string? MedicationName { get; set; }
    public string? Dosage { get; set; }
    public string? Instructions { get; set; }
    public DateTime? AuthoredDate { get; set; }
}

/// <summary>Summary of an encounter.</summary>
public sealed class EncounterSummary
{
    public string? ResourceId { get; set; }
    public string? Status { get; set; }
    public string? Type { get; set; }
    public DateTime? StartDate { get; set; }
    public DateTime? EndDate { get; set; }
    public string? Reason { get; set; }
}
