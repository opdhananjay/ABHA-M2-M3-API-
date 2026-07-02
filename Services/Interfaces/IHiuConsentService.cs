using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;

namespace WEBABDMM2API.Services.Interfaces;

/// <summary>
/// Service interface for HIU consent request operations.
/// Orchestrates consent request flow: init → status check → notify → fetch artefact.
/// </summary>
public interface IHiuConsentService
{
    /// <summary>
    /// Initiates a new consent request with ABDM.
    /// Called by frontend to start the consent request process.
    /// API handles access token generation internally.
    /// POST /api/hiecm/consent/v3/request/init
    /// </summary>
    /// <param name="request">The consent request details from HIU.</param>
    /// <returns>API response containing request metadata.</returns>
    Task<HiuConsentApiResponse<object>> InitiateConsentRequestAsync(
        HiuConsentInitiateRequest request);

    /// <summary>
    /// Processes the on-init callback from ABDM.
    /// Called when ABDM receives and validates the consent request.
    /// Updates ConsentRequestId and Status to INITIATED.
    /// POST /api/v3/hiu/consent/request/on-init
    /// </summary>
    /// <param name="requestId">The RequestId from the callback.</param>
    /// <param name="consentRequestId">The ConsentRequestId assigned by ABDM.</param>
    /// <param name="responsePayload">The complete response payload for audit.</param>
    /// <returns>API response acknowledging receipt.</returns>
    Task<HiuConsentApiResponse<object>> ProcessConsentInitCallbackAsync(
        string requestId,
        string consentRequestId,
        string responsePayload);

    /// <summary>
    /// Checks the current status of a consent request with ABDM.
    /// Can be called by frontend to refresh consent status.
    /// API handles access token generation internally.
    /// POST /api/hiecm/consent/v3/request/status
    /// </summary>
    /// <param name="consentRequestId">The ConsentRequestId to check.</param>
    /// <returns>API response with current consent status.</returns>
    Task<HiuConsentApiResponse<object>> CheckConsentStatusAsync(
        string consentRequestId);

    /// <summary>
    /// Processes the on-status callback from ABDM.
    /// Called when ABDM responds to a status check request.
    /// Updates Status based on ABDM response.
    /// POST /api/v3/hiu/consent/request/on-status
    /// </summary>
    /// <param name="consentRequestId">The ConsentRequestId.</param>
    /// <param name="status">The current status from ABDM.</param>
    /// <param name="responsePayload">The complete response payload for audit.</param>
    /// <returns>API response acknowledging receipt.</returns>
    Task<HiuConsentApiResponse<object>> ProcessConsentStatusCallbackAsync(
        string consentRequestId,
        string status,
        string responsePayload);

    /// <summary>
    /// Processes the consent notify callback from ABDM.
    /// Called when patient grants or denies the consent request.
    /// Updates ConsentId, Status, and ApprovedAtUtc or RejectedAtUtc.
    /// POST /api/v3/hiu/consent/request/notify
    /// </summary>
    /// <param name="consentRequestId">The ConsentRequestId from callback.</param>
    /// <param name="consentId">The ConsentId (if granted), otherwise null.</param>
    /// <param name="status">GRANTED or DENIED.</param>
    /// <param name="responsePayload">The complete response payload for audit.</param>
    /// <returns>API response acknowledging receipt.</returns>
    Task<HiuConsentApiResponse<object>> ProcessConsentNotifyCallbackAsync(
        string consentRequestId,
        string? consentId,
        string status,
        string responsePayload);

    /// <summary>
    /// Sends acknowledgement to ABDM for consent notify callback.
    /// POST /api/hiecm/consent/v3/request/hiu/on-notify
    /// </summary>
    /// <param name="consentId">The ConsentId being acknowledged.</param>
    /// <param name="accessToken">ABDM access token for authentication.</param>
    /// <returns>API response from ABDM.</returns>
    Task<HiuConsentApiResponse<object>> SendConsentNotifyAcknowledgementAsync(
        string consentId,
        string consentRequestId,
        string accessToken);

    /// <summary>
    /// Fetches consent artefact from ABDM.
    /// Called by frontend to retrieve the signed consent details.
    /// API handles access token generation internally.
    /// POST /api/hiecm/consent/v3/fetch
    /// </summary>
    /// <param name="consentId">The ConsentId to fetch artefact for.</param>
    /// <returns>API response containing consent artefact.</returns>
    Task<HiuConsentApiResponse<object>> FetchConsentArtefactAsync(
        string consentId);

    /// <summary>
    /// Processes the on-fetch callback from ABDM.
    /// Called when ABDM responds with the consent artefact.
    /// Updates Status to ARTEFACT_FETCHED and stores permission details.
    /// POST /api/v3/hiu/consent/on-fetch
    /// </summary>
    /// <param name="consentId">The ConsentId for which artefact was fetched.</param>
    /// <param name="artefact">The consent artefact from ABDM.</param>
    /// <param name="responsePayload">The complete response payload for audit.</param>
    /// <returns>API response acknowledging receipt.</returns>
    Task<HiuConsentApiResponse<object>> ProcessConsentArtefactCallbackAsync(
        string consentId,
        ConsentArtefact? artefact,
        string responsePayload);

    /// <summary>
    /// Retrieves pending consent requests for a patient.
    /// Frontend uses this to display "pending" requests.
    /// </summary>
    /// <param name="patientAbhaAddress">The patient ABHA address.</param>
    /// <returns>List of pending consent request summaries.</returns>
    Task<List<ConsentRequestSummary>> GetPendingRequestsAsync(string patientAbhaAddress);

    /// <summary>
    /// Retrieves approved consent requests for a patient.
    /// Frontend uses this to display approved requests with "Fetch Records" button.
    /// </summary>
    /// <param name="patientAbhaAddress">The patient ABHA address.</param>
    /// <returns>List of approved consent request summaries.</returns>
    Task<List<ConsentRequestSummary>> GetApprovedRequestsAsync(string patientAbhaAddress);

    /// <summary>
    /// Retrieves all consent requests for a patient with pagination.
    /// Frontend uses this for list view with filtering and sorting.
    /// </summary>
    /// <param name="patientAbhaAddress">The patient ABHA address.</param>
    /// <param name="pageNumber">Page number (1-based).</param>
    /// <param name="pageSize">Number of records per page.</param>
    /// <returns>List of consent request summaries for the page.</returns>
    Task<List<ConsentRequestSummary>> GetConsentRequestsByPatientAsync(string patientAbhaAddress, int pageNumber, int pageSize);

    /// <summary>
    /// Retrieves consent request details by ConsentRequestId.
    /// Frontend uses this to display detailed view of a specific request.
    /// </summary>
    /// <param name="consentRequestId">The ConsentRequestId to retrieve.</param>
    /// <returns>Detailed consent request summary if found; null otherwise.</returns>
    Task<ConsentRequestSummary?> GetConsentRequestDetailsAsync(string consentRequestId);

    /// <summary>
    /// Retrieves consent request details by ConsentId.
    /// Used after artefact is fetched to get complete consent details.
    /// </summary>
    /// <param name="consentId">The ConsentId to retrieve.</param>
    /// <returns>Detailed consent request summary if found; null otherwise.</returns>
    Task<ConsentRequestSummary?> GetConsentRequestByConsentIdAsync(string consentId);
}
