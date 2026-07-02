namespace WEBABDMM2API.Models.Entities;

/// <summary>
/// Database entity for persisting Keycloak certificate key sets.
/// The full JWKS response is stored as JSON for flexible retrieval.
/// </summary>
public sealed class KeycloakCertificateEntity
{
    public long Id { get; set; }
    public string KeysJson { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; }
    public bool IsActive { get; set; }
}
