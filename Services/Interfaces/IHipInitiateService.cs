using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;

namespace WEBABDMM2API.Services.Interfaces;

/// <summary>
/// Service for HIP-initiated ABDM operations (link tokens, care contexts, notifications).
/// </summary>
public interface IHipInitiateService
{
    Task<ApiResponse<object>> RequestLinkTokenGenerationAsync(LinkTokenGenerationRequest linkTokenGenerationRequest,string accessToken);
    Task<ApiResponse<object>> LinkCareContextAsync(LinkCareContextReq request, string accessToken);
    Task<ApiResponse<object>> GetAllPatientLinksAsync(GetAllPatientLinksRequest request, string accessToken);
    Task<ApiResponse<object>> NotifyCareContextUpdateAsync(NotifyCareContextRequest request, string accessToken);
    Task<ApiResponse<object>> SendSmsNotificationAsync(SmsNotificationRequest request, string accessToken);
}
