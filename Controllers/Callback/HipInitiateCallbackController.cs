using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using System.Runtime;
using System.Text.Json;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Helpers;
using WEBABDMM2API.Models.Configuration;
using WEBABDMM2API.Models.Entities;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Controllers.Callback;

/// <summary>
/// Callback endpoints for HIP-initiated ABDM operations.
/// These endpoints are called by the ABDM Gateway asynchronously.
/// </summary>
[ApiController]
//[Route("api/v3")]
[Produces("application/json")]
public sealed class HipInitiateCallbackController : ControllerBase
{
    private readonly ILinkAndShareDocumentService _workflowService;
    private readonly ICallbackLogRepository _callbackLogRepository;
    private readonly ILogger<HipInitiateCallbackController> _logger;
    private readonly AbdmGatewaySettings _settings;

    public HipInitiateCallbackController(
        ILinkAndShareDocumentService workflowService,
        ICallbackLogRepository callbackLogRepository,
        IOptions<AbdmGatewaySettings> settings,
        ILogger<HipInitiateCallbackController> logger)
    {
        _workflowService = workflowService;
        _callbackLogRepository = callbackLogRepository;
        _logger = logger;
        _settings = settings.Value;
    }

    /// <summary>
    /// Callback API for link token generation.
    /// ABDM calls this endpoint after processing a link token request.
    /// </summary>
    [HttpPost("/api/v3/hip/token/on-generate-token")]
    public async Task<IActionResult> OnLinkTokenGeneration([FromBody] LinkTokenCallbackResponse response)
    {
        _logger.LogInformation("Callback received: Link Token | RequestId: {RequestId}", response.Response.RequestId);

        var requestId = Request.Headers["Request_id"].ToString();
        var xhipId = Request.Headers["X-Hip-Id"].ToString();
        var timestamp = Request.Headers["TimeStamp"].ToString();

        if (string.IsNullOrEmpty(requestId))
        {
            _logger.LogWarning("Missing REQUEST-ID header in callback request.");
            return Forbid();
        }

        if (string.IsNullOrEmpty(timestamp))
        {
            _logger.LogWarning("Missing timestamp header in callback request.");
            return Forbid();
        }

        if (string.IsNullOrEmpty(xhipId))
        {
            _logger.LogWarning("Missing xhipId header in callback request.");
            return Forbid();
        }

        if (xhipId != _settings.XHipId)
        {
            _logger.LogWarning(
                "Invalid HIP ID in callback."
            );

            return Unauthorized();
        }

        await _workflowService.ProcessLinkTokenCallbackAsync(response);

        return Accepted();
    }

    /// <summary>
    /// Callback API for linking care context with patient ABHA address.
    /// ABDM calls this endpoint after processing a care context link request.
    /// </summary>
    [HttpPost("/api/v3/link/on_carecontext")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> OnLinkCareContext([FromBody] CareContextCallbackResponse response)
    {
        _logger.LogInformation("Callback received: Care Context Link | RequestId: {RequestId}", response.Response.RequestId);

        await _workflowService.ProcessCareContextCallbackAsync(response);

        return Accepted();
    }

    /// <summary>
    /// Callback API for care context update notification.
    /// ABDM calls this endpoint after processing a notify care context request.
    /// </summary>
    [HttpPost("/api/v3/links/context/on-notify")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> OnNotifyCareContextUpdate(
    [FromBody] NotifyCareContextCallbackResponse response)
    {
        _logger.LogInformation(
            "Callback received: Notify Care Context | RequestId: {RequestId}",
            response.Response.RequestId
        );

        var requestId =
            Request.Headers["Request_id"].ToString();

        var timestamp =
            Request.Headers["TimeStamp"].ToString();

        var xHipId =
            Request.Headers["X-Hip-Id"].ToString();

        // Header validations
        if (string.IsNullOrWhiteSpace(requestId))
        {
            _logger.LogWarning(
                "Missing REQUEST-ID header in notify callback."
            );

            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(timestamp))
        {
            _logger.LogWarning(
                "Missing TIMESTAMP header in notify callback."
            );

            return Forbid();
        }

        if (string.IsNullOrWhiteSpace(xHipId))
        {
            _logger.LogWarning(
                "Missing X-HIP-ID header in notify callback."
            );

            return Forbid();
        }

        if (xHipId != _settings.XHipId)
        {
            _logger.LogWarning(
                "Invalid HIP ID in notify callback."
            );

            return Unauthorized();
        }

        await _workflowService
            .ProcessNotifyCareContextCallbackAsync(
                response
            );

        return Accepted();
    }
    /// <summary>
    /// Callback API for SMS notification to patients.
    /// ABDM calls this endpoint after processing an SMS notification request.
    /// </summary>
    [HttpPost("/api/v3/patients/sms/on-notify")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> OnSmsNotification([FromBody] SmsNotificationCallbackResponse response)
    {
        _logger.LogInformation("Callback received: SMS Notification | RequestId: {RequestId}", response);

        await _workflowService.ProcessSmsNotificationCallbackAsync(response);

        return Accepted();
    }
}
