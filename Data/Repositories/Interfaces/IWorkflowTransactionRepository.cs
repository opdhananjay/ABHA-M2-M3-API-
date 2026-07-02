using WEBABDMM2API.Models.Entities;
using WEBABDMM2API.Models.Enums;

namespace WEBABDMM2API.Data.Repositories.Interfaces;

/// <summary>
/// Repository for managing workflow transaction state in the database.
/// </summary>
public interface IWorkflowTransactionRepository
{
    Task<WorkflowTransactionEntity?> GetByTransactionIdAsync(string transactionId);
    Task<WorkflowTransactionEntity?> GetByRequestIdAsync(string requestId);
    Task<WorkflowTransactionEntity> GetLatestActiveByAbhaAddressAsync(string abhaAddress);
    Task<long> InsertTransactionAsync(WorkflowTransactionEntity entity);
    Task<bool> UpdateStepAsync(string transactionId, WorkflowStep step, WorkflowStatus status, string? errorMessage = null);
    Task<bool> SetLinkTokenAsync(string transactionId, string linkToken);
    Task<bool> SetLinkRequestIdAsync(string transactionId, string linkRequestId);
    Task<bool> SetCareContextRequestIdAsync(string transactionId, string careContextRequestId);
    Task<bool> SetNotifyRequestIdAsync(string transactionId, string notifyRequestId);
    Task<bool> SetSmsRequestIdAsync(string transactionId, string smsRequestId);
    Task<bool> SetRequestPayloadCareContextAsync(string transactionId, string requestPayloadCareContext);
    Task<WorkflowTransactionEntity?> GetLatestTransactionWithinSecondsAsync(int seconds = 120);
}
