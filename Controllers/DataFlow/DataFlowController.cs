using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Controllers.DataFlow;

/// <summary>
/// Data Flow API Controller (5.3 - ABDM Data Flow)
/// Handles health information requests, data push, and notifications
/// between HIU (Health Information User) and HIP (Health Information Provider).
/// </summary>
[ApiController]
[Route("api/v1/data-flow")]
[Produces("application/json")]
public sealed class DataFlowController : ControllerBase
{
    private readonly IDataFlowService _dataFlowService;
    private readonly IAuthorizationService _authorizationService;
    private readonly ILogger<DataFlowController> _logger;

    public DataFlowController(
        IDataFlowService dataFlowService,
        IAuthorizationService authorizationService,
        ILogger<DataFlowController> logger)
    {
        _dataFlowService = dataFlowService;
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

    [HttpPost("consent-notify")]
    public async Task<IActionResult> RespondToConsentNotify(
        [FromBody] ConsentNotifyRequest request)
    {
        var accessToken = await GetAccessTokenAsync();

        var result = await _dataFlowService
            .RespondToConsentNotifyAsync(
                request,
                accessToken
            );

        return StatusCode(
            result.StatusCode,
            result
        );
    }

    [HttpPost("health-info-request")]
    public async Task<IActionResult> AcknowledgeHealthInfoRequest(
        [FromBody] HealthInformationRequestModel request)
    {
        var accessToken = await GetAccessTokenAsync();

        var result = await _dataFlowService
            .AcknowledgeHealthInformationRequestAsync(
                request,
                accessToken
            );

        return StatusCode(
            result.StatusCode,
            result
        );
    }

    [HttpPost("data-push")]
    public async Task<IActionResult> PushHealthData(
        [FromBody] DataPushRequest request)
    {
        var accessToken = await GetAccessTokenAsync();

        var result = await _dataFlowService
            .PushHealthDataAsync(
                request,
                accessToken
            );

        return StatusCode(
            result.StatusCode,
            result
        );
    }

    [HttpPost("health-info-notify")]
    public async Task<IActionResult> NotifyHealthInformation(
        [FromBody] HealthInformationNotifyRequest request)
    {
        var accessToken = await GetAccessTokenAsync();

        var result = await _dataFlowService
            .NotifyHealthInformationAsync(
                request,
                accessToken
            );

        return StatusCode(
            result.StatusCode,
            result
        );
    }

    /// <summary>
    /// 5.3.1 - Initiate Data Request (HIU to ABDM/HIP)
    /// The HIU system initiates data request for a patient's health information 
    /// to the HIP against a relevant consent-artefact through the CM.
    /// </summary>
    /// <remarks>
    /// POST /api/hiecm/data-flow/v3/health-information/request
    /// 
    /// Required Headers:
    /// - Authorization: Gateway Session Token
    /// - REQUEST-ID: Unique UUID for tracking
    /// - TIMESTAMP: ISO 8601 datetime
    /// - X-CM-ID: Consent manager suffix (e.g., "sbx")
    /// - X-HIU-ID: HIU identifier
    /// </remarks>
    /// <param name="request">Health information request with consent ID, date range, push URL, and encryption parameters</param>
    /// <returns>202 Accepted - Request received and forwarded to HIP</returns>
    [HttpPost("request")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> InitiateHealthInformationRequest(
        [FromBody] HealthInformationInitiateRequest request)
    {
        try
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";

            _logger.LogInformation(
                "Initiating health information request | ConsentId: {ConsentId} | CorrelationId: {CorrelationId}",
                request.HiRequest?.Consent?.Id ?? "N/A",
                correlationId);

            // Validate request
            if (request?.HiRequest == null)
            {
                _logger.LogWarning("Invalid health information request: missing hiRequest");
                return BadRequest(new ApiResponse<object>(
                    false, 400, "Health information request details are required"));
            }

            var accessToken = await GetAccessTokenAsync();

            var result = await _dataFlowService.InitiateHealthInformationRequestAsync(
                request,
                accessToken);

            return StatusCode(result.StatusCode, result);
        }
        catch (Exception ex)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";
            _logger.LogError(ex,
                "Error initiating health information request | CorrelationId: {CorrelationId}",
                correlationId);

            return StatusCode(500, new ApiResponse<object>(
                false, 500, "Error initiating health information request", ex.Message));
        }
    }

    /// <summary>
    /// 5.3.2 - Callback: Health Information Request Acknowledgement (CM/HIP to HIU)
    /// CM calls this callback when it has validated the health information request 
    /// against the consent ID. HIU receives the transaction ID for tracking data transfer.
    /// </summary>
    /// <remarks>
    /// POST {callback_url}/api/v3/hiu/health-information/on-request
    /// 
    /// This is a callback endpoint that receives acknowledgement from ABDM after 
    /// processing the health information request.
    /// </remarks>
    /// <param name="request">On-request callback containing transaction ID or error</param>
    /// <returns>202 Accepted - Callback received</returns>
    [HttpPost("on-request")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> HandleHealthInformationOnRequestCallback(
        [FromBody] HealthInformationOnRequestCallbackRequest request)
    {
        try
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";

            _logger.LogInformation(
                "Processing health information on-request callback | RequestId: {RequestId} | CorrelationId: {CorrelationId}",
                request.Response?.RequestId ?? "N/A",
                correlationId);

            // Validate callback
            if (request == null)
            {
                _logger.LogWarning("Invalid on-request callback: null request");
                return BadRequest(new ApiResponse<object>(
                    false, 400, "Invalid callback request"));
            }

            var result = await _dataFlowService.HandleHealthInformationOnRequestCallbackAsync(request);

            return StatusCode(result.StatusCode, result);
        }
        catch (Exception ex)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";
            _logger.LogError(ex,
                "Error handling health information on-request callback | CorrelationId: {CorrelationId}",
                correlationId);

            return StatusCode(500, new ApiResponse<object>(
                false, 500, "Error processing callback", ex.Message));
        }
    }

    /// <summary>
    /// 5.3.3 - Notify Data Transfer Status
    /// API called by HIU and HIP to notify CM about data transfer status.
    /// </summary>
    /// <remarks>
    /// POST /api/hiecm/data-flow/v3/health-information/notify
    /// 
    /// HIP on data transfer: sessionStatus = [TRANSFERRED, FAILED]
    /// HIU on data receipt: sessionStatus = [RECEIVED, FAILED]
    /// </remarks>
    /// <param name="request">Status notification with consent ID, transaction ID, and status responses</param>
    /// <returns>202 Accepted - Notification processed</returns>
    [HttpPost("notify")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> NotifyDataTransferStatus(
        [FromBody] HealthInformationNotifyRequest request)
    {
        try
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";

            _logger.LogInformation(
                "Notifying data transfer status | ConsentId: {ConsentId} | CorrelationId: {CorrelationId}",
                request.ConsentId ?? "N/A",
                correlationId);

            var accessToken = await GetAccessTokenAsync();

            var result = await _dataFlowService.NotifyHealthInformationAsync(request, accessToken);

            return StatusCode(result.StatusCode, result);
        }
        catch (Exception ex)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";
            _logger.LogError(ex,
                "Error notifying data transfer status | CorrelationId: {CorrelationId}",
                correlationId);

            return StatusCode(500, new ApiResponse<object>(
                false, 500, "Error notifying status", ex.Message));
        }
    }
}