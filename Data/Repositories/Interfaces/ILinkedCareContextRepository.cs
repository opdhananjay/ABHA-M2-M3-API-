using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Interfaces;

/// <summary>
/// Repository interface for LinkedCareContexts table.
/// Stores ONE ROW per ABDM link callback with patients/care contexts as JSON arrays.
/// </summary>
public interface ILinkedCareContextRepository
{
    /// <summary>
    /// Inserts a new linked care context record.
    /// Called after successful care context linking callback.
    /// </summary>
    Task InsertAsync(LinkedCareContextEntity entity);

    /// <summary>
    /// Retrieves all active linked care contexts for a given ABHA address.
    /// </summary>
    Task<List<LinkedCareContextEntity>> GetByAbhaAddressAsync(string abhaAddress);

    /// <summary>
    /// Retrieves a linked care context by LinkRequestId.
    /// </summary>
    Task<LinkedCareContextEntity?> GetByLinkRequestIdAsync(string linkRequestId);

    /// <summary>
    /// Retrieves all linked care contexts for a specific HIP and ABHA address.
    /// </summary>
    Task<List<LinkedCareContextEntity>> GetByAbhaAndHipAsync(string abhaAddress, string hipId);

    /// <summary>
    /// Updates the IsLinked status of a care context.
    /// </summary>
    Task UpdateIsLinkedAsync(long id, bool isLinked);

    /// <summary>
    /// Marks a care context as unlinked with a timestamp.
    /// </summary>
    Task UnlinkAsync(long id);

    /// <summary>
    /// Counts total linked care context records for a patient.
    /// </summary>
    Task<int> CountByAbhaAddressAsync(string abhaAddress);
}