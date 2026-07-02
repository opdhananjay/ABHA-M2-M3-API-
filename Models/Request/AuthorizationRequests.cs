using System.ComponentModel.DataAnnotations;

namespace WEBABDMM2API.Models.Request;

/// <summary>
/// Request body for ABDM session token generation (/api/hiecm/gateway/v3/sessions).
/// </summary>
public sealed class SessionTokenRequest
{
    [Required]
    public string ClientId { get; set; } = string.Empty;

    [Required]
    public string ClientSecret { get; set; } = string.Empty;

    [Required]
    public string GrantType { get; set; } = "client_credentials";
}

/// <summary>
/// Request for OpenID configuration lookup.
/// </summary>
public sealed class OpenIdConfigurationRequest
{
    public string Host { get; set; } = string.Empty;
}

/// <summary>
/// Request for Keycloak certificate retrieval.
/// </summary>
public sealed class KeycloakCertificateRequest
{
    public string Host { get; set; } = string.Empty;
}
