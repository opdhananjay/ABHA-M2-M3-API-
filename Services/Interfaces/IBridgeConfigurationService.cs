using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;

namespace WEBABDMM2API.Services.Interfaces;

/// <summary>
/// Service for ABDM bridge configuration operations.
/// </summary>
public interface IBridgeConfigurationService
{
    Task<ApiResponse<object>> UpdateBridgeUrlAsync(UpdateBridgeUrlRequest request, string accessToken);
    Task<ApiResponse<object>> FindBridgeByServiceIdAsync(FindBridgeByServiceIdRequest request, string accessToken);
    Task<ApiResponse<object>> FindServicesByBridgeIdAsync(FindServicesByBridgeIdRequest request, string accessToken);
}
