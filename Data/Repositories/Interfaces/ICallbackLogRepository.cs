using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Interfaces;

/// <summary>
/// Repository for storing all ABDM callback payloads for audit and debugging.
/// </summary>
public interface ICallbackLogRepository
{
    Task<long> InsertCallbackLogAsync(CallbackLogEntity entity);
    Task<List<CallbackLogEntity>> GetByTransactionIdAsync(string transactionId);
    Task<CallbackLogEntity?> GetByRequestIdAsync(string requestId);
}
