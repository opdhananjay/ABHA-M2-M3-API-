using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using WEBABDMM2API.Middleware;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Controllers.Callback;

/// <summary>
/// Controller for handling HIU consent request callbacks from ABDM.
/// All endpoints receive 202 Accepted and process asynchronously.
/// Every callback validates headers, logs RequestId, saves to CallbackLogs, and handles exceptions.
/// </summary>
[ApiController]
[Route("api/v3/hiu/consent")]
public sealed class HiuConsentCallbackController : ControllerBase
{
    private readonly IHiuConsentService _service;
    private readonly ILogger<HiuConsentCallbackController> _logger;

    public HiuConsentCallbackController(
        IHiuConsentService service,
        ILogger<HiuConsentCallbackController> logger)
    {
        _service = service;
        _logger = logger;
    }

    /// <summary>
    /// Callback from ABDM when consent init request is processed. 4.3.2 
    /// ABDM returns ConsentRequestId for tracking.
    /// POST /api/v3/hiu/consent/request/on-init
    /// </summary>
    /// <param name="request">The callback request from ABDM.</param>
    /// <returns>202 Accepted (async processing).</returns>
    [HttpPost("request/on-init")]
    [Produces("application/json")]
    public async Task<IActionResult> OnConsentInitAsync([FromBody] HiuConsentInitCallbackResponse request)
    {
        //HiuConsentInitCallbackResponse
        JsonSerializer.Serialize(request);
        try
        {
            var requestId = request?.Response.requestId;

            //// Log the callback request ID
            _logger.LogInformation(
                "Received consent init callback | RequestId: {RequestId}",
                requestId);

            //// Validate request
            if (string.IsNullOrWhiteSpace(requestId))
            {
                _logger.LogWarning(
                    "Invalid consent init callback: missing RequestId"
                    );
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "RequestId is required"));
            }

            //// Serialize response for audit
            var responsePayload = JsonSerializer.Serialize(request, new JsonSerializerOptions { PropertyNamingPolicy = null });

            //// Process callback asynchronously
            var response = await _service.ProcessConsentInitCallbackAsync(
                requestId,
                request.ConsentRequest.id,
                responsePayload);
            
