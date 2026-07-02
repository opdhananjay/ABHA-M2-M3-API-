using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Helpers;
using WEBABDMM2API.Models.Entities;
using WEBABDMM2API.Models.Response;

namespace WEBABDMM2API.Controllers.Callback;

/// <summary>
/// Callback endpoints for scan and profile share operations.
/// </summary>
[ApiController]
[Route("api/v1/callback/profile")]
[Produces("application/json")]
public sealed class ScanAndProfileShareCallbackController : ControllerBase
{
    private readonly ICallbackLogRepository _callbackLogRepository;
    private readonly ILogger<ScanAndProfileShareCallbackController> _logger;

    public ScanAndProfileShareCallbackController(
        ICallbackLogRepository callbackLogRepository,
        ILogger<ScanAndProfileShareCallbackController> logger)
    {
        _callbackLogRepository = callbackLogRepository;
        _logger = logger;
    }

    /// <summary>
    /// Profile share callback from ABDM.
    /// </summary>
    [HttpPost("on-share")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> OnProfileShare([FromBody] ProfileShareCallbackResponse response)
    {
        _logger.LogInformation("Callback received: Profile Share | RequestId: {RequestId}", response.RequestId);

        await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
        {
            RequestId = response.RequestId,
            CallbackType = AbdmConstants.CallbackProfileShare,
            RequestBody = JsonSerializer.Serialize(response),
            ReceivedAtUtc = DateTime.UtcNow
        });

        return Accepted();
    }

    /// <summary>
    /// Profile on-share callback from ABDM.
    /// </summary>
    [HttpPost("on-profile-on-share")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> OnProfileOnShare([FromBody] ProfileOnShareCallbackResponse response)
    {
        _logger.LogInformation("Callback received: Profile On-Share | RequestId: {RequestId}", response.RequestId);

        await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
        {
            RequestId = response.RequestId,
            CallbackType = AbdmConstants.CallbackProfileOnShare,
            RequestBody = JsonSerializer.Serialize(response),
            ReceivedAtUtc = DateTime.UtcNow
        });

        return Accepted();
    }
}
