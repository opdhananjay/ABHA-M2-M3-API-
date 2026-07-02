using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;

namespace WEBABDMM2API.Services.Interfaces
{
    /// <summary>
    /// Service for pushing encrypted health data to HIU (6.3.5).
    /// Handles the complete data push workflow including:
    /// - FHIR bundle preparation
    /// - Data encryption
    /// - Checksum generation
    /// - Data push to HIU via dataPushUrl
    /// </summary>
    public interface IHealthDataPushService
    {
        /// <summary>
        /// Pushes encrypted health data to HIU endpoint.
        /// Implements ABDM 6.3.5 specification for data notification.
        /// Also sends 6.3.6 notification to ABDM CM if consentId and hipId are provided.
        /// </summary>
        /// <param name="transactionId">Transaction ID from health information request</param>
        /// <param name="dataPushUrl">HIU endpoint URL for data notification</param>
        /// <param name="fhirBundleJson">Serialized FHIR bundle containing health data</param>
        /// <param name="keyMaterial">Encryption key material including DH public key and nonce</param>
        /// <param name="careContextReference">Reference to the care context</param>
        /// <param name="accessToken">Bearer token for authorization</param>
        /// <param name="consentId">Patient consent ID for 6.3.6 notification (optional)</param>
        /// <param name="hipId">HIP identifier for 6.3.6 notification (optional)</param>
        /// <returns>Success/failure response from data push</returns>
        Task<ApiResponse<object>> PushHealthDataToHiuAsync(
            string transactionId,
            string dataPushUrl,
            string fhirBundleJson,
            KeyMaterial keyMaterial,
            string careContextReference,
            string accessToken,
            string consentId = "",
            string hipId = "");

        /// <summary>
        /// Calculates SHA-256 checksum for encrypted content.
        /// Used for data integrity verification by HIU.
        /// </summary>
        string CalculateChecksum(string encryptedContent);
    }
}
