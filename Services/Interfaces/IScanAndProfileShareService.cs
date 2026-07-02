using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;

namespace WEBABDMM2API.Services.Interfaces;

public interface IScanAndProfileShareService
{
    Task<ApiResponse<object>> ProfileShareAsync(
        ProfileShareRequest request,
        string accessToken);

    Task<ApiResponse<object>> ProfileOnShareAsync(
        ProfileOnShareRequest request,
        string accessToken);
}