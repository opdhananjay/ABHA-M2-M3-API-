using Microsoft.AspNetCore.Mvc;
using WEBABDMM2API.Helpers;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Controllers.Api;

/// <summary>
/// Main API controller for the HMIS to trigger the ABDM link-and-share workflow.
/// 
/// Workflow:
/// 1. Receives document sharing request with ABHA address and care context
/// 2. Checks for existing link token (skips generation if valid token exists)
/// 3. Orchestrates: Link Token → Link Care Context → Notify → SMS
/// 4. Returns transaction ID for workflow tracking
/// </summary>
[ApiController]
[Route("api/v1/[controller]")]
[Produces("application/json")]
public sealed class LinkAndShareDocumentController : ControllerBase
{
    private readonly ILinkAndShareDocumentService _workflowService;
    private readonly ILogger<LinkAndShareDocumentController> _logger;

    public LinkAndShareDocumentController(
        ILinkAndShareDocumentService workflowService,
        ILogger<LinkAndShareDocumentController> logger)
    {
        _workflowService = workflowService;
        _logger = logger;
    }

    /// <summary>
    /// Initiates the complete ABDM link-and-share document workflow.
    /// 
    /// Steps executed:
    /// 1. Check for existing link token for the ABHA address
    /// 2. If no token → Request link token from ABDM (async callback)
    /// 3. Link care context using the token
    /// 4. Notify care context update to ABDM
    /// 5. Send SMS notification to patient
    /// 
    /// Returns a transaction ID to track the async workflow progress.
    /// </summary>
    /// <param name="request">Document sharing request with ABHA address and care context details.</param>
    /// <returns>Transaction ID for tracking the workflow.</returns>
    //[HttpPost("link-and-share")]
    //[ProducesResponseType(typeof(ApiResponse<string>), StatusCodes.Status202Accepted)]
    //[ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    //[ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status500InternalServerError)]
    //public async Task<IActionResult> LinkAndShareDocument([FromBody] LinkAndShareDocumentRequest request)
    //{
    //    if (!ModelState.IsValid)
    //    {
    //        var errors = ModelState.Values
    //            .SelectMany(v => v.Errors)
    //            .Select(e => e.ErrorMessage)
    //            .ToList();

    //        return BadRequest(ApiResponse<object>.FailureResponse("Validation failed.", errors));
    //    }

    //    // Sanitize inputs (OWASP)
    //    request.AbhaAddress = InputSanitizer.SanitizeAbhaAddress(request.AbhaAddress);
    //    request.PatientReference = InputSanitizer.SanitizeReference(request.PatientReference);
    //    request.CareContextReference = InputSanitizer.SanitizeReference(request.CareContextReference);
    //    request.CareContextDisplay = InputSanitizer.SanitizeText(request.CareContextDisplay);
    //    request.HipId = InputSanitizer.SanitizeReference(request.HipId);

    //    _logger.LogInformation(
    //        "LinkAndShareDocument initiated | AbhaAddress: {AbhaAddress} | HipId: {HipId}",
    //        request.AbhaAddress, request.HipId);

    //    var result = await _workflowService.InitiateWorkflowAsync(request);

    //    if (result.Success)
    //    {
    //        return Accepted(result);
    //    }

    //    return StatusCode(StatusCodes.Status500InternalServerError, result);
    //}
}
