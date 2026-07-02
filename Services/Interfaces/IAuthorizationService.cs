using WEBABDMM2API.Models.Response;

namespace WEBABDMM2API.Services.Interfaces;

/// <summary>
/// Service for ABDM authorization operations (session tokens, OpenID config, certificates).
/// </summary>
public interface IAuthorizationService
{
    /// <summary>
    /// Obtains a session token from ABDM.
    /// Uses a three-tier lookup: in-memory cache → DB → ABDM API.
    /// Handles refresh-token rotation automatically.
    /// </summary>
    Task<ApiResponse<object>> GetSessionTokenAsync();

    /// <summary>
    /// Convenience method used by all other services to obtain just the
    /// bearer access token string for ABDM API calls.
    /// </summary>
    Task<string> GetAccessTokenForAbdmCallAsync();

    Task<OpenIdConfigurationResponse> GetOpenIdConfigurationAsync();
    Task<KeycloakCertificateResponse> GetKeycloakCertificateAsync();
}

