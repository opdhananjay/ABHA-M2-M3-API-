using WEBABDMM2API.Models.Enums;

namespace WEBABDMM2API.Models.Entities;

/// <summary>
/// Database entity tracking the state of a LinkAndShareDocument workflow.
/// Implements a state machine pattern for ABDM's async callback-driven flow.
/// </summary>
public sealed class WorkflowTransactionEntity
{
    public long Id { get; set; }
    public string TransactionId { get; set; } = string.Empty;
    public string AbhaAddress { get; set; } = string.Empty;
    public string HipId { get; set; } = string.Empty;
    public string PatientReference { get; set; } = string.Empty;
    public string CareContextReference { get; set; } = string.Empty;
    public string CareContextDisplay { get; set; } = string.Empty;
    public WorkflowStep CurrentStep { get; set; }
    public WorkflowStatus Status { get; set; }
    public string? LinkToken { get; set; }
    public string? LinkRequestId { get; set; }
    public string? CareContextRequestId { get; set; }
    public string? NotifyRequestId { get; set; }
    public string? SmsRequestId { get; set; }
    public string? ErrorMessage { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }
    public string? RequestPayloadCareContext { get; set;}
}
