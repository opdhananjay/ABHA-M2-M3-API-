namespace WEBABDMM2API.Models.Entities;

/// <summary>
/// Database entity for persisting ABDM session tokens (access + refresh).
/// Supports reuse across application restarts and multiple instances.
/// </summary>
public sealed class SessionTokenEntity
{
    public long Id { get; set; }
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public string TokenType { get; set; } = string.Empty;
    public int ExpiresIn { get; set; }
    public int RefreshExpiresIn { get; set; }
    public DateTime AccessTokenExpiresAtUtc { get; set; }
    public DateTime RefreshTokenExpiresAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public bool IsActive { get; set; }
}
