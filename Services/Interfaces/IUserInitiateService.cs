using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;

namespace WEBABDMM2API.Services.Interfaces;

public interface IUserInitiateService
{
    Task<ApiResponse<object>> PatientHealthRecordDiscoveryAsync(
        PatientDiscoveryRequest request,
        string accessToken);

    Task<ApiResponse<object>> DiscoveryResponseAsync(
        string accessToken,string transactionId);

    Task<ApiResponse<object>> PatientHealthRecordLinkInitAsync(
        LinkInitRequest request,
        string accessToken);

    Task<ApiResponse<object>> LinkInitResponseAsync(
        string accessToken,
        string transactionId);

    Task<ApiResponse<object>> PatientHealthRecordConfirmAsync(
        string accessToken,
        string transactionId);

    Task<ApiResponse<object>> LinkConfirmResponseAsync(
        string accessToken,
        string transactionId);
}