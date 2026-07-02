using WEBABDMM2API.Models.Enums;

namespace WEBABDMM2API.Models.Entities;
/// <summary>
/// Database entity tracking User-Initiated ABDM discovery and linking workflows.
/// Implements a state machine pattern for ABDM's async callback-driven flow.
/// </summary>
public sealed class UserInitiatedTransactionEntity
{
    public long Id { get; set; }
    public string TransactionId { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
    public string AbhaAddress { get; set; } = string.Empty;
    public string HipId { get; set; } = string.Empty;

    // Patient details from verification callback
    public string? PatientId { get; set; }
    public string? PatientName { get; set; }
    public string? Gender { get; set; }
    public int? YearOfBirth { get; set; }
    public string? MobileNumber { get; set; }
    public string? AbhaNumber { get; set; }

    // Workflow state
    public UserInitiatedStep CurrentStep { get; set; }
    public UserInitiatedStatus Status { get; set; }

    // Discovered care contexts (JSON array)
    public string? DiscoveredCareContextsJson { get; set; }

    // Link process tracking
    public string? LinkReferenceNumber { get; set; }
    public string? AuthenticationType { get; set; }
    public string? LinkRequestId { get; set; }

    // Error handling
    public string? ErrorMessage { get; set; }

    // Raw Payload Tracking
    public string? RequestPayload { get; set; }
    public string? ResponsePayload { get; set; }

    // Timestamps
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public DateTime? DiscoveryCompletedAtUtc { get; set; }
    public DateTime? LinkCompletedAtUtc { get; set; }
}

