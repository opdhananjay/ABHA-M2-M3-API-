namespace WEBABDMM2API.Models.Entities;

/// <summary>
/// Database entity storing all callback payloads received from ABDM for audit.
/// </summary>
public sealed class CallbackLogEntity
{
    public long Id { get; set; }
    public string RequestId { get; set; } = string.Empty;
    public string CallbackType { get; set; } = string.Empty;
    public string RequestBody { get; set; } = string.Empty;
    public string? TransactionId { get; set; }
    public string? AbhaAddress { get; set; }
    public DateTime ReceivedAtUtc { get; set; }
}
