using WEBABDMM2API.Models.Entities;
using WEBABDMM2API.Models.Enums;

namespace WEBABDMM2API.Data.Repositories.Interfaces;

/// <summary>
/// Repository for managing User-Initiated workflow transaction state in the database.
/// </summary>
public interface IUserInitiatedTransactionRepository
{
    Task<UserInitiatedTransactionEntity?> GetByTransactionIdAsync(string transactionId);
    Task<UserInitiatedTransactionEntity?> GetByRequestIdAsync(string requestId);
    Task<UserInitiatedTransactionEntity?> GetLatestByAbhaAddressAsync(string abhaAddress);
    Task<long> InsertTransactionAsync(UserInitiatedTransactionEntity entity);
    Task<bool> UpdateStepAsync(string transactionId, UserInitiatedStep step, UserInitiatedStatus status, string? errorMessage = null);
    Task<bool> UpdatePatientDetailsAsync(string transactionId, string? patientId, string? patientName, string? gender, int? yearOfBirth, string? mobileNumber, string? abhaNumber);
    Task<bool> SetDiscoveredCareContextsAsync(string transactionId, string careContextsJson);
    Task<bool> SetLinkReferenceAsync(string transactionId, string linkReferenceNumber, string authenticationType);
    Task<bool> SetLinkRequestIdAsync(string transactionId, string linkRequestId);
    Task<bool> MarkDiscoveryCompletedAsync(string transactionId);
    Task<bool> MarkLinkCompletedAsync(string transactionId);
    Task<UserInitiatedTransactionEntity?> GetLatestTransactionWithinSecondsAsync(int seconds = 360);
    Task<bool> SetRequestPayloadAsync(string transactionId, string requestPayload);
    Task<bool> SetResponsePayloadAsync(string transactionId, string responsePayload);
}