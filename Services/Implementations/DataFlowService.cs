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
/// Service handling ABDM Data Flow operations per 5.3 specification
/// </summary>
public sealed class DataFlowService : IDataFlowService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AbdmGatewaySettings _settings;
    private readonly IAppLogger _logger;

    private static readonly JsonSerializerOptions s_jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public DataFlowService(
        IHttpClientFactory httpClientFactory,
        IOptions<AbdmGatewaySettings> settings,
        IAppLogger logger)
    {
        _httpClientFactory = httpClientFactory;
        _settings = settings.Value;
        _logger = logger;
    }

    /// <summary>
    /// 5.3.1 - Initiate health information request from HIU to HIP via ABDM
    /// </summary>
    public async Task<ApiResponse<object>> InitiateHealthInformationRequestAsync(
        HealthInformationInitiateRequest request,
        string accessToken)
    {
        try
        {
            var consentId = request?.HiRequest?.Consent?.Id ?? "N/A";

            return await PostToAbdmAsync(
                _settings.Endpoints.HealthInformationRequest,
                request,
                consentId,
                accessToken,
                "Health information request initiated successfully."
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error initiating health information request");
            return new ApiResponse<object>(
                false,
                500,
                "Error initiating health information request",
                ex.Message
            );
        }
    }

    /// <summary>
    /// 5.3.2 - Handle callback from ABDM confirming health information request received
    /// </summary>
    public async Task<ApiResponse<object>> HandleHealthInformationOnRequestCallbackAsync(
        HealthInformationOnRequestCallbackRequest request)
    {
        try
        {
            var transactionId = request?.HiRequest?.TransactionId ?? "N/A";
            var requestId = request?.Response?.RequestId ?? "N/A";

            _logger.LogInformation(
                "Processing on-request callback | TransactionId: {TransactionId} | RequestId: {RequestId}",
                transactionId,
                requestId);

            // Check for errors in callback
            if (request?.Error != null)
            {
                _logger.LogWarning(
                    "On-request callback error | Code: {Code} | Message: {Message}",
                    request.Error.Code,
                    request.Error.Message);

                return new ApiResponse<object>(
                    false,
                    400,
                    $"ABDM Error: {request.Error.Message}",
                    request.Error
                );
            }

            // Validate transaction ID received
            if (request?.HiRequest == null || string.IsNullOrWhiteSpace(request.HiRequest.TransactionId))
            {
                _logger.LogWarning("Invalid on-request callback: missing transaction ID");
                return new ApiResponse<object>(
                    false,
                    400,
                    "Transaction ID is required in callback"
                );
            }

            _logger.LogInformation(
                "On-request callback processed successfully | TransactionId: {TransactionId}",
                transactionId);

            return new ApiResponse<object>(
                true,
                202,
                "On-request callback acknowledged",
                new { transactionId = request.HiRequest.TransactionId, requestId }
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error handling on-request callback");
            return new ApiResponse<object>(
                false,
                500,
                "Error processing callback",
                ex.Message
            );
        }
    }

    public async Task<ApiResponse<object>> RespondToConsentNotifyAsync(
        ConsentNotifyRequest request,
        string accessToken)
    {
        return await PostToAbdmAsync(
            _settings.Endpoints.ConsentNotify,
            request,
            request.RequestId,
            accessToken,
            "Consent notification acknowledged successfully."
        );
    }

    public async Task<ApiResponse<object>> AcknowledgeHealthInformationRequestAsync(
        HealthInformationRequestModel request,
        string accessToken)
    {
        return await PostToAbdmAsync(
            _settings.Endpoints.HealthInformationRequest,
            request,
            request.RequestId,
            accessToken,
            "Health information request acknowledged successfully."
        );
    }

    public async Task<ApiResponse<object>> PushHealthDataAsync(
        DataPushRequest request,
        string accessToken)
    {
        return await PostToAbdmAsync(
            _settings.Endpoints.DataPush,
            request,
            request.TransactionId,
            accessToken,
            "Health data pushed successfully."
        );
    }

    /// <summary>
    /// 5.3.3 - Notify ABDM about data transfer status (HIU/HIP)
    /// </summary>
    public async Task<ApiResponse<object>> NotifyHealthInformationAsync(
        HealthInformationNotifyRequest request,
        string accessToken)
    {
        return await PostToAbdmAsync(
            _settings.Endpoints.HealthInformationNotify,
            request,
            request.TransactionId,
            accessToken,
            "Health information notification sent successfully."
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

        var json = JsonSerializer.Serialize(
            request,
            s_jsonOptions
        );

        var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json"
        );

        _logger.LogAbdmRequest(
            endpoint,
            requestId
        );

        var response = await client.PostAsync(
            endpoint,
            content
        );

        var responseBody =
            await response.Content.ReadAsStringAsync();

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "ABDM Data Flow Failed | Endpoint: {Endpoint} | RequestId: {RequestId} | Response: {Response}",
                endpoint,
                requestId,
                responseBody
            );

            return new ApiResponse<object>(
                false,
                (int)response.StatusCode,
                "ABDM data flow request failed.",
                responseBody
            );
        }

        _logger.LogInformation(
            "ABDM Data Flow Success | Endpoint: {Endpoint} | RequestId: {RequestId}",
            endpoint,
            requestId
        );

        return new ApiResponse<object>(
            true,
            (int)response.StatusCode,
            successMessage,
            responseBody
        );
    }
}