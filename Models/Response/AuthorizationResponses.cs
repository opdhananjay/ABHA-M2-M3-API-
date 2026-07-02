using System.Text.Json.Serialization;

namespace WEBABDMM2API.Models.Response;

/// <summary>
/// Response from ABDM session token API (/api/hiecm/gateway/v3/sessions).
/// Maps the complete ABDM response including refresh token fields.
/// </summary>
public sealed class SessionTokenResponse
{
    [JsonPropertyName("accessToken")]
    public string AccessToken { get; set; } = string.Empty;

    [JsonPropertyName("expiresIn")]
    public int ExpiresIn { get; set; }

    [JsonPropertyName("refreshExpiresIn")]
    public int RefreshExpiresIn { get; set; }

    [JsonPropertyName("refreshToken")]
    public string RefreshToken { get; set; } = string.Empty;

    [JsonPropertyName("tokenType")]
    public string TokenType { get; set; } = string.Empty;
}

/// <summary>
/// Response from OpenID configuration endpoint.
/// ABDM returns only the jwks_uri field.
/// </summary>
public sealed class OpenIdConfigurationResponse
{
    [JsonPropertyName("jwks_uri")]
    public string JwksUri { get; set; } = string.Empty;
}

/// <summary>
/// Response from Keycloak certificate endpoint (/api/hiecm/gateway/v3/certs).
/// Contains the list of signing keys used by the ABDM identity provider.
/// </summary>
public sealed class KeycloakCertificateResponse
{
    public List<CertificateKey> Keys { get; set; } = [];
}

/// <summary>
/// Individual certificate key from the Keycloak JWKS response.
/// Matches the full ABDM response shape including x5c chain and thumbprints.
/// </summary>
public sealed class CertificateKey
{
    public string E { get; set; } = string.Empty;
    public string Kid { get; set; } = string.Empty;
    public string Kty { get; set; } = string.Empty;
    public string N { get; set; } = string.Empty;
    public string Use { get; set; } = string.Empty;

    [JsonPropertyName("x5c")]
    public List<string> X5CertificateChain { get; set; } = [];

    [JsonPropertyName("x5t")]
    public string X5Thumbprint { get; set; } = string.Empty;

    [JsonPropertyName("x5t#S256")]
    public string X5ThumbprintS256 { get; set; } = string.Empty;

    public string Alg { get; set; } = string.Empty;
}
