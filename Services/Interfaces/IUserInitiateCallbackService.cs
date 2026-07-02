using WEBABDMM2API.Models.Response;

namespace WEBABDMM2API.Services.Interfaces;

public interface IUserInitiateCallbackService
{
    Task<ApiResponse<object>> HandleDiscoveryCallbackAsync(DiscoveryCallbackResponse response);

    Task<ApiResponse<object>> HandleOnDiscoverCallbackAsync(OnDiscoverCallbackResponse response);

    Task<ApiResponse<object>> HandleLinkInitCallbackAsync(LinkInitCallbackResponse response);

    Task<ApiResponse<object>> HandleOnInitCallbackAsync(OnInitCallbackResponse response);

    Task<ApiResponse<object>> HandleLinkConfirmCallbackAsync(LinkConfirmCallbackResponse response);

    Task<ApiResponse<object>> HandleOnConfirmCallbackAsync(OnConfirmCallbackResponse response);
}