using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Interfaces;

/// <summary>
/// Repository interface for managing patient profile share transactions.
/// Handles CRUD operations for profile share audit trail.
/// </summary>
public interface IProfileShareTransactionRepository
{
    /// <summary>
    /// Insert a new profile share transaction record.
    /// </summary>
    Task<long> InsertProfileShareTransactionAsync(ProfileShareTransactionEntity entity);

    /// <summary>
    /// Get transaction by RequestId.
    /// </summary>
    Task<ProfileShareTransactionEntity?> GetByRequestIdAsync(string requestId);

    /// <summary>
    /// Get transaction by TransactionId.
    /// </summary>
    Task<ProfileShareTransactionEntity?> GetByTransactionIdAsync(string transactionId);

    /// <summary>
    /// Get all transactions for a patient (ABHA address).
    /// </summary>
    Task<List<ProfileShareTransactionEntity>> GetByAbhaAddressAsync(string abhaAddress);

    /// <summary>
    /// Get transactions by HIP ID.
    /// </summary>
    Task<List<ProfileShareTransactionEntity>> GetByHipIdAsync(string hipId);

    /// <summary>
    /// Get transactions by counter context.
    /// </summary>
    Task<List<ProfileShareTransactionEntity>> GetByContextAsync(string context);

    /// <summary>
    /// Update transaction status.
    /// </summary>
    Task<bool> UpdateShareStatusAsync(string transactionId, string status, string? errorMessage = null);

    /// <summary>
    /// Update transaction with callback details.
    /// </summary>
    Task<bool> UpdateWithCallbackAsync(string transactionId, string callbackPayload, DateTime sharedAtUtc);

    /// <summary>
    /// Update transaction with on-share response.
    /// </summary>
    Task<bool> UpdateWithOnShareResponseAsync(string transactionId, string responsePayload, string tokenNumber, int expirySeconds);

    /// <summary>
    /// Mark transaction as acknowledged.
    /// </summary>
    Task<bool> MarkAcknowledgedAsync(string transactionId);

    /// <summary>
    /// Get pending share transactions (not yet acknowledged).
    /// </summary>
    Task<List<ProfileShareTransactionEntity>> GetPendingSharesAsync();

    /// <summary>
    /// Get expired transactions (share older than specified minutes).
    /// </summary>
    Task<List<ProfileShareTransactionEntity>> GetExpiredSharesAsync(int minutesOld = 30);
}
