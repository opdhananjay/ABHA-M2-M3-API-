using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Controllers.Configuration;

[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public sealed class BridgeConfigurationController : ControllerBase
{
    private readonly IBridgeConfigurationService _configurationService;
    private readonly IAuthorizationService _authorizationService;
    private readonly ILogger<BridgeConfigurationController> _logger;

    public BridgeConfigurationController(
        IBridgeConfigurationService configurationService,
        IAuthorizationService authorizationService,
        ILogger<BridgeConfigurationController> logger)
    {
        _configurationService = configurationService;
        _authorizationService = authorizationService;
        _logger = logger;
    }

    private async Task<string> GetAccessTokenAsync()
    {
        var tokenResponse = await _authorizationService
            .GetSessionTokenAsync();

        if (!tokenResponse.Success || tokenResponse.Data is null)
        {
            throw new Exception(tokenResponse.Message);
        }

        var token = JsonSerializer.Deserialize<SessionTokenResponse>(
            JsonSerializer.Serialize(tokenResponse.Data)
        );

        if (token is null ||
            string.IsNullOrWhiteSpace(token.AccessToken))
        {
            throw new Exception(
                "Failed to extract access token."
            );
        }

        return token.AccessToken;
    }

    [HttpPatch("bridge-url")]
    public async Task<IActionResult> UpdateBridgeUrl(
        [FromBody] UpdateBridgeUrlRequest request)
    {
        var accessToken = await GetAccessTokenAsync();

        var result = await _configurationService
            .UpdateBridgeUrlAsync(
                request,
                accessToken
            );

        return StatusCode(
            result.StatusCode,
            result
        );
    }

    [HttpGet("bridge/by-service/{serviceId}")]
    public async Task<IActionResult> FindBridgeByServiceId(
        string serviceId)
    {
        var accessToken = await GetAccessTokenAsync();

        var result = await _configurationService
            .FindBridgeByServiceIdAsync(
                new FindBridgeByServiceIdRequest
                {
                    ServiceId = serviceId
                },
                accessToken
            );

        return StatusCode(
            result.StatusCode,
            result
        );
    }

    [HttpGet("services/by-bridge/{bridgeId}")]
    public async Task<IActionResult> FindServicesByBridgeId(
        string bridgeId)
    {
        var accessToken = await GetAccessTokenAsync();

        var result = await _configurationService
            .FindServicesByBridgeIdAsync(
                new FindServicesByBridgeIdRequest
                {
                    BridgeId = bridgeId
                },
                accessToken
            );

        return StatusCode(
            result.StatusCode,
            result
        );
    }
}