using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using WEBABDMM2API.Logging;
using WEBABDMM2API.Models.Configuration;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Services.Implementations;

public sealed class ScanAndProfileShareService : IScanAndProfileShareService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AbdmGatewaySettings _settings;
    private readonly IAppLogger _logger;

    private static readonly JsonSerializerOptions s_jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public ScanAndProfileShareService(
        IHttpClientFactory httpClientFactory,
        IOptions<AbdmGatewaySettings> settings,
        IAppLogger logger)
    {
        _httpClientFactory = httpClientFactory;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<ApiResponse<object>> ProfileShareAsync(
        ProfileShareRequest request,
        string accessToken)
    {
        return await PostToAbdmAsync(
            _settings.Endpoints.ProfileShare,
            request,
            request.RequestId,
            accessToken,
            "Profile share initiated successfully."
        );
    }

    public async Task<ApiResponse<object>> ProfileOnShareAsync(
        ProfileOnShareRequest request,
        string accessToken)
    {
        return await PostToAbdmAsync(
            _settings.Endpoints.ProfileOnShare,
            request,
            request.RequestId,
            accessToken,
            "Profile on-share acknowledged successfully."
        );
    }

    private async Task<ApiResponse<object>> PostToAbdmAsync<T>(
        string endpoint,
        T request,
        string requestId,
        string accessToken,
        string successMessage)
    {
        var client = _httpClientFactory.CreateClient("AbdmGateway");

        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", accessToken);

        var json = JsonSerializer.Serialize(request, s_jsonOptions);

        var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json"
        );

        _logger.LogAbdmRequest(endpoint, requestId);

        var response = await client.PostAsync(endpoint, content);

        var responseBody = await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            return new ApiResponse<object>(
                false,
                (int)response.StatusCode,
                "ABDM profile share request failed.",
                responseBody
            );
        }

        return new ApiResponse<object>(
            true,
            (int)response.StatusCode,
            successMessage,
            responseBody
        );
    }
}