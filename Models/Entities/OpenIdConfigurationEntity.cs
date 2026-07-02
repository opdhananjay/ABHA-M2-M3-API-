namespace WEBABDMM2API.Models.Entities;

/// <summary>
/// Database entity for persisting OpenID configuration responses.
/// Cached to avoid repeated calls to the identity provider.
/// </summary>
public sealed class OpenIdConfigurationEntity
{
    public long Id { get; set; }
    public string JwksUri { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public bool IsActive { get; set; }
}
