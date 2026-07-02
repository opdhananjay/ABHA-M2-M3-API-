using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Controllers.Consent;

/// <summary>
/// Controller for HIU consent request operations.
/// Handles initiate, status check, and artefact fetch operations.
/// </summary>
[ApiController]
[Route("api/hiecm/consent/v3")]
public sealed class HiuConsentController : ControllerBase
{
    private readonly IHiuConsentService _service;
    private readonly IAuthorizationService _authService;
    private readonly ILogger<HiuConsentController> _logger;

    public HiuConsentController(
        IHiuConsentService service,
        IAuthorizationService authService,
        ILogger<HiuConsentController> logger)
    {
        _service = service;
        _authService = authService;
        _logger = logger;
    }

    /// <summary>
    /// Initiates a new consent request with ABDM.
    /// POST /api/hiecm/consent/v3/request/init
    /// </summary>
    /// <param name="request">The consent request details.</param>
    /// <returns>200 OK with RequestId if successful.</returns>
    [HttpPost("request/init")]
    [Produces("application/json")]
    public async Task<IActionResult> InitiateConsentRequestAsync(
        [FromBody] HiuConsentInitiateRequest request)
    {
        try
        {
            // Validate request
            if (request?.Consent == null)
            {
                _logger.LogWarning("Invalid consent initiate request: null consent");
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "Consent details are required"));
            }

            _logger.LogInformation(
                "Initiating consent request | PatientAbha: {PatientAbha} | HipId: {HipId}",
                request.Consent.Patient?.Id ?? "N/A",
                request.Consent.Hiu?.Id ?? "N/A");

            // Call service to initiate consent
            var response = await _service.InitiateConsentRequestAsync(request);

