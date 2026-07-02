using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Helpers;
using WEBABDMM2API.Models.Entities;
using WEBABDMM2API.Models.Response;

namespace WEBABDMM2API.Controllers.Callback;


// DATA FLOW THIS CONTROLLER IS NOT USED FOR ANYWHERE IN THE CODEBASE.


/// <summary>
/// Callback endpoints for ABDM data flow operations.
/// </summary>
[ApiController]
[Route("api/v1/callback/data-flow")]
[Produces("application/json")]
public sealed class DataFlowCallbackController : ControllerBase
{
    private readonly ICallbackLogRepository _callbackLogRepository;
    private readonly ILogger<DataFlowCallbackController> _logger;

    public DataFlowCallbackController(
        ICallbackLogRepository callbackLogRepository,
        ILogger<DataFlowCallbackController> logger)
    {
        _callbackLogRepository = callbackLogRepository;
        _logger = logger;
    }

    /// <summary>
    /// Callback to HIP when a consent request is APPROVED/REVOKED.
    /// </summary>
    [HttpPost("on-consent-notify")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> OnConsentNotify([FromBody] ConsentNotifyCallbackResponse response)
    {
        _logger.LogInformation("Callback received: Consent Notify | RequestId: {RequestId}", response.RequestId);

        await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
        {
            RequestId = response.RequestId,
            CallbackType = AbdmConstants.CallbackConsentNotify,
            RequestBody = JsonSerializer.Serialize(response),
            ReceivedAtUtc = DateTime.UtcNow
        });

        return Accepted();
    }

    /// <summary>
    /// Callback to HIP for health information request.
    /// </summary>
    [HttpPost("on-health-info-request")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> OnHealthInfoRequest([FromBody] HealthInformationCallbackResponse response)
    {
        _logger.LogInformation("Callback received: Health Info Request | RequestId: {RequestId}", response.RequestId);

        await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
        {
            RequestId = response.RequestId,
            CallbackType = AbdmConstants.CallbackHealthInfoRequest,
            RequestBody = JsonSerializer.Serialize(response),
            ReceivedAtUtc = DateTime.UtcNow
        });

        return Accepted();
    }
}
