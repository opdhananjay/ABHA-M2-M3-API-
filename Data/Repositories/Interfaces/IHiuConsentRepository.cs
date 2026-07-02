using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Interfaces;

/// <summary>
/// Repository interface for HIU consent request operations.
/// Manages persistence layer for ConsentRequests table.
/// </summary>
public interface IHiuConsentRepository
{
    /// <summary>
    /// Inserts a new consent request into the database.
    /// Called when HIU initiates a consent request.
    /// </summary>
    /// <param name="entity">The consent request entity to insert.</param>
    /// <returns>The newly inserted entity with Id populated.</returns>
    Task<ConsentRequestEntity> InsertConsentRequestAsync(ConsentRequestEntity entity);

    /// <summary>
    /// Updates consent request with init callback response data.
    /// Sets ConsentRequestId and Status to INITIATED.
    /// </summary>
    /// <param name="requestId">The RequestId of the consent request.</param>
    /// <param name="consentRequestId">The ConsentRequestId returned from ABDM.</param>
    /// <param name="responsePayload">The complete response payload from ABDM.</param>
    /// <returns>Number of rows affected.</returns>
    Task<int> UpdateConsentInitAsync(string requestId, string consentRequestId, string responsePayload);

    /// <summary>
    /// Updates consent request status based on status check callback.
    /// </summary>
    /// <param name="consentRequestId">The ConsentRequestId from ABDM.</param>
    /// <param name="newStatus">The new status (PENDING, GRANTED, DENIED, etc.).</param>
    /// <param name="responsePayload">The complete response payload from ABDM.</param>
    /// <returns>Number of rows affected.</returns>
    Task<int> UpdateConsentStatusAsync(string consentRequestId, string newStatus, string responsePayload);

    /// <summary>
    /// Updates consent request with notify callback data.
    /// Called when patient grants or denies consent.
    /// Sets ConsentId, Status, and ApprovedAtUtc or RejectedAtUtc.
    /// </summary>
    /// <param name="consentRequestId">The ConsentRequestId from ABDM.</param>
    /// <param name="consentId">The ConsentId granted by patient (if approved).</param>
    /// <param name="status">GRANTED or DENIED.</param>
    /// <param name="responsePayload">The complete response payload from ABDM.</param>
    /// <returns>Number of rows affected.</returns>
    Task<int> UpdateConsentNotifyAsync(string consentRequestId, string? consentId, string status, string responsePayload);

    /// <summary>
    /// Updates consent request with artefact fetch response data.
    /// Sets ArtefactFetched to true, Status to ARTEFACT_FETCHED, and stores permission details.
    /// </summary>
    /// <param name="consentId">The ConsentId.</param>
    /// <param name="permissionFromUtc">Permission start date.</param>
    /// <param name="permissionToUtc">Permission end date.</param>
    /// <param name="purposeCode">Purpose code from artefact.</param>
    /// <param name="purposeText">Purpose text from artefact.</param>
    /// <param name="accessMode">Access mode from artefact.</param>
    /// <param name="hiTypes">HI types as JSON from artefact.</param>
    /// <param name="frequencyUnit">Frequency unit from artefact.</param>
    /// <param name="frequencyValue">Frequency value from artefact.</param>
    /// <param name="frequencyRepeats">Frequency repeats from artefact.</param>
    /// <param name="responsePayload">The complete response payload from ABDM.</param>
    /// <returns>Number of rows affected.</returns>
    Task<int> UpdateConsentArtefactAsync(
        string consentId,
        DateTime? permissionFromUtc,
        DateTime? permissionToUtc,
        string? purposeCode,
        string? purposeText,
        string? accessMode,
        string? hiTypes,
        string? frequencyUnit,
        int? frequencyValue,
        int? frequencyRepeats,
        string responsePayload);

    /// <summary>
    /// Retrieves a consent request by RequestId.
    /// </summary>
    /// <param name="requestId">The RequestId to search for.</param>
    /// <returns>The consent request entity if found; null otherwise.</returns>
    Task<ConsentRequestEntity?> GetConsentByRequestIdAsync(string requestId);

    /// <summary>
    /// Retrieves a consent request by ConsentRequestId.
    /// </summary>
    /// <param name="consentRequestId">The ConsentRequestId to search for.</param>
    /// <returns>The consent request entity if found; null otherwise.</returns>
    Task<ConsentRequestEntity?> GetConsentByConsentRequestIdAsync(string consentRequestId);

    /// <summary>
    /// Retrieves a consent request by ConsentId.
    /// </summary>
    /// <param name="consentId">The ConsentId to search for.</param>
    /// <returns>The consent request entity if found; null otherwise.</returns>
    Task<ConsentRequestEntity?> GetConsentByConsentIdAsync(string consentId);

    /// <summary>
    /// Retrieves all pending consent requests for a patient.
    /// Pending = Status in (REQUESTED, INITIATED, PENDING).
    /// </summary>
    /// <param name="patientAbhaAddress">The patient ABHA address.</param>
    /// <returns>List of pending consent requests.</returns>
    Task<List<ConsentRequestEntity>> GetPendingRequestsAsync(string patientAbhaAddress);

    /// <summary>
    /// Retrieves all approved consent requests for a patient.
    /// Approved = Status = GRANTED.
    /// </summary>
    /// <param name="patientAbhaAddress">The patient ABHA address.</param>
    /// <returns>List of approved consent requests.</returns>
    Task<List<ConsentRequestEntity>> GetApprovedRequestsAsync(string patientAbhaAddress);

    /// <summary>
    /// Retrieves all consent requests for a patient with pagination.
    /// </summary>
    /// <param name="patientAbhaAddress">The patient ABHA address.</param>
    /// <param name="pageNumber">Page number (1-based).</param>
    /// <param name="pageSize">Number of records per page.</param>
    /// <returns>List of consent requests for the page.</returns>
    Task<List<ConsentRequestEntity>> GetConsentRequestsByPatientAsync(string patientAbhaAddress, int pageNumber, int pageSize);

    /// <summary>
    /// Retrieves all consent requests with a specific status.
    /// </summary>
    /// <param name="status">The status to filter by.</param>
    /// <param name="pageNumber">Page number (1-based).</param>
    /// <param name="pageSize">Number of records per page.</param>
    /// <returns>List of consent requests with the specified status.</returns>
    Task<List<ConsentRequestEntity>> GetConsentRequestsByStatusAsync(string status, int pageNumber, int pageSize);

    /// <summary>
    /// Counts pending consent requests for a patient.
    /// </summary>
    /// <param name="patientAbhaAddress">The patient ABHA address.</param>
    /// <returns>Total count of pending requests.</returns>
    Task<int> CountPendingRequestsAsync(string patientAbhaAddress);

    /// <summary>
    /// Counts approved consent requests for a patient.
    /// </summary>
    /// <param name="patientAbhaAddress">The patient ABHA address.</param>
    /// <returns>Total count of approved requests.</returns>
    Task<int> CountApprovedRequestsAsync(string patientAbhaAddress);
}
