using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Controllers.ScanAndProfileShare;

[ApiController]
[Route("api/v1/profile")]
[Produces("application/json")]
public sealed class ScanAndProfileShareController : ControllerBase
{
    private readonly IScanAndProfileShareService _profileShareService;
    private readonly IAuthorizationService _authorizationService;
    private readonly ILogger<ScanAndProfileShareController> _logger;

    public ScanAndProfileShareController(
        IScanAndProfileShareService profileShareService,
        IAuthorizationService authorizationService,
        ILogger<ScanAndProfileShareController> logger)
    {
        _profileShareService = profileShareService;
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

        if (token is null || string.IsNullOrWhiteSpace(token.AccessToken))
        {
            throw new Exception("Failed to extract access token.");
        }

        return token.AccessToken;
    }

    [HttpPost("share")]
    public async Task<IActionResult> ProfileShare(
        [FromBody] ProfileShareRequest request)
    {
        var accessToken = await GetAccessTokenAsync();

        var result = await _profileShareService
            .ProfileShareAsync(
                request,
                accessToken
            );

        return StatusCode(
            result.StatusCode,
            result
        );
    }

    [HttpPost("on-share")]
    public async Task<IActionResult> ProfileOnShare(
        [FromBody] ProfileOnShareRequest request)
    {
        var accessToken = await GetAccessTokenAsync();

        var result = await _profileShareService
            .ProfileOnShareAsync(
                request,
                accessToken
            );

        return StatusCode(
            result.StatusCode,
            result
        );
    }
}