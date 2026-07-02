namespace WEBABDMM2API.Models.Entities;

/// <summary>
/// Database entity representing a stored ABDM link token for an ABHA address.
/// </summary>
public sealed class LinkTokenEntity
{
    public long Id { get; set; }
    public string AbhaAddress { get; set; } = string.Empty;
    public string LinkToken { get; set; } = string.Empty;
    public string HipId { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
    public DateTime ExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public bool IsActive { get; set; }
}
