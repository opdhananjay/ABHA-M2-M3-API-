using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Models.Enums;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Controllers.HipInitiate;

/// <summary>
/// HIP-initiated ABDM operations — link tokens, care context linking, notifications.
/// These endpoints call ABDM Gateway APIs directly.
/// </summary>
[ApiController]
[Route("api/v1/hip")]
[Produces("application/json")]
public sealed class HipInitiateController : ControllerBase
{
    private readonly IHipInitiateService _hipInitiateService;
    private readonly IAuthorizationService _authorizationService;
    private readonly ILogger<HipInitiateController> _logger;
    private readonly IWorkflowTransactionRepository _workflowRepository;

    public HipInitiateController(
        IHipInitiateService hipInitiateService,
        IAuthorizationService authorizationService,
        ILogger<HipInitiateController> logger,
        IWorkflowTransactionRepository workflowRepository)
    {
        _hipInitiateService = hipInitiateService;
        _authorizationService = authorizationService;
        _logger = logger;
        _workflowRepository = workflowRepository;
    }

    /// <summary>
    /// Requests a link token from ABDM for HIP-initiated linking.
    /// Response arrives asynchronously via callback.
    /// </summary>
    [HttpPost("link-token-generation")]
    public async Task<IActionResult> RequestLinkToken(
    [FromBody] LinkTokenGenerationRequest request)
    {
        var tokenResponse = await _authorizationService
            .GetSessionTokenAsync();

        if (!tokenResponse.Success || tokenResponse.Data is null)
        {
            return StatusCode(
                tokenResponse.StatusCode,
                tokenResponse
            );
        }

        var token = JsonSerializer.Deserialize<SessionTokenResponse>(
            JsonSerializer.Serialize(tokenResponse.Data)
        );

        if (token is null || string.IsNullOrWhiteSpace(token.AccessToken))
        {
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiResponse<object>(
                    false,
                    StatusCodes.Status500InternalServerError,
                    "Failed to extract access token."
                )
            );
        }

        var result = await _hipInitiateService
            .RequestLinkTokenGenerationAsync(
                request,
                token.AccessToken
            );

        return StatusCode(
            result.StatusCode,
            result
        );
    }


    // Polling endpoint to check workflow status for a given transaction ID
    [HttpGet("workflow-status/{transactionId}")]
    public async Task<IActionResult> GetWorkflowStatus(string transactionId)
    {
        var workflow = await _workflowRepository.GetByTransactionIdAsync(transactionId);

        if(workflow is null)
        {
            return NotFound(
                new ApiResponse<object>(
                    false,
                    404,
                    "Workflow transaction not found."
                )
            );
        }

        return Ok(
             new ApiResponse<object>(
                true,
                200,
                "Workflow status fetched successfully.",
                new
                {
                    workflow.TransactionId,
                    workflow.Status,
                    workflow.CurrentStep,
                    LinkTokenReceived = !string.IsNullOrWhiteSpace(workflow.LinkToken),
                    LinkToken = workflow.LinkToken,
                    Message = workflow.ErrorMessage,
                    workflow.ErrorMessage,
                    isError = !string.IsNullOrEmpty(workflow.ErrorMessage),
                    StatusMessage = ((WorkflowStep)workflow.Status).ToString()
                }
            )
        );

    }

    /// <summary>
    /// Links a care context with a patient's ABHA address.
    /// Response arrives asynchronously via callback.
    /// </summary>
    [HttpPost("link-care-context")]
    public async Task<IActionResult> LinkCareContext([FromBody] LinkCareContextReq request)
    {
        var tokenResponse = await _authorizationService.GetSessionTokenAsync();

        if (!tokenResponse.Success || tokenResponse.Data is null)
        {
            return StatusCode(
                tokenResponse.StatusCode,
                tokenResponse
            );
        }

        var token = JsonSerializer.Deserialize<SessionTokenResponse>(
            JsonSerializer.Serialize(tokenResponse.Data)
        );

        if (token is null || string.IsNullOrWhiteSpace(token.AccessToken))
        {
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiResponse<object>(
                    false,
                    StatusCodes.Status500InternalServerError,
                    "Failed to extract access token."
                )
            );
        }

        var result = await _hipInitiateService.LinkCareContextAsync(
            request,
            token.AccessToken
        );

        return StatusCode(result.StatusCode, result);
    }
    /// <summary>
    /// Retrieves all patient links for a given patient.
    /// </summary>
    [HttpPost("patient-links")]
    public async Task<IActionResult> GetAllPatientLinks(
    [FromBody] GetAllPatientLinksRequest request)
    {
        var tokenResponse = await _authorizationService.GetSessionTokenAsync();

        if (!tokenResponse.Success || tokenResponse.Data is null)
        {
            return StatusCode(
                tokenResponse.StatusCode,
                tokenResponse
            );
        }

        var token = JsonSerializer.Deserialize<SessionTokenResponse>(
            JsonSerializer.Serialize(tokenResponse.Data)
        );

        if (token is null || string.IsNullOrWhiteSpace(token.AccessToken))
        {
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiResponse<object>(
                    false,
                    StatusCodes.Status500InternalServerError,
                    "Failed to extract access token."
                )
            );
        }

        var result = await _hipInitiateService.GetAllPatientLinksAsync(
            request,
            token.AccessToken
        );

        return StatusCode(result.StatusCode, result);
    }
    /// <summary>
    /// Notifies ABDM about a care context update.
    /// Response arrives asynchronously via callback.
    /// </summary>
    [HttpPost("notify-care-context")]
    public async Task<IActionResult> NotifyCareContextUpdate(
    [FromBody] NotifyCareContextRequest request)
    {
        var tokenResponse = await _authorizationService.GetSessionTokenAsync();

        if (!tokenResponse.Success || tokenResponse.Data is null)
        {
            return StatusCode(
                tokenResponse.StatusCode,
                tokenResponse
            );
        }

        var token = JsonSerializer.Deserialize<SessionTokenResponse>(
            JsonSerializer.Serialize(tokenResponse.Data)
        );

        if (token is null || string.IsNullOrWhiteSpace(token.AccessToken))
        {
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiResponse<object>(
                    false,
                    StatusCodes.Status500InternalServerError,
                    "Failed to extract access token."
                )
            );
        }

        var result = await _hipInitiateService.NotifyCareContextUpdateAsync(
            request,
            token.AccessToken
        );

        return StatusCode(result.StatusCode, result);
    }

    /// <summary>
    /// Sends an SMS notification to the patient.
    /// Response arrives asynchronously via callback.
    /// </summary>
    [HttpPost("sms-notification")]
    public async Task<IActionResult> SendSmsNotification(
    [FromBody] SmsNotificationRequest request)
    {
        var tokenResponse = await _authorizationService.GetSessionTokenAsync();

        if (!tokenResponse.Success || tokenResponse.Data is null)
        {
            return StatusCode(
                tokenResponse.StatusCode,
                tokenResponse
            );
        }

        var token = JsonSerializer.Deserialize<SessionTokenResponse>(
            JsonSerializer.Serialize(tokenResponse.Data)
        );

        if (token is null || string.IsNullOrWhiteSpace(token.AccessToken))
        {
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiResponse<object>(
                    false,
                    StatusCodes.Status500InternalServerError,
                    "Failed to extract access token."
                )
            );
        }

        var result = await _hipInitiateService.SendSmsNotificationAsync(
            request,
            token.AccessToken
        );

        return StatusCode(result.StatusCode, result);
    }
}
