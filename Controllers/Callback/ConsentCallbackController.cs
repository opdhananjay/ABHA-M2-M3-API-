using Azure.Core;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Helpers;
using WEBABDMM2API.Models.Entities;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Controllers.Callback;

/// <summary>
/// Consent callback endpoints for ABDM consent operations. 
/// </summary>
[ApiController]
//[Route("api/v3/consent/request/hip")]
[Produces("application/json")]
public sealed class ConsentCallbackController : ControllerBase
{
    private readonly ICallbackLogRepository _callbackLogRepository;
    private readonly ILogger<ConsentCallbackController> _logger;
    private readonly IConsentGrantService _consentGrantService;
    private readonly IAuthorizationService _authorizationService;

    public ConsentCallbackController(
        ICallbackLogRepository callbackLogRepository,
        IConsentGrantService consentGrantService,
        ILogger<ConsentCallbackController> logger,
        IAuthorizationService authorizationService)
    {
        _callbackLogRepository = callbackLogRepository;
        _logger = logger;
        _consentGrantService = consentGrantService;
        _authorizationService = authorizationService;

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

    /// <summary> 6.3.1 
    /// Callback API to HIP when a consent request is APPROVED/REVOKED.
    /// API URL: {callbackURL}/api/v3/consent/request/hip/notify
    /// Method: POST
    /// Status: 202 Accepted
    /// </summary>
    /// <remarks>
    /// Required Headers:
    /// - REQUEST-ID: Unique UUID for tracking end-to-end request transaction
    /// - TIMESTAMP: Actual time when request was initiated (ISO DateTime format)
    /// - X-HIP-ID: Identifier to the health information provider
    /// </remarks>
    [HttpPost("api/v3/consent/request/hip/notify")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> NotifyConsentRequest(
        [FromHeader(Name = "REQUEST-ID")] string requestId,
        [FromHeader(Name = "TIMESTAMP")] string timestamp,
        [FromHeader(Name = "X-HIP-ID")] string xHipId,
        [FromBody] object requestPayload)
    {
        var request = JsonSerializer.Deserialize<ConsentHipNotifyRequest>(JsonSerializer.Serialize(requestPayload));

        // Validate required headers 
        if (string.IsNullOrWhiteSpace(requestId) || 
            string.IsNullOrWhiteSpace(timestamp) || 
            string.IsNullOrWhiteSpace(xHipId))
        {
            _logger.LogWarning("Missing required headers for consent notify callback");
            return BadRequest(new { message = "Missing required headers: REQUEST-ID, TIMESTAMP, or X-HIP-ID" });
        }

        // Extract values from nested structure
        var notification = request.Notification;
        var consentDetail = notification?.ConsentDetail;
        var consentId = notification?.ConsentId ?? consentDetail?.ConsentId ?? "";
        var status = notification?.Status ?? "";
        var patientId = consentDetail?.Patient?.Id ?? "";
        var hipId = consentDetail?.Hip?.Id ?? "";

        _logger.LogInformation(
            "Received Consent Notify callback | RequestId: {RequestId} | ConsentId: {ConsentId} | Status: {Status} | PatientId: {PatientId} | HIP-ID: {HipId}",
            requestId,
            consentId,
            status,
            patientId,
            hipId);

        try
        {
            // Log callback for audit trail
            await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
            {
                RequestId = requestId,
                CallbackType = AbdmConstants.CallbackConsentNotify,
                RequestBody = JsonSerializer.Serialize(request),
                ReceivedAtUtc = DateTime.UtcNow
            });

            // Process the consent notification
            // This is where you would add business logic to handle GRANTED/REVOKED consent
            var consentResult = await _consentGrantService.ProcessConsentNotification(request, requestId, xHipId);

            _logger.LogInformation("Consent notify callback processed successfully | RequestId: {RequestId}", requestId);

            if (consentResult != null && consentResult.Success)
            {
                var aToken = await GetAccessTokenAsync();

                await _consentGrantService.ProcessConsentOnNotifyResponse(requestId, request.Notification?.ConsentId, xHipId, aToken);

                return StatusCode(StatusCodes.Status202Accepted, new ConsentHipNotifyResponse());
            }

            return StatusCode(StatusCodes.Status202Accepted, new ConsentHipNotifyResponse());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing consent notify callback | RequestId: {RequestId}", requestId);
            return StatusCode(StatusCodes.Status202Accepted, new ConsentHipNotifyResponse());
        }
    }

    /// <summary>
    /// HIP to respond back to consent HIP notify.
    /// API URL: /api/hiecm/consent/v3/request/hip/on-notify
    /// Method: POST
    /// Status: 202 Accepted
    /// </summary>
    /// <remarks>
    /// Required Headers:
    /// - REQUEST-ID: Unique UUID for tracking end-to-end request transaction
    /// - TIMESTAMP: Actual time when request was initiated (ISO DateTime format)
    /// - X-CM-ID: Suffix of the consent manager to which the request was intended
    /// </remarks>
    [HttpPost("api/v3/consent/request/hip/on-notify")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> OnNotifyConsentResponse(
        [FromHeader(Name = "REQUEST-ID")] string requestId,
        [FromHeader(Name = "TIMESTAMP")] string timestamp,
        [FromHeader(Name = "X-CM-ID")] string xCmId,
        [FromBody] ConsentHipOnNotifyRequest request)
    {
        // Validate required headers
        if (string.IsNullOrWhiteSpace(requestId) || 
            string.IsNullOrWhiteSpace(timestamp) || 
            string.IsNullOrWhiteSpace(xCmId))
        {
            _logger.LogWarning("Missing required headers for consent on-notify response");
            return BadRequest(new { message = "Missing required headers: REQUEST-ID, TIMESTAMP, or X-CM-ID" });
        }

        _logger.LogInformation(
            "Received Consent On-Notify response | RequestId: {RequestId} | ConsentId: {ConsentId} | Status: {Status} | X-CM-ID: {CmId}",
            requestId,
            request.Acknowledgement?.ConsentId ?? "N/A",
            request.Acknowledgement?.Status ?? "N/A",
            xCmId);

        try
        {
            // Log callback for audit trail
            await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
            {
                RequestId = requestId,
                CallbackType = AbdmConstants.CallbackConsentOnNotify,
                RequestBody = JsonSerializer.Serialize(request),
                ReceivedAtUtc = DateTime.UtcNow
            });

            var accessToken = await GetAccessTokenAsync();

            await _consentGrantService.ProcessConsentOnNotifyCallbackAcknowledgement(request, requestId, xCmId, accessToken);

            if (request.Error != null)
            {
                _logger.LogError(
                    "Consent on-notify error received | Code: {ErrorCode} | Message: {ErrorMessage} | RequestId: {RequestId}",
                    request.Error.Code,
                    request.Error.Message,
                    requestId);
            }

            _logger.LogInformation("Consent on-notify response processed successfully | RequestId: {RequestId}", requestId);

            return StatusCode(StatusCodes.Status202Accepted, new ConsentHipOnNotifyResponse());
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing consent on-notify response | RequestId: {RequestId}", requestId);
            return StatusCode(StatusCodes.Status202Accepted, new ConsentHipOnNotifyResponse());
        }
    }

    /// <summary>
    /// 6.3.3 - Health Information Request Callback from ABDM
    /// Called when HIU requests health information from HIP via ABDM
    /// API URL: {callback_URL}/api/v3/hip/health-information/request
    /// Method: POST
    /// Status: 202 Accepted
    /// </summary>
    /// <remarks>
    /// Required Headers:
    /// - Authorization: JWT Access token
    /// - REQUEST-ID: Unique UUID for tracking
    /// - TIMESTAMP: ISO DateTime format
    /// - X-HIP-ID: Health Information Provider ID
    /// </remarks>
    [HttpPost("api/v3/hip/health-information/request")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> HealthInformationRequest(
        [FromHeader(Name = "Authorization")] string authorization,
        [FromHeader(Name = "REQUEST-ID")] string requestId,
        [FromHeader(Name = "TIMESTAMP")] string timestamp,
        [FromHeader(Name = "X-HIP-ID")] string xHipId,
        [FromBody] object request)
    {
        // Validate required headers
        if (string.IsNullOrWhiteSpace(authorization) ||
            string.IsNullOrWhiteSpace(requestId) ||
            string.IsNullOrWhiteSpace(timestamp) ||
            string.IsNullOrWhiteSpace(xHipId))
        {
            _logger.LogWarning("Missing required headers for health information request");
            return BadRequest(new { message = "Missing required headers: Authorization, REQUEST-ID, TIMESTAMP, X-HIP-ID" });
        }

        var transactionId = Guid.NewGuid().ToString("D");

        _logger.LogInformation(
            "Health information request received | RequestId: {RequestId} | TransactionId: {TransactionId}",
            requestId,
            transactionId);

        try
        {
            // Log callback for audit trail
            await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
            {
                RequestId = requestId,
                CallbackType = "HEALTH_INFORMATION_REQUEST",
                RequestBody = JsonSerializer.Serialize(request),
                TransactionId = transactionId,
                ReceivedAtUtc = DateTime.UtcNow
            });

            // Extract access token (Bearer token)
            var token = authorization.Replace("Bearer ", string.Empty);

            // Parse the request to extract consent ID, dates, and encryption parameters
            var requestJson = JsonSerializer.Serialize(request);
            var requestDoc = JsonSerializer.Deserialize<JsonElement>(requestJson);

            string consentId = "";
            DateTime dateRangeFrom = DateTime.UtcNow;
            DateTime dateRangeTo = DateTime.UtcNow;
            string dataPushUrl = "";
            string cryptoAlgorithm = "";
            string curve = "";
            string dhPublicKey = "";
            string nonce = "";

            if (requestDoc.TryGetProperty("hiRequest", out var hiRequest))
            {
                if (hiRequest.TryGetProperty("consent", out var consent) && consent.TryGetProperty("id", out var cid))
                {
                    consentId = cid.GetString() ?? "";
                }
                if (hiRequest.TryGetProperty("dateRange", out var dateRange))
                {
                    if (dateRange.TryGetProperty("from", out var from))
                        dateRangeFrom = DateTime.Parse(from.GetString() ?? DateTime.UtcNow.ToString());
                    if (dateRange.TryGetProperty("to", out var to))
                        dateRangeTo = DateTime.Parse(to.GetString() ?? DateTime.UtcNow.ToString());
                }
                if (hiRequest.TryGetProperty("dataPushUrl", out var url))
                {
                    dataPushUrl = url.GetString() ?? "";
                }
                if (hiRequest.TryGetProperty("keyMaterial", out var keyMaterial))
                {
                    if (keyMaterial.TryGetProperty("cryptoAlg", out var alg))
                        cryptoAlgorithm = alg.GetString() ?? "";
                    if (keyMaterial.TryGetProperty("curve", out var curveValue))
                        curve = curveValue.GetString() ?? "";
                    if (keyMaterial.TryGetProperty("dhPublicKey", out var dhPubKey))
                        dhPublicKey = JsonSerializer.Serialize(dhPubKey);
                    if (keyMaterial.TryGetProperty("nonce", out var nonceValue))
                        nonce = nonceValue.GetString() ?? "";
                }
            }

            if (string.IsNullOrEmpty(consentId))
            {
                _logger.LogWarning("Invalid health information request: missing consent ID");
                return BadRequest(new { message = "Consent ID is required" });
            }

            // Process the health information request
            await _consentGrantService.ProcessHealthInformationRequestCallback(
                consentId,
                transactionId,
                requestId,
                dateRangeFrom,
                dateRangeTo,
                dataPushUrl,
                token,
                cryptoAlgorithm,
                curve,
                dhPublicKey,
                nonce,
                request);

            _logger.LogInformation(
                "Health information request processed successfully | RequestId: {RequestId} | TransactionId: {TransactionId}",
                requestId,
                transactionId);

            return StatusCode(StatusCodes.Status202Accepted, new { status = "Acknowledged" });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error processing health information request | RequestId: {RequestId}",
                requestId);

            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { message = "Error processing health information request" });
        }
    }

    /// <summary>
    /// 6.3.4 - Health Information On-Request (HIP Acknowledgement)
    /// HIP acknowledges the health information request to ABDM
    /// API URL: /api/hiecm/data-flow/v3/health-information/hip/on-request
    /// Method: POST
    /// Status: 202 Accepted
    /// </summary>
    /// <remarks>
    /// Required Headers:
    /// - Authorization: JWT Access token
    /// - REQUEST-ID: Unique UUID for tracking
    /// - TIMESTAMP: ISO DateTime format
    /// - X-CM-ID: Consent Manager ID
    /// </remarks>
    [HttpPost("api/hiecm/data-flow/v3/health-information/hip/on-request")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> HealthInformationOnRequest(
        [FromHeader(Name = "Authorization")] string authorization,
        [FromHeader(Name = "REQUEST-ID")] string requestId,
        [FromHeader(Name = "TIMESTAMP")] string timestamp,
        [FromHeader(Name = "X-CM-ID")] string xCmId,
        [FromBody] object request)
    {
        // Validate required headers
        if (string.IsNullOrWhiteSpace(authorization) ||
            string.IsNullOrWhiteSpace(requestId) ||
            string.IsNullOrWhiteSpace(timestamp) ||
            string.IsNullOrWhiteSpace(xCmId))
        {
            _logger.LogWarning("Missing required headers for health information on-request");
            return BadRequest(new { message = "Missing required headers: Authorization, REQUEST-ID, TIMESTAMP, X-CM-ID" });
        }

        var transactionId = "N/A";
        var status = "UNKNOWN";

        try
        {
            // Parse request to extract transaction ID
            var requestJson = JsonSerializer.Serialize(request);
            var requestDoc = JsonSerializer.Deserialize<JsonElement>(requestJson);

            if (requestDoc.TryGetProperty("hiRequest", out var hiRequest))
            {
                if (hiRequest.TryGetProperty("transactionId", out var tid))
                    transactionId = tid.GetString() ?? "N/A";
                if (hiRequest.TryGetProperty("sessionStatus", out var ss))
                    status = ss.GetString() ?? "UNKNOWN";
            }

            _logger.LogInformation(
                "Health information on-request received | RequestId: {RequestId} | TransactionId: {TransactionId} | Status: {Status}",
                requestId,
                transactionId,
                status);

            // Log callback for audit trail
            await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
            {
                RequestId = requestId,
                CallbackType = "HEALTH_INFORMATION_ON_REQUEST",
                RequestBody = JsonSerializer.Serialize(request),
                TransactionId = transactionId,
                ReceivedAtUtc = DateTime.UtcNow
            });

            // If successful acknowledgement
            if (status.Equals("ACKNOWLEDGED", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogInformation(
                    "Health information request acknowledged | TransactionId: {TransactionId}",
                    transactionId);

                // TODO: Update transaction status in database
                // TODO: Prepare health information data for encryption
                // TODO: Call 6.3.5 to push encrypted data to HIU
            }
            else
            {
                _logger.LogWarning(
                    "Health information on-request did not acknowledge | TransactionId: {TransactionId} | Status: {Status}",
                    transactionId,
                    status);
                // TODO: Update transaction status to FAILED
            }

            return StatusCode(StatusCodes.Status202Accepted, new { status = "Accepted" });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error processing health information on-request | RequestId: {RequestId}",
                requestId);

            return StatusCode(StatusCodes.Status500InternalServerError,
                new { message = "Error processing health information on-request" });
        }
    }
}
