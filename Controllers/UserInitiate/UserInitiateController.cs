using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Controllers.UserInitiate;

[ApiController]
[Route("api/v1/user")]
[Produces("application/json")]
public sealed class UserInitiateController : ControllerBase
{
    private readonly IUserInitiateService _userInitiateService;
    private readonly IAuthorizationService _authorizationService;
    private readonly ILogger<UserInitiateController> _logger;

    public UserInitiateController(
        IUserInitiateService userInitiateService,
        IAuthorizationService authorizationService,
        ILogger<UserInitiateController> logger)
    {
        _userInitiateService = userInitiateService;
        _authorizationService = authorizationService;
        _logger = logger;
    }

    private async Task<string> GetAccessTokenAsync()
    {
        var tokenResponse = await _authorizationService.GetSessionTokenAsync();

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

    /// <summary>
    /// Patient initiates discovery
    /// </summary>
    [HttpPost("discover")]
    public async Task<IActionResult> PatientDiscovery(
        [FromBody] PatientDiscoveryRequest request)
    {
        var accessToken = await GetAccessTokenAsync();

        var result = await _userInitiateService
            .PatientHealthRecordDiscoveryAsync(
                request,
                accessToken
            );

        return StatusCode(
            result.StatusCode,
            result
        );
    }

    /// <summary>
    /// HIP sends discovery response
    /// </summary>
    [HttpPost("on-discover")]
    public async Task<IActionResult> DiscoveryResponse(
        [FromBody] DiscoveryResponseRequest request)
    {
        var accessToken = await GetAccessTokenAsync();

        var result = await _userInitiateService
            .DiscoveryResponseAsync(
                accessToken,
                request.TransactionId
            );
            
        return StatusCode(
            result.StatusCode,
            result
        );

        // return Ok();
    }

    /// <summary>
    /// Patient initiates link
    /// </summary>
    [HttpPost("link-init")]
    public async Task<IActionResult> LinkInit(
        [FromBody] LinkInitRequest request)
    {
        var accessToken = await GetAccessTokenAsync();

        var result = await _userInitiateService
            .PatientHealthRecordLinkInitAsync(
                request,
                accessToken
            );

        return StatusCode(
            result.StatusCode,
            result
        );
    }

    /// <summary>
    /// HIP responds with reference number/OTP response
    /// </summary>
    /// 5.3.7 HMIS/LMIS response on health record link                                          
    [HttpPost("on-link-init/{transactionId}")]
    public async Task<IActionResult> LinkInitResponse(
        [FromRoute] string transactionId)
    {
        var accessToken = await GetAccessTokenAsync();

        var result = await _userInitiateService.LinkInitResponseAsync(
             accessToken,
             transactionId
        );

        return StatusCode(
            result.StatusCode,
            result
        );
    }

    /// <summary>
    /// Patient confirms OTP
    /// </summary>
    /// 5.3.9 Patient health record confirm
    [HttpPost("link-confirm/{transactionId}")]
    public async Task<IActionResult> LinkConfirm(
        [FromRoute] string transactionId)
    {
        var accessToken = await GetAccessTokenAsync();

        var result = await _userInitiateService
            .PatientHealthRecordConfirmAsync(
                accessToken,
                transactionId
            );

        return StatusCode(
            result.StatusCode,
            result
        );
    }

    /// <summary>
    /// HIP final confirmation callback response
    /// </summary>
    /// 5.3.11 HMIS/LMIS response on health record confirm
    [HttpPost("on-link-confirm/{transactionId}")]
    public async Task<IActionResult> LinkConfirmResponse(
        [FromRoute] string transactionId)
    {
        var accessToken = await GetAccessTokenAsync();

        var result = await _userInitiateService
            .LinkConfirmResponseAsync(
                accessToken,
                transactionId
            );

        return StatusCode(
            result.StatusCode,
            result
        );
    }
}