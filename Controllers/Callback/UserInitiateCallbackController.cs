using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Helpers;
using WEBABDMM2API.Models.Entities;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Controllers.Callback;

/// <summary>
/// Callback endpoints for User-initiated ABDM operations.
/// ABDM Gateway calls these endpoints asynchronously.
/// </summary>
[ApiController]
//[Route("api/v1/callback/user")]
[Produces("application/json")]
public sealed class UserInitiateCallbackController : ControllerBase
{
    private readonly ICallbackLogRepository _callbackLogRepository;
    private readonly ILogger<UserInitiateCallbackController> _logger;
    private readonly IUserInitiateCallbackService _userInitiateCallbackService;
    public UserInitiateCallbackController(
        ICallbackLogRepository callbackLogRepository,
        ILogger<UserInitiateCallbackController> logger,
        IUserInitiateCallbackService userInitiateCallbackService)
    {
        _callbackLogRepository = callbackLogRepository;
        _logger = logger;
        _userInitiateCallbackService = userInitiateCallbackService;
    }

    /// <summary>
    /// Callback to HIP for patient discovery.
    /// </summary>
    [HttpPost("/api/v3/hip/patient/care-context/discover")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> OnDiscovery([FromBody] DiscoveryCallbackResponse response)
    {
        JsonSerializer.Serialize(response);

        _logger.LogInformation("Callback received: Discovery | RequestId: {RequestId}", response.TransactionId);

        await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
        {
            RequestId = response.TransactionId,
            CallbackType = AbdmConstants.CallbackDiscovery,
            RequestBody = JsonSerializer.Serialize(response),
            TransactionId = response.TransactionId,
            ReceivedAtUtc = DateTime.UtcNow
        });

        var result = await _userInitiateCallbackService.HandleDiscoveryCallbackAsync(response);

        if (result.Success)
        {
            return Ok();
        }

        return BadRequest();
    }

    /// <summary>
    /// HIE-CM callback on health record discovery response.
    /// Invoked by HIE-CM for sharing the response of health record discover. // 5.3.4 
    /// </summary>
    [HttpPost("/api/v3/hiu/patient/care-context/on-discover")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> OnDiscoveryResponse([FromBody] OnDiscoverCallbackResponse response)
    {
        _logger.LogInformation(
            "Callback received: On-Discover | TransactionId: {TransactionId} | RequestId: {RequestId}",
            response.TransactionId,
            response.Response?.RequestId
        );

        await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
        {
            RequestId = response.Response?.RequestId ?? response.TransactionId,
            CallbackType = AbdmConstants.CallbackOnDiscover,
            RequestBody = JsonSerializer.Serialize(response),
            TransactionId = response.TransactionId,
            ReceivedAtUtc = DateTime.UtcNow
        });

        var result = await _userInitiateCallbackService.HandleOnDiscoverCallbackAsync(response);

        if (result.Success)
        {
            return Accepted();
        }

        return BadRequest(result);
    }

    /// <summary>
    /// Callback on health record link init.
    /// HIE-CM calls this to initiate linking of patient health records to HIP.
    /// </summary>
    /// 5.3.6 HIE-CM callback on health record link init
    [HttpPost("/api/v3/hip/link/care-context/init")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    // 5.3.6 HIE-CM callback on health record link init 
    public async Task<IActionResult> OnLinkInit([FromBody] LinkInitCallbackResponse response)
    {
        _logger.LogInformation(
            "Callback received: Link Init | TransactionId: {TransactionId} | AbhaAddress: {AbhaAddress}",
            response.TransactionId,
            response.AbhaAddress
        );

        await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
        {
            RequestId = response.TransactionId,
            CallbackType = AbdmConstants.CallbackLinkInit,
            RequestBody = JsonSerializer.Serialize(response),
            TransactionId = response.TransactionId,
            ReceivedAtUtc = DateTime.UtcNow
        });

        var result = await _userInitiateCallbackService.HandleLinkInitCallbackAsync(response);

        if (result.Success)
        {
            return Accepted();
        }

        return BadRequest(result);
    }

    /// <summary>
    /// HIE-CM callback on health record link response.
    /// Invoked by HIE-CM to share the response of the link on-init request from HIP.
    /// </summary>
    /// 5.3.8 HIE-CM response on health record link Callback
    [HttpPost("/api/v3/hiu/patient/care-context/on-init")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> OnInit([FromBody] OnInitCallbackResponse response)
    {
        _logger.LogInformation(
            "Callback received: On-Init | TransactionId: {TransactionId} | RequestId: {RequestId}",
            response.TransactionId,
            response.Response?.RequestId
        );

        await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
        {
            RequestId = response.Response?.RequestId ?? response.TransactionId,
            CallbackType = AbdmConstants.CallbackOnInit,
            RequestBody = JsonSerializer.Serialize(response),
            TransactionId = response.TransactionId,
            ReceivedAtUtc = DateTime.UtcNow
        });

        var result = await _userInitiateCallbackService.HandleOnInitCallbackAsync(response);

        if (result.Success)
        {
            return Accepted();
        }

        return BadRequest(result);
    }

    /// <summary>
    /// HIE-CM callback for health record confirmation.
    /// Invoked by HIE-CM to confirm patient health records to HIP.
    /// </summary>
    /// 5.3.10 HIE-CM callback for health record confirmation
    [HttpPost("/api/v3/hip/link/care-context/confirm")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> OnLinkConfirm([FromBody] LinkConfirmCallbackResponse response)
    {
        _logger.LogInformation(
            "Callback received: Link Confirm | LinkRefNumber: {LinkRefNumber}",
            response.Confirmation?.LinkRefNumber
        );

        await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
        {
            RequestId = response.Confirmation?.LinkRefNumber ?? response.RequestId,
            CallbackType = AbdmConstants.CallbackLinkConfirm,
            RequestBody = JsonSerializer.Serialize(response),
            TransactionId = response.TransactionId,
            ReceivedAtUtc = DateTime.UtcNow
        });

        var result = await _userInitiateCallbackService.HandleLinkConfirmCallbackAsync(response);

        if (result.Success)
        {
            return Accepted();
        }

        return BadRequest(result);
    }

    /// <summary>
    /// HIE-CM callback response for on-confirm.
    /// Invoked by HIE-CM to share the response of on-confirm API from HIP.
    /// </summary>
    /// 5.3.12 HIE-CM response on health record on-confirm
    [HttpPost("/api/v3/hiu/patient/care-context/on-confirm")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> OnConfirm([FromBody] OnConfirmCallbackResponse response)
    {
        _logger.LogInformation(
            "Callback received: On-Confirm | RequestId: {RequestId} | TransactionId: {TransactionId}",
            response.Response?.RequestId,
            response.TransactionId
        );

        await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
        {
            RequestId = response.Response?.RequestId ?? response.TransactionId,
            CallbackType = AbdmConstants.CallbackOnConfirm,
            RequestBody = JsonSerializer.Serialize(response),
            TransactionId = response.TransactionId,
            ReceivedAtUtc = DateTime.UtcNow
        });

        var result = await _userInitiateCallbackService.HandleOnConfirmCallbackAsync(response);

        if (result.Success)
        {
            return Accepted();
        }

        return BadRequest(result);
    }
}
