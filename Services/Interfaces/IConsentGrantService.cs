using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;

namespace WEBABDMM2API.Services.Interfaces
{
    public interface IConsentGrantService
    {
        /// <summary>
        /// Process consent notification from ABDM (6.3.1).
        /// Called when patient grants or revokes consent.
        /// </summary>
        Task<ApiResponse<object>> ProcessConsentNotification(
            ConsentHipNotifyRequest request,
            string requestId,
            string hipId);

        /// <summary>
        /// Send on-notify acknowledgement to ABDM (6.3.2).
        /// Confirms HIP has received and processed the consent notification.
        /// </summary>
        Task ProcessConsentOnNotifyResponse(
            string requestId,
            string consentId,
            string cmId,
            string accessToken);

        /// <summary>
        /// Process ABDM's acknowledgement of on-notify response (6.3.2 response).
        /// </summary>
        Task ProcessConsentOnNotifyCallbackAcknowledgement(
            ConsentHipOnNotifyRequest request,
            string consentId,
            string cmId,
            string accessToken);

        /// <summary>
        /// Process health information request from HIU (6.3.3).
        /// Called when HIU requests patient's health data.
        /// Stores request in database and validates consent.
        /// </summary>
        Task ProcessHealthInformationRequestCallback(
            string consentId,
            string transactionId,
            string requestId,
            DateTime dateRangeFrom,
            DateTime dateRangeTo,
            string dataPushUrl,
            string accessToken,
            string cryptoAlgorithm,
            string curve,
            string dhPublicKey,
            string nonce,
            object requestPayload);
    }
}

