using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;

namespace WEBABDMM2API.Services.Interfaces
{
    /// <summary>
    /// Service for sending health information transfer status notifications to ABDM CM (6.3.6)
    /// 
    /// This service notifies the Consent Manager about:
    /// - HIP: Data transfer completion status (TRANSFERRED or FAILED)
    /// - HIU: Data receipt status (RECEIVED or FAILED)
    /// 
    /// For each care context, includes individual status (OK or ERRORED)
    /// </summary>
    public interface IHealthInformationNotifyService
    {
        /// <summary>
        /// Sends health information transfer status notification to ABDM CM (6.3.6)
        /// Called by HIP after pushing data to HIU (6.3.5)
        /// </summary>
        /// <param name="consentId">Patient consent ID</param>
        /// <param name="transactionId">Transaction ID from 6.3.3 request</param>
        /// <param name="sessionStatus">TRANSFERRED or FAILED (for HIP)</param>
        /// <param name="careContextStatuses">Status for each care context</param>
        /// <param name="hipId">HIP identifier</param>
        /// <param name="accessToken">Bearer token for ABDM authentication</param>
        /// <returns>Success/failure response from ABDM</returns>
        Task<ApiResponse<object>> NotifyHealthInformationTransferStatusAsync(
            string consentId,
            string transactionId,
            string sessionStatus,
            List<(string CareContextReference, string HiStatus, string? Description)> careContextStatuses,
            string hipId,
            string accessToken);

        /// <summary>
        /// Sends health information receipt notification to ABDM CM (6.3.6)
        /// Called by HIU after receiving data from HIP
        /// </summary>
        /// <param name="consentId">Patient consent ID</param>
        /// <param name="transactionId">Transaction ID from 6.3.3 request</param>
        /// <param name="sessionStatus">RECEIVED or FAILED (for HIU)</param>
        /// <param name="careContextStatuses">Status for each care context</param>
        /// <param name="hiuId">HIU identifier</param>
        /// <param name="accessToken">Bearer token for ABDM authentication</param>
        /// <returns>Success/failure response from ABDM</returns>
        Task<ApiResponse<object>> NotifyHealthInformationReceiptStatusAsync(
            string consentId,
            string transactionId,
            string sessionStatus,
            List<(string CareContextReference, string HiStatus, string? Description)> careContextStatuses,
            string hiuId,
            string accessToken);
    }
}
