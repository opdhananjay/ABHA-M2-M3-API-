using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Interfaces;

/// <summary>
/// Repository interface for Health Information request/response operations.
/// </summary>
public interface IHealthInformationResponseRepository
{
    /// <summary>
    /// Inserts a new health information request record.
    /// </summary>
    Task<HealthInformationResponseEntity> InsertHealthInformationRequestAsync(
        HealthInformationResponseEntity entity);

    /// <summary>
    /// Updates status to WAITING and stores data push URL.
    /// </summary>
    Task<int> UpdateWaitingStatusAsync(
        string requestId,
        string dataPushUrl);

    /// <summary>
    /// Saves encrypted payload received from HIP.
    /// Updates status to RECEIVED.
    /// </summary>
    Task<int> SaveEncryptedPayloadAsync(
        string transactionId,
        string encryptedPayload,
        string checksum,
        string responsePayload);

    /// <summary>
    /// Saves decrypted FHIR bundle and updates status to DECRYPTED.
    /// </summary>
    Task<int> SaveDecryptedBundleAsync(
        string transactionId,
        string fhirBundleJson);

    /// <summary>
    /// Updates status to FHIR_PARSED.
    /// </summary>
    Task<int> UpdateFhirParsedStatusAsync(
        string transactionId);

    /// <summary>
    /// Updates status to COMPLETED.
    /// </summary>
    Task<int> UpdateCompletedStatusAsync(
        string transactionId);

    /// <summary>
    /// Updates status to FAILED with error message.
    /// </summary>
    Task<int> UpdateFailedStatusAsync(
        string transactionId,
        string errorMessage);

    /// <summary>
    /// Retrieves a health information response by transaction ID.
    /// </summary>
    Task<HealthInformationResponseEntity?> GetByTransactionIdAsync(
        string transactionId);

    /// <summary>
    /// Retrieves all health information responses for a consent.
    /// </summary>
    Task<List<HealthInformationResponseEntity>> GetByConsentIdAsync(
        string consentId);

    /// <summary>
    /// Retrieves all completed health information for a patient.
    /// </summary>
    Task<List<HealthInformationResponseEntity>> GetCompletedByPatientAsync(
        string patientAbhaAddress);

    /// <summary>
    /// Retrieves a health information response by request ID.
    /// </summary>
    Task<HealthInformationResponseEntity?> GetByRequestIdAsync(
        string requestId);
}
