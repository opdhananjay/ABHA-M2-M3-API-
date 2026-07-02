using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Interfaces
{
    /// <summary>
    /// Repository interface for HealthInformationRequest operations
    /// Handles CRUD operations for health information request callbacks (6.3.3)
    /// </summary>
    public interface IHealthInformationRequestRepository
    {
        /// <summary>
        /// Insert a new health information request record
        /// Called when 6.3.3 callback is received from ABDM
        /// </summary>
        Task InsertHealthInformationRequestAsync(HealthInformationRequestEntity entity);

        /// <summary>
        /// Retrieve health information request by TransactionId
        /// Used to fetch request details for processing (6.3.4, 6.3.5)
        /// </summary>
        Task<HealthInformationRequestEntity> GetByTransactionIdAsync(string transactionId);

        /// <summary>
        /// Retrieve health information request by RequestId
        /// Used for tracking specific ABDM requests
        /// </summary>
        Task<HealthInformationRequestEntity> GetByRequestIdAsync(string requestId);

        /// <summary>
        /// Retrieve all pending health information requests
        /// Used for background processing of data fetch and push
        /// </summary>
        Task<List<HealthInformationRequestEntity>> GetPendingRequestsAsync();

        /// <summary>
        /// Retrieve health information requests for a specific consent
        /// Used to find all data requests against a consent
        /// </summary>
        Task<List<HealthInformationRequestEntity>> GetByConsentIdAsync(string consentId);

        /// <summary>
        /// Update health information request status
        /// Called after each stage (ACKNOWLEDGED, DATA_FETCHED, ENCRYPTED, PUSHED)
        /// </summary>
        Task UpdateHealthInformationRequestAsync(HealthInformationRequestEntity entity);

        /// <summary>
        /// Update request status to ACKNOWLEDGED
        /// Called after sending 6.3.4 response
        /// </summary>
        Task UpdateStatusToAcknowledgedAsync(string transactionId);

        /// <summary>
        /// Update request status to PUSHED
        /// Called after successfully pushing data via 6.3.5
        /// </summary>
        Task UpdateStatusToPushedAsync(string transactionId, DateTime pushedAtUtc);

        /// <summary>
        /// Update request status to ERROR with error details
        /// Called if processing fails at any stage
        /// </summary>
        Task UpdateStatusToErrorAsync(string transactionId, string errorDetails);
    }
}
