namespace WEBABDMM2API.Models.Entities;

/// <summary>
/// Database entity representing a linked care context for an ABHA address.
/// </summary>
public sealed class CareContextLinkEntity
{
    public long Id { get; set; }
    public string AbhaAddress { get; set; } = string.Empty;
    public string CareContextReference { get; set; } = string.Empty;
    public string CareContextDisplay { get; set; } = string.Empty;
    public string PatientReference { get; set; } = string.Empty;
    public string HipId { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Status { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
}
