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

/// <summary>
/// Handles ABDM bridge configuration operations.
/// </summary>
public sealed class BridgeConfigurationService : IBridgeConfigurationService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AbdmGatewaySettings _settings;
    private readonly IAppLogger _logger;

    private static readonly JsonSerializerOptions s_jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public BridgeConfigurationService(
        IHttpClientFactory httpClientFactory,
        IOptions<AbdmGatewaySettings> settings,
        IAppLogger logger)
    {
        _httpClientFactory = httpClientFactory;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<ApiResponse<object>> UpdateBridgeUrlAsync(UpdateBridgeUrlRequest request, string accessToken)
    {
        var client = CreateAuthorizedClient(accessToken);
        
        var json = JsonSerializer.Serialize(request, s_jsonOptions);
        
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        _logger.LogAbdmRequest(_settings.Endpoints.UpdateBridgeUrl, "N/A");
        
        var response = await client.PatchAsync(_settings.Endpoints.UpdateBridgeUrl, content);

        var responseBody = await response.Content.ReadAsStringAsync();

        // Failure case
        if (!response.IsSuccessStatusCode)
        {
            return new ApiResponse<object>(
               false,
               (int)response.StatusCode,
               responseBody,
               null
           );
        }

        return new ApiResponse<object>(true, (int)response.StatusCode, responseBody == "" ? "Updatd Processing" : responseBody);

    }

    public async Task<ApiResponse<object>> FindBridgeByServiceIdAsync(FindBridgeByServiceIdRequest request, string accessToken)
    {
        var client = CreateAuthorizedClient(accessToken);

        var url = $"{_settings.Endpoints.FindBridgeByServiceId}/{Uri.EscapeDataString(request.ServiceId)}";

        _logger.LogAbdmRequest(_settings.Endpoints.FindBridgeByServiceId, "N/A");

        client.DefaultRequestHeaders.Add("X-HI-ID", _settings.XHipId);

        var response = await client.GetAsync(url);

        var responseBody = await response.Content.ReadAsStringAsync();

        // Failure case
        if (!response.IsSuccessStatusCode)
        {
            return new ApiResponse<object>(
               false,
               (int)response.StatusCode,
               responseBody,
               null
           );
        }

        return new ApiResponse<object>(true, (int)response.StatusCode, responseBody);
    }

    public async Task<ApiResponse<object>> FindServicesByBridgeIdAsync(FindServicesByBridgeIdRequest request, string accessToken)
    {
        var client = CreateAuthorizedClient(accessToken);

        var url = $"{_settings.Endpoints.FindServicesByBridgeId}?bridgeId={Uri.EscapeDataString(request.BridgeId)}";

        _logger.LogAbdmRequest(_settings.Endpoints.FindServicesByBridgeId, "N/A");

        var response = await client.GetAsync(url);
        
        var responseBody = await response.Content.ReadAsStringAsync();

        // Failure case
        if (!response.IsSuccessStatusCode)
        {
            return new ApiResponse<object>(
               false,
               (int)response.StatusCode,
               responseBody,
               null
           );
        }

        return new ApiResponse<object>(true, (int)response.StatusCode, responseBody);
    }

    private HttpClient CreateAuthorizedClient(string accessToken)
    {
        var client = _httpClientFactory.CreateClient("AbdmGateway");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }
}
