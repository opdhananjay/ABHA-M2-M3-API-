using Microsoft.AspNetCore.Mvc;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Controllers.Authorization;

/// <summary>
/// Authorization endpoints for ABDM Gateway authentication.
/// All responses follow the ABDM specification for header and body contracts.
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public sealed class AuthorizationController : ControllerBase
{
    private readonly IAuthorizationService _authorizationService;
    private readonly ILogger<AuthorizationController> _logger;

    public AuthorizationController(IAuthorizationService authorizationService, ILogger<AuthorizationController> logger)
    {   
        _authorizationService = authorizationService;
        _logger = logger;
    }

    /// <summary>
    /// Generates a session token from ABDM Gateway (/api/hiecm/gateway/v3/sessions).
    /// Returns access token, refresh token, and expiry metadata.
    /// </summary>
    [HttpPost("session-token")]
    public async Task<IActionResult> GetSessionToken()
    {
        var result = await _authorizationService.GetSessionTokenAsync();
        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Retrieves OpenID configuration from ABDM Gateway.
    /// Returns the JWKS URI used for token validation.
    /// </summary>
    [HttpGet("openid-configuration")]
    public async Task<IActionResult> GetOpenIdConfiguration()
    {
        var result = await _authorizationService
            .GetOpenIdConfigurationAsync();

        return Ok(
            new ApiResponse<OpenIdConfigurationResponse>(
                true,
                StatusCodes.Status200OK,
                "OpenID configuration retrieved successfully.",
                result
            )
        );
    }

    /// <summary>
    /// Retrieves Keycloak certificate keys from ABDM Gateway.
    /// Returns the JWKS key set used for JWT signature verification.
    /// </summary>
    [HttpGet("keycloak-certificate")]
    public async Task<IActionResult> GetKeycloakCertificate()
    {
        var result = await _authorizationService
            .GetKeycloakCertificateAsync();

        return Ok(
            new ApiResponse<KeycloakCertificateResponse>(
                true,
                StatusCodes.Status200OK,
                "Keycloak certificates retrieved successfully.",
                result
            )
        );
    }
}
