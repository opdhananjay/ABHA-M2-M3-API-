using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;

namespace WEBABDMM2API.Services.Interfaces;

/// <summary>
/// Service for handling ABDM Data Flow operations (5.3 specification)
/// - 5.3.1: Health Information Request initiated by HIU
/// - 5.3.2: Callback acknowledgement from CM to HIU
/// - 5.3.3: Data transfer status notifications
/// </summary>
public interface IDataFlowService
{
    /// <summary>
    /// 5.3.1 - Initiate health information request from HIU to HIP via ABDM
    /// </summary>
    Task<ApiResponse<object>> InitiateHealthInformationRequestAsync(
        HealthInformationInitiateRequest request,
        string accessToken);

    /// <summary>
    /// 5.3.2 - Handle callback from ABDM confirming health information request received
    /// </summary>
    Task<ApiResponse<object>> HandleHealthInformationOnRequestCallbackAsync(
        HealthInformationOnRequestCallbackRequest request);

    /// <summary>
    /// Respond to consent notification from ABDM
    /// </summary>
    Task<ApiResponse<object>> RespondToConsentNotifyAsync(
        ConsentNotifyRequest request,
        string accessToken);

    /// <summary>
    /// Acknowledge health information request from HIP
    /// </summary>
    Task<ApiResponse<object>> AcknowledgeHealthInformationRequestAsync(
        HealthInformationRequestModel request,
        string accessToken);

    /// <summary>
    /// Push health data from HIP to HIU
    /// </summary>
    Task<ApiResponse<object>> PushHealthDataAsync(
        DataPushRequest request,
        string accessToken);

    /// <summary>
    /// 5.3.3 - Notify ABDM about data transfer status (HIU/HIP)
    /// </summary>
    Task<ApiResponse<object>> NotifyHealthInformationAsync(
        HealthInformationNotifyRequest request,
        string accessToken);
}