            // Always return 202 Accepted for callbacks
            return Accepted(new HiuConsentApiResponse<object>(
                true, 202, "Consent init callback received and queued for processing",
                correlationId: ""));
        }
        catch (Exception ex)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";
            _logger.LogError(ex,
                "Error processing consent init callback | CorrelationId: {CorrelationId}",
                correlationId);
            return StatusCode(500, new HiuConsentApiResponse<object>(
                false, 500, "Error processing consent init callback", correlationId: correlationId));
        }
    }

    /// <summary>
    /// Callback from ABDM when status check is processed.
    /// POST /api/v3/hiu/consent/request/on-status
    /// </summary>
    /// <param name="request">The callback request from ABDM.</param>
    /// <returns>202 Accepted (async processing).</returns>
    [HttpPost("request/on-status")]
    [Produces("application/json")]
    public async Task<IActionResult> OnConsentStatusAsync([FromBody] HiuConsentStatusCallbackResponse request)
    {
        try
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";
            var requestId = request?.RequestId ?? string.Empty;
            var consentRequestId = request?.ConsentRequest?.Id ?? string.Empty;
            var status = request?.ConsentRequest?.Status ?? string.Empty;

            _logger.LogInformation(
                "Received consent status callback | RequestId: {RequestId} | ConsentRequestId: {ConsentRequestId} | Status: {Status}",
                requestId, consentRequestId, status);

            // Validate request
            if (string.IsNullOrWhiteSpace(requestId))
            {
                _logger.LogWarning("Invalid consent status callback: missing RequestId");
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "RequestId is required", correlationId: correlationId));
            }

            if (string.IsNullOrWhiteSpace(consentRequestId))
            {
                _logger.LogWarning("Invalid consent status callback: missing ConsentRequestId");
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "ConsentRequestId is required", correlationId: correlationId));
            }

            if (string.IsNullOrWhiteSpace(status))
            {
                _logger.LogWarning("Invalid consent status callback: missing Status");
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "Status is required", correlationId: correlationId));
            }

            // Serialize response for audit
            var responsePayload = JsonSerializer.Serialize(request, new JsonSerializerOptions { PropertyNamingPolicy = null });

            // Process callback asynchronously
            await _service.ProcessConsentStatusCallbackAsync(
                consentRequestId,
                status,
                responsePayload);

            // Always return 202 Accepted for callbacks
            return Accepted(new HiuConsentApiResponse<object>(
                true, 202, "Consent status callback received and queued for processing",
                correlationId: correlationId));
        }
        catch (Exception ex)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";
            _logger.LogError(ex,
                "Error processing consent status callback | CorrelationId: {CorrelationId}",
                correlationId);
            return StatusCode(500, new HiuConsentApiResponse<object>(
                false, 500, "Error processing consent status callback", correlationId: correlationId));
        }
    }

    /// <summary>
    /// Callback from ABDM when patient grants or denies consent. 4.3.3 
    /// POST /api/v3/hiu/consent/request/notify
    /// </summary>
    /// <param name="request">The callback request from ABDM with consent grant/denial.</param>
    /// <returns>202 Accepted (async processing).</returns>
    [HttpPost("request/notify")]
    [Produces("application/json")]
    public async Task<IActionResult> OnConsentNotifyAsync([FromBody] HiuConsentNotifyCallbackRequest request)
    {
        // HiuConsentNotifyCallbackRequest 
        try
        {
            var consentRequestId = request?.Notification.ConsentRequestId ?? string.Empty;
            var consentId = request.Notification.ConsentArtefacts[0].id ?? string.Empty;
            var status = request?.Notification?.Status ?? string.Empty;

            _logger.LogInformation(
                "Received consent notify callback | ConsentRequestId: {ConsentRequestId} | ConsentId: {ConsentId} | Status: {Status}",
                consentRequestId, consentId ?? "N/A", status);

            //// Validate request
            if (string.IsNullOrWhiteSpace(consentRequestId))
            {
                _logger.LogWarning("Invalid consent notify callback: missing ConsentRequestId");
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "ConsentRequestId is required"));
            }

            if (string.IsNullOrWhiteSpace(status))
            {
                _logger.LogWarning("Invalid consent notify callback: missing Status");
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "Status is required"));
            }

            //// ConsentId is required only if status is GRANTED
            if (status.Equals("GRANTED", StringComparison.OrdinalIgnoreCase) && string.IsNullOrWhiteSpace(consentId))
            {
                _logger.LogWarning("Invalid consent notify callback: missing ConsentId for GRANTED status");
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "ConsentId is required when status is GRANTED"));
            }

            //// Serialize response for audit
            var responsePayload = JsonSerializer.Serialize(request, new JsonSerializerOptions { PropertyNamingPolicy = null });

            //// Process callback asynchronously
            await _service.ProcessConsentNotifyCallbackAsync(
                consentRequestId,
                consentId,
                status,
                responsePayload);

            // Always return 202 Accepted for callbacks
            return Accepted(new HiuConsentApiResponse<object>(
                true, 202, "Consent notify callback received and queued for processing"));
        }
        catch (Exception ex)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";
            _logger.LogError(ex,
                "Error processing consent notify callback"
            );
            return StatusCode(500, new HiuConsentApiResponse<object>(
                false, 500, "Error processing consent notify callback", correlationId: correlationId));
        }
    }

    /// <summary>
    /// Callback from ABDM when consent artefact is fetched.
    /// POST /api/v3/hiu/consent/on-fetch
    /// </summary>
    /// <param name="request">The callback request from ABDM with consent artefact.</param>
    /// <returns>202 Accepted (async processing).</returns>
    [HttpPost("on-fetch")]
    [Produces("application/json")]
    public async Task<IActionResult> OnConsentFetchAsync([FromBody] HiuConsentFetchCallbackRequest request)
    {
        try
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";
            var requestId = request?.RequestId ?? string.Empty;

            _logger.LogInformation(
                "Received consent fetch callback | RequestId: {RequestId} | ArtefactsCount: {ArtefactsCount}",
                requestId, request?.ConsentArtefacts?.Count ?? 0);

            // Validate request
            if (string.IsNullOrWhiteSpace(requestId))
            {
                _logger.LogWarning("Invalid consent fetch callback: missing RequestId");
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "RequestId is required", correlationId: correlationId));
            }

            if (request?.ConsentArtefacts == null || request.ConsentArtefacts.Count == 0)
            {
                _logger.LogWarning("Invalid consent fetch callback: missing ConsentArtefacts");
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "At least one consent artefact is required", correlationId: correlationId));
            }

            // Process each artefact
            foreach (var artefact in request.ConsentArtefacts)
            {
                if (string.IsNullOrWhiteSpace(artefact.ConsentId))
                {
                    _logger.LogWarning("Invalid consent artefact: missing ConsentId");
                    continue;
                }

                _logger.LogDebug(
                    "Processing consent artefact | ConsentId: {ConsentId} | ExpiresAt: {ExpiresAt}",
                    artefact.ConsentId, artefact.ExpiresAt);

                // Serialize response for audit
                var responsePayload = JsonSerializer.Serialize(request, new JsonSerializerOptions { PropertyNamingPolicy = null });

                // Process callback asynchronously
                await _service.ProcessConsentArtefactCallbackAsync(
                    artefact.ConsentId,
                    artefact,
                    responsePayload);
            }

            // Always return 202 Accepted for callbacks
            return Accepted(new HiuConsentApiResponse<object>(
                true, 202, "Consent fetch callback received and queued for processing",
                correlationId: correlationId));
        }
        catch (Exception ex)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";
            _logger.LogError(ex,
                "Error processing consent fetch callback | CorrelationId: {CorrelationId}",
                correlationId);
            return StatusCode(500, new HiuConsentApiResponse<object>(
                false, 500, "Error processing consent fetch callback", correlationId: correlationId));
        }
    }
}
