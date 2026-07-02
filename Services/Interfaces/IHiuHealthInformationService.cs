using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;

namespace WEBABDMM2API.Services.Interfaces;

/// <summary>
/// Service interface for HIU Health Information request/response operations.
/// Orchestrates complete data flow: request → decrypt → parse → save.
/// </summary>
public interface IHiuHealthInformationService
{
    /// <summary>
    /// Initiates a health information request for a specific consent.
    /// Generates ECDH key pair, nonce, and data push URL.
    /// Calls ABDM API to start the request.
    /// </summary>
    Task<ApiResponse<object>> RequestHealthInformationAsync(
        string consentId);

    /// <summary>
    /// Receives encrypted FHIR bundle from HIP via notification callback.
    /// Validates payload integrity and stores encrypted data.
    /// </summary>
    Task<ApiResponse<object>> ReceiveEncryptedBundleAsync(
        string transactionId,
        string encryptedPayload,
        string checksum,
        string responsePayload);

    /// <summary>
    /// Decrypts the FHIR bundle using HIU private key.
    /// </summary>
    Task<ApiResponse<object>> DecryptBundleAsync(
        string transactionId);

    /// <summary>
    /// Parses the decrypted FHIR bundle.
    /// Extracts patient demographics, diagnostic reports, observations, etc.
    /// </summary>
    Task<ApiResponse<object>> ParseFhirBundleAsync(
        string transactionId);

    /// <summary>
    /// Notifies ABDM that health information was received and processed.
    /// </summary>
    Task<ApiResponse<object>> NotifyAbdmTransferStatusAsync(
        string transactionId);

    /// <summary>
    /// Saves parsed health records into local database.
    /// </summary>
    Task<ApiResponse<object>> SaveHealthRecordsAsync(
        string transactionId);

    /// <summary>
    /// Retrieves complete health information response for a patient.
    /// </summary>
    Task<ApiResponse<object>> GetHealthInformationAsync(
        string patientAbhaAddress);
}