            // Return appropriate status code
            if (response.Success)
            {
                return Ok(response);
            }
            else if (response.StatusCode == 404)
            {
                return NotFound(response);
            }
            else if (response.StatusCode >= 400 && response.StatusCode < 500)
            {
                return BadRequest(response);
            }
            else
            {
                return StatusCode(response.StatusCode, response);
            }
        }
        catch (Exception ex)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";
            _logger.LogError(ex,
                "Error initiating consent request | CorrelationId: {CorrelationId}",
                correlationId);
            return StatusCode(500, new HiuConsentApiResponse<object>(
                false, 500, "Error initiating consent request", correlationId: correlationId));
        }
    }

    /// <summary>
    /// Checks the current status of a consent request.
    /// POST /api/hiecm/consent/v3/request/status
    /// </summary>
    /// <param name="request">The status check request.</param>
    /// <returns>200 OK with current status if successful.</returns>
    [HttpPost("request/status")]
    [Produces("application/json")]
    public async Task<IActionResult> CheckConsentStatusAsync(
        [FromBody] HiuConsentStatusCheckRequest request)
    {
        try
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";

            // Validate request
            if (string.IsNullOrWhiteSpace(request?.ConsentRequestId))
            {
                _logger.LogWarning(
                    "Invalid status check request: missing ConsentRequestId | CorrelationId: {CorrelationId}",
                    correlationId);
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "ConsentRequestId is required", correlationId: correlationId));
            }

            _logger.LogInformation(
                "Checking consent status | ConsentRequestId: {ConsentRequestId} | CorrelationId: {CorrelationId}",
                request.ConsentRequestId,
                correlationId);

            // Call service to check status
            var response = await _service.CheckConsentStatusAsync(request.ConsentRequestId);

            // Return appropriate status code
            if (response.Success)
            {
                return Ok(response);
            }
            else if (response.StatusCode == 404)
            {
                return NotFound(response);
            }
            else if (response.StatusCode >= 400 && response.StatusCode < 500)
            {
                return BadRequest(response);
            }
            else
            {
                return StatusCode(response.StatusCode, response);
            }
        }
        catch (Exception ex)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";
            _logger.LogError(ex,
                "Error checking consent status | CorrelationId: {CorrelationId}",
                correlationId);
            return StatusCode(500, new HiuConsentApiResponse<object>(
                false, 500, "Error checking consent status", correlationId: correlationId));
        }
    }

    /// <summary>
    /// Fetches the consent artefact for a granted consent.
    /// POST /api/hiecm/consent/v3/fetch
    /// </summary>
    /// <param name="request">The fetch request with ConsentId.</param>
    /// <returns>200 OK if fetch initiated successfully.</returns>
    [HttpPost("fetch")]
    [Produces("application/json")]
    public async Task<IActionResult> FetchConsentArtefactAsync(
        [FromBody] HiuConsentFetchRequest request)
    {
        try
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";

            // Validate request
            if (string.IsNullOrWhiteSpace(request?.ConsentId))
            {
                _logger.LogWarning(
                    "Invalid fetch request: missing ConsentId | CorrelationId: {CorrelationId}",
                    correlationId);
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "ConsentId is required", correlationId: correlationId));
            }

            _logger.LogInformation(
                "Fetching consent artefact | ConsentId: {ConsentId} | CorrelationId: {CorrelationId}",
                request.ConsentId,
                correlationId);

            // Call service to fetch artefact
            var response = await _service.FetchConsentArtefactAsync(request.ConsentId);

            // Return appropriate status code
            if (response.Success)
            {
                return Ok(response);
            }
            else if (response.StatusCode == 404)
            {
                return NotFound(response);
            }
            else if (response.StatusCode >= 400 && response.StatusCode < 500)
            {
                return BadRequest(response);
            }
            else
            {
                return StatusCode(response.StatusCode, response);
            }
        }
        catch (Exception ex)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";
            _logger.LogError(ex,
                "Error fetching consent artefact | CorrelationId: {CorrelationId}",
                correlationId);
            return StatusCode(500, new HiuConsentApiResponse<object>(
                false, 500, "Error fetching consent artefact", correlationId: correlationId));
        }
    }

    /// <summary>
    /// Retrieves all pending consent requests for a patient.
    /// GET /api/hiecm/consent/v3/requests/pending/{patientAbhaAddress}
    /// </summary>
    /// <param name="patientAbhaAddress">The patient ABHA address.</param>
    /// <returns>200 OK with list of pending requests.</returns>
    [HttpGet("requests/pending/{patientAbhaAddress}")]
    [Produces("application/json")]
    public async Task<IActionResult> GetPendingRequestsAsync(
        [FromRoute] string patientAbhaAddress)
    {
        try
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";

            if (string.IsNullOrWhiteSpace(patientAbhaAddress))
            {
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "Patient ABHA address is required", correlationId: correlationId));
            }

            _logger.LogInformation(
                "Retrieving pending requests | PatientAbha: {PatientAbha}",
                patientAbhaAddress);

            var requests = await _service.GetPendingRequestsAsync(patientAbhaAddress);

            return Ok(new HiuConsentApiResponse<object>(
                true, 200, "Pending requests retrieved successfully",
                new { data = requests, count = requests.Count }, correlationId: correlationId));
        }
        catch (Exception ex)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";
            _logger.LogError(ex,
                "Error retrieving pending requests | CorrelationId: {CorrelationId}",
                correlationId);
            return StatusCode(500, new HiuConsentApiResponse<object>(
                false, 500, "Error retrieving pending requests", correlationId: correlationId));
        }
    }

    /// <summary>
    /// Retrieves all approved consent requests for a patient.
    /// GET /api/hiecm/consent/v3/requests/approved/{patientAbhaAddress}
    /// </summary>
    /// <param name="patientAbhaAddress">The patient ABHA address.</param>
    /// <returns>200 OK with list of approved requests.</returns>
    [HttpGet("requests/approved/{patientAbhaAddress}")]
    [Produces("application/json")]
    public async Task<IActionResult> GetApprovedRequestsAsync(
        [FromRoute] string patientAbhaAddress)
    {
        try
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";

            if (string.IsNullOrWhiteSpace(patientAbhaAddress))
            {
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "Patient ABHA address is required", correlationId: correlationId));
            }

            _logger.LogInformation(
                "Retrieving approved requests | PatientAbha: {PatientAbha}",
                patientAbhaAddress);

            var requests = await _service.GetApprovedRequestsAsync(patientAbhaAddress);

            return Ok(new HiuConsentApiResponse<object>(
                true, 200, "Approved requests retrieved successfully",
                new { data = requests, count = requests.Count }, correlationId: correlationId));
        }
        catch (Exception ex)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";
            _logger.LogError(ex,
                "Error retrieving approved requests | CorrelationId: {CorrelationId}",
                correlationId);
            return StatusCode(500, new HiuConsentApiResponse<object>(
                false, 500, "Error retrieving approved requests", correlationId: correlationId));
        }
    }

    /// <summary>
    /// Retrieves all consent requests for a patient with pagination.
    /// GET /api/hiecm/consent/v3/requests/{patientAbhaAddress}?pageNumber=1&pageSize=10
    /// </summary>
    /// <param name="patientAbhaAddress">The patient ABHA address.</param>
    /// <param name="pageNumber">Page number (default: 1).</param>
    /// <param name="pageSize">Page size (default: 10).</param>
    /// <returns>200 OK with paginated requests.</returns>
    [HttpGet("requests/{patientAbhaAddress}")]
    [Produces("application/json")]
    public async Task<IActionResult> GetConsentRequestsAsync(
        [FromRoute] string patientAbhaAddress,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";

            if (string.IsNullOrWhiteSpace(patientAbhaAddress))
            {
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "Patient ABHA address is required", correlationId: correlationId));
            }

            if (pageNumber < 1 || pageSize < 1)
            {
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "Page number and size must be greater than 0", correlationId: correlationId));
            }

            _logger.LogInformation(
                "Retrieving consent requests | PatientAbha: {PatientAbha} | PageNumber: {PageNumber} | PageSize: {PageSize}",
                patientAbhaAddress, pageNumber, pageSize);

            var requests = await _service.GetConsentRequestsByPatientAsync(patientAbhaAddress, pageNumber, pageSize);

            return Ok(new HiuConsentApiResponse<object>(
                true, 200, "Consent requests retrieved successfully",
                new { data = requests, count = requests.Count, pageNumber, pageSize }, correlationId: correlationId));
        }
        catch (Exception ex)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";
            _logger.LogError(ex,
                "Error retrieving consent requests | CorrelationId: {CorrelationId}",
                correlationId);
            return StatusCode(500, new HiuConsentApiResponse<object>(
                false, 500, "Error retrieving consent requests", correlationId: correlationId));
        }
    }

    /// <summary>
    /// Retrieves details of a specific consent request by ConsentRequestId.
    /// GET /api/hiecm/consent/v3/request-details/{consentRequestId}
    /// </summary>
    /// <param name="consentRequestId">The ConsentRequestId to retrieve.</param>
    /// <returns>200 OK with request details if found.</returns>
    [HttpGet("request-details/{consentRequestId}")]
    [Produces("application/json")]
    public async Task<IActionResult> GetConsentRequestDetailsAsync(
        [FromRoute] string consentRequestId)
    {
        try
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";

            if (string.IsNullOrWhiteSpace(consentRequestId))
            {
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "ConsentRequestId is required", correlationId: correlationId));
            }

            _logger.LogInformation(
                "Retrieving consent request details | ConsentRequestId: {ConsentRequestId}",
                consentRequestId);

            var request = await _service.GetConsentRequestDetailsAsync(consentRequestId);

            if (request == null)
            {
                return NotFound(new HiuConsentApiResponse<object>(
                    false, 404, "Consent request not found", correlationId: correlationId));
            }

            return Ok(new HiuConsentApiResponse<object>(
                true, 200, "Consent request details retrieved successfully",
                request, correlationId: correlationId));
        }
        catch (Exception ex)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";
            _logger.LogError(ex,
                "Error retrieving consent request details | CorrelationId: {CorrelationId}",
                correlationId);
            return StatusCode(500, new HiuConsentApiResponse<object>(
                false, 500, "Error retrieving consent request details", correlationId: correlationId));
        }
    }

    /// <summary>
    /// Retrieves consent request details by ConsentId.
    /// GET /api/hiecm/consent/v3/by-consent-id/{consentId}
    /// </summary>
    /// <param name="consentId">The ConsentId to retrieve.</param>
    /// <returns>200 OK with request details if found.</returns>
    [HttpGet("by-consent-id/{consentId}")]
    [Produces("application/json")]
    public async Task<IActionResult> GetConsentRequestByConsentIdAsync(
        [FromRoute] string consentId)
    {
        try
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";

            if (string.IsNullOrWhiteSpace(consentId))
            {
                return BadRequest(new HiuConsentApiResponse<object>(
                    false, 400, "ConsentId is required", correlationId: correlationId));
            }

            _logger.LogInformation(
                "Retrieving consent request by ConsentId | ConsentId: {ConsentId}",
                consentId);

            var request = await _service.GetConsentRequestByConsentIdAsync(consentId);

            if (request == null)
            {
                return NotFound(new HiuConsentApiResponse<object>(
                    false, 404, "Consent not found", correlationId: correlationId));
            }

            return Ok(new HiuConsentApiResponse<object>(
                true, 200, "Consent request retrieved successfully",
                request, correlationId: correlationId));
        }
        catch (Exception ex)
        {
            var correlationId = HttpContext.Items["CorrelationId"]?.ToString() ?? "N/A";
            _logger.LogError(ex,
                "Error retrieving consent request by ConsentId | CorrelationId: {CorrelationId}",
                correlationId);
            return StatusCode(500, new HiuConsentApiResponse<object>(
                false, 500, "Error retrieving consent request", correlationId: correlationId));
        }
    }
}
