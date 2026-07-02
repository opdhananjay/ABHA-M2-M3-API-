using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Helpers;
using WEBABDMM2API.Logging;
using WEBABDMM2API.Models.Configuration;
using WEBABDMM2API.Models.Enums;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Services.Implementations;

public sealed class UserInitiateService : IUserInitiateService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AbdmGatewaySettings _settings;
    private readonly IAppLogger _logger;
    private readonly IUserInitiatedTransactionRepository _userInitiateCallbackRepository;
    private readonly ILinkedCareContextRepository _linkedCareContextRepository;

    private static readonly JsonSerializerOptions s_jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public UserInitiateService(
        IHttpClientFactory httpClientFactory,
        IOptions<AbdmGatewaySettings> settings,
        IAppLogger logger,
        IUserInitiatedTransactionRepository userInitiateCallbackRepository,
        ILinkedCareContextRepository linkedCareContextRepository)
    {
        _httpClientFactory = httpClientFactory;
        _settings = settings.Value; 
        _logger = logger;
        _userInitiateCallbackRepository = userInitiateCallbackRepository;
        _linkedCareContextRepository = linkedCareContextRepository;
    }

    public async Task<ApiResponse<object>> PatientHealthRecordDiscoveryAsync(
        PatientDiscoveryRequest request,
        string accessToken)
    {
        return await PostToAbdmAsync(
            _settings.Endpoints.PatientDiscovery,
            request,
            request.RequestId,
            accessToken,
            "Patient discovery initiated successfully."
        );
    }

    public async Task<ApiResponse<object>> DiscoveryResponseAsync(
        string accessToken, string transactionId)
    {
        var transaction = await _userInitiateCallbackRepository.GetByTransactionIdAsync(transactionId);

        if (transaction is null)
        {
            _logger.LogWarning(
               "No active UserInitiatedTransactions found for TransactionId: {TransactionId}",
               transactionId
            );

            return new ApiResponse<object>(
               false,
               StatusCodes.Status404NotFound,
               "No current UserInitiatedTransactions transaction found"
            );
        }

        // Fetch linked care contexts for the ABHA address
        var linkedCareContexts = await _linkedCareContextRepository.GetByAbhaAddressAsync(transaction.AbhaAddress);

        // Build the on-discover response payload
        object request;

        if (linkedCareContexts is null || linkedCareContexts.Count == 0)
        {
            _logger.LogWarning(
               "No linked care contexts found for AbhaAddress: {AbhaAddress}",
               transaction.AbhaAddress
            );

            // Failure response when no data found
            request = new
            {
                transactionId = transaction.TransactionId,
                error = new
                {
                    code = "ABDM-1010",
                    message = "No data found"
                },
                response = new
                {
                    requestId = transaction.RequestId
                }
            };
        }
        else
        {
            // Build patient list from the latest LinkedCareContext (first record)
            var patients = new List<DiscoveryPatientItem>();

            var latestLinkedContext = linkedCareContexts.First();
            if (!string.IsNullOrEmpty(latestLinkedContext.PatientsJson))
            {
                var parsedPatients = JsonSerializer.Deserialize<List<DiscoveryPatientItem>>(latestLinkedContext.PatientsJson, s_jsonOptions);
                if (parsedPatients != null)
                {
                    patients.AddRange(parsedPatients);
                }
            }

            // Success response with patients - using explicit object mapping to ensure correct structure
            request = new
            {
                transactionId = transaction.TransactionId,
                patient = patients.Select(p => new
                {
                    referenceNumber = transaction.AbhaAddress,
                    display = p.Display,
                    careContexts = p.CareContexts.Select(cc => new
                    {
                        referenceNumber = cc.ReferenceNumber,
                        display = cc.Display
                    }),
                    hiType = p.HiType,
                    count = p.Count
                }),
                matchedBy = new[] { "MR" },
                error =  new {
                    code = "ABDM-9999",
                    message = "error message"
                },
                response = new
                {
                    requestId = transaction.RequestId
                }
            };
        }

        JsonSerializer.Serialize(request);

        var client = CreateAuthorizedClient(accessToken, _settings.XHipId);
       
        var json = JsonSerializer.Serialize(request, s_jsonOptions);

        var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json"
        );

        // Update transaction status
        await _userInitiateCallbackRepository.UpdateStepAsync(
           transaction.TransactionId,
           UserInitiatedStep.DiscoveryCompleted,
           UserInitiatedStatus.InProgress
        );

        await _userInitiateCallbackRepository.SetRequestPayloadAsync(
           transaction.TransactionId,
           json
        );  

        _logger.LogAbdmRequest(
           _settings.Endpoints.DiscoveryResponse,
           transaction.RequestId,
           transaction.AbhaAddress
        );

        var response = await client.PostAsync(
           _settings.Endpoints.DiscoveryResponse,
           content
        );

        var responseBody = await response.Content.ReadAsStringAsync();

        await _userInitiateCallbackRepository.SetResponsePayloadAsync(
           transaction.TransactionId,
           responseBody
        );

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
               "on-discover response failed | RequestId: {RequestId} | Response: {Response}",
               transaction.RequestId,
               responseBody
            );

            await _userInitiateCallbackRepository.UpdateStepAsync(
               transaction.TransactionId,
               UserInitiatedStep.DiscoveryCompleted,
               UserInitiatedStatus.Failed,
               responseBody
            );

            return new ApiResponse<object>(
                false,
                (int)response.StatusCode,
                "on-discover response sharing failed",
                responseBody
            );
        }

        _logger.LogInformation(
           "on-discover response successful | RequestId: {RequestId} | AbhaAddress: {AbhaAddress}",
           transaction.RequestId,
           transaction.AbhaAddress
        );

        return new ApiResponse<object>(
            true,
            (int)response.StatusCode,
            "on-discover response shared successfully",
            responseBody
        );
    }

    public async Task<ApiResponse<object>> PatientHealthRecordLinkInitAsync(
        LinkInitRequest request,
        string accessToken)
    {
        return await PostToAbdmAsync(
            _settings.Endpoints.LinkInit,
            request,
            request.RequestId,
            accessToken,
            "Link init initiated successfully."
        );
    }

    // 5.3.7 HMIS/LMIS response on health record link                                          
    public async Task<ApiResponse<object>> LinkInitResponseAsync(
        string accessToken,
        string transactionId)
    {
        var transaction = await _userInitiateCallbackRepository.GetByTransactionIdAsync(transactionId);

        if (transaction is null)
        {
            _logger.LogWarning(
               "No active UserInitiatedTransactions found for TransactionId: {TransactionId}",
               transactionId
            );

            return new ApiResponse<object>(
               false,
               StatusCodes.Status404NotFound,
               "No current UserInitiatedTransactions transaction found"
            );
        }

        // Generate reference number for the link
        var referenceNumber = Guid.NewGuid().ToString();

        // Build the on-init response payload
        var request = new
        {
            transactionId = transaction.TransactionId,
            link = new
            {
                referenceNumber = referenceNumber,
                authenticationType = "MEDIATED",
                meta = new
                {
                    communicationMedium = "MOBILE",
                    communicationHint = "OTP",
                    communicationExpiry = DateTime.UtcNow.AddMinutes(10).ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
                }
            },
            response = new
            {
                requestId = transaction.RequestId
            }
        };

        var client = CreateAuthorizedClient(accessToken, _settings.XHipId);

        var json = JsonSerializer.Serialize(request, s_jsonOptions);

        var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json"
        );

        // Update transaction status
        await _userInitiateCallbackRepository.UpdateStepAsync(
           transaction.TransactionId,
           UserInitiatedStep.LinkInitCompleted,
           UserInitiatedStatus.InProgress
        );

        await _userInitiateCallbackRepository.SetRequestPayloadAsync(
           transaction.TransactionId,
           json
        );

        _logger.LogAbdmRequest(
           _settings.Endpoints.LinkInitResponse,
           transaction.RequestId,
           transaction.AbhaAddress
        );

        var response = await client.PostAsync(
           _settings.Endpoints.LinkInitResponse,
           content
        );

        var responseBody = await response.Content.ReadAsStringAsync();

        await _userInitiateCallbackRepository.SetResponsePayloadAsync(
           transaction.TransactionId,
           responseBody
        );

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
               "on-init response failed | TransactionId: {TransactionId} | Response: {Response}",
               transaction.TransactionId,
               responseBody
            );

            await _userInitiateCallbackRepository.UpdateStepAsync(
               transaction.TransactionId,
               UserInitiatedStep.LinkInitCompleted,
               UserInitiatedStatus.Failed,
               responseBody
            );

            return new ApiResponse<object>(
                false,
                (int)response.StatusCode,
                "on-init response sharing failed",
                responseBody
            );
        }

        _logger.LogInformation(
           "on-init response successful | TransactionId: {TransactionId} | ReferenceNumber: {ReferenceNumber}",
           transaction.TransactionId,
           referenceNumber
        );

        return new ApiResponse<object>(
            true,
            (int)response.StatusCode,
            "on-init response shared successfully",
            responseBody
        );
    }

    // 5.3.9 Patient health record confirm
    public async Task<ApiResponse<object>> PatientHealthRecordConfirmAsync(
        string accessToken,
        string transactionId)
    {
        var transaction = await _userInitiateCallbackRepository.GetByTransactionIdAsync(transactionId);

        if (transaction is null)
        {
            _logger.LogWarning(
               "No active UserInitiatedTransactions found for TransactionId: {TransactionId}",
               transactionId
            );

            return new ApiResponse<object>(
               false,
               StatusCodes.Status404NotFound,
               "No current UserInitiatedTransactions transaction found"
            );
        }

        // Get the link reference number from the transaction
        // This should be stored when we received the on-init callback
        if (string.IsNullOrEmpty(transaction.LinkReferenceNumber))
        {
            _logger.LogWarning(
               "No link reference number found for TransactionId: {TransactionId}",
               transactionId
            );

            return new ApiResponse<object>(
               false,
               StatusCodes.Status400BadRequest,
               "Link reference number not found. Link init may not be completed."
            );
        }

        // Build the confirm request payload
        var request = new
        {
            token = "123456", // TODO: This should come from actual OTP verification
            linkRefNumber = transaction.LinkReferenceNumber
        };

        var client = CreateAuthorizedClient(accessToken, null);
        // Add X-HIU-ID header
        client.DefaultRequestHeaders.Add("X-HIU-ID", _settings.XHiuId);

        var json = JsonSerializer.Serialize(request, s_jsonOptions);

        var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json"
        );

        // Update transaction status
        await _userInitiateCallbackRepository.UpdateStepAsync(
           transaction.TransactionId,
           UserInitiatedStep.LinkConfirmRequested,
           UserInitiatedStatus.InProgress
        );

        await _userInitiateCallbackRepository.SetRequestPayloadAsync(
           transaction.TransactionId,
           json
        );

        _logger.LogAbdmRequest(
           _settings.Endpoints.LinkConfirm,
           transaction.RequestId,
           transaction.AbhaAddress
        );

        var response = await client.PostAsync(
           _settings.Endpoints.LinkConfirm,
           content
        );

        var responseBody = await response.Content.ReadAsStringAsync();

        await _userInitiateCallbackRepository.SetResponsePayloadAsync(
           transaction.TransactionId,
           responseBody
        );

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
               "Link confirm failed | TransactionId: {TransactionId} | Response: {Response}",
               transaction.TransactionId,
               responseBody
            );

            await _userInitiateCallbackRepository.UpdateStepAsync(
               transaction.TransactionId,
               UserInitiatedStep.LinkConfirmRequested,
               UserInitiatedStatus.Failed,
               responseBody
            );

            return new ApiResponse<object>(
                false,
                (int)response.StatusCode,
                "Link confirm failed",
                responseBody
            );
        }

        _logger.LogInformation(
           "Link confirm successful | TransactionId: {TransactionId} | LinkRefNumber: {LinkRefNumber}",
           transaction.TransactionId,
           transaction.LinkReferenceNumber
        );

        return new ApiResponse<object>(
            true,
            (int)response.StatusCode,
            "Link confirm sent successfully",
            responseBody
        );
    }

    // 5.3.11 HMIS/LMIS response on health record confirm
    public async Task<ApiResponse<object>> LinkConfirmResponseAsync(
        string accessToken,
        string transactionId)
    {
        var transaction = await _userInitiateCallbackRepository.GetByTransactionIdAsync(transactionId);

        if (transaction is null)
        {
            _logger.LogWarning(
               "No active UserInitiatedTransactions found for TransactionId: {TransactionId}",
               transactionId
            );

            return new ApiResponse<object>(
               false,
               StatusCodes.Status404NotFound,
               "No current UserInitiatedTransactions transaction found"
            );
        }

        // Get the link reference number from the transaction
        if (string.IsNullOrEmpty(transaction.LinkReferenceNumber))
        {
            _logger.LogWarning(
               "No link reference number found for TransactionId: {TransactionId}",
               transactionId
            );

            return new ApiResponse<object>(
               false,
               StatusCodes.Status400BadRequest,
               "Link reference number not found"
            );
        }

        // Fetch linked care contexts for the ABHA address
        var linkedCareContexts = await _linkedCareContextRepository.GetByAbhaAddressAsync(transaction.AbhaAddress);

        if (linkedCareContexts is null || linkedCareContexts.Count == 0)
        {
            _logger.LogWarning(
               "No linked care contexts found for AbhaAddress: {AbhaAddress}",
               transaction.AbhaAddress
            );

            return new ApiResponse<object>(
               false,
               StatusCodes.Status404NotFound,
               "No linked care contexts found"
            );
        }

        // Build patient list from the latest LinkedCareContext
        var patients = new List<DiscoveryPatientItem>();

        var latestLinkedContext = linkedCareContexts.First();
        if (!string.IsNullOrEmpty(latestLinkedContext.PatientsJson))
        {
            var parsedPatients = JsonSerializer.Deserialize<List<DiscoveryPatientItem>>(latestLinkedContext.PatientsJson, s_jsonOptions);
            if (parsedPatients != null)
            {
                patients.AddRange(parsedPatients);
            }
        }

        // Build the on-confirm response payload
        var request = new
        {
            transactionId = transaction.TransactionId,
            patient = patients.Select(p => new
            {
                referenceNumber = p.ReferenceNumber,
                display = p.Display,
                careContexts = p.CareContexts.Select(cc => new
                {
                    referenceNumber = cc.ReferenceNumber,
                    display = cc.Display
                }),
                hiType = p.HiType,
                count = p.CareContexts.Count
            }),
            matchedBy = new[] { "MR" },
            response = new
            {
                requestId = transaction.RequestId
            }
        };

        var client = CreateAuthorizedClient(accessToken, _settings.XHipId);

        var json = JsonSerializer.Serialize(request, s_jsonOptions);

        var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json"
        );

        // Update transaction status
        await _userInitiateCallbackRepository.UpdateStepAsync(
           transaction.TransactionId,
           UserInitiatedStep.LinkCompleted,
           UserInitiatedStatus.InProgress
        );

        await _userInitiateCallbackRepository.SetRequestPayloadAsync(
           transaction.TransactionId,
           json
        );

        _logger.LogAbdmRequest(
           _settings.Endpoints.LinkConfirmResponse,
           transaction.RequestId,
           transaction.AbhaAddress
        );

        var response = await client.PostAsync(
           _settings.Endpoints.LinkConfirmResponse,
           content
        );

        var responseBody = await response.Content.ReadAsStringAsync();

        await _userInitiateCallbackRepository.SetResponsePayloadAsync(
           transaction.TransactionId,
           responseBody
        );

        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
               "on-confirm response failed | TransactionId: {TransactionId} | Response: {Response}",
               transaction.TransactionId,
               responseBody
            );

            await _userInitiateCallbackRepository.UpdateStepAsync(
               transaction.TransactionId,
               UserInitiatedStep.LinkCompleted,
               UserInitiatedStatus.Failed,
               responseBody
            );

            return new ApiResponse<object>(
                false,
                (int)response.StatusCode,
                "on-confirm response sharing failed",
                responseBody
            );
        }

        // Mark link as completed
        await _userInitiateCallbackRepository.MarkLinkCompletedAsync(transaction.TransactionId);

        await _userInitiateCallbackRepository.UpdateStepAsync(
           transaction.TransactionId,
           UserInitiatedStep.LinkCompleted,
           UserInitiatedStatus.Completed
        );

        _logger.LogInformation(
           "on-confirm response successful | TransactionId: {TransactionId} | LinkRefNumber: {LinkRefNumber}",
           transaction.TransactionId,
           transaction.LinkReferenceNumber
        );

        return new ApiResponse<object>(
            true,
            (int)response.StatusCode,
            "on-confirm response shared successfully",
            responseBody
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
                "ABDM User Flow Failed | Endpoint: {Endpoint} | RequestId: {RequestId} | Response: {Response}",
                endpoint,
                requestId,
                responseBody
            );

            return new ApiResponse<object>(
                false,
                (int)response.StatusCode,
                "ABDM request failed.",
                responseBody
            );
        }

        _logger.LogInformation(
            "ABDM User Flow Success | Endpoint: {Endpoint} | RequestId: {RequestId}",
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
    private HttpClient CreateAuthorizedClient(string accessToken, string? hipId = null)
    {
        var client = _httpClientFactory.CreateClient("AbdmGateway");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        if (!string.IsNullOrEmpty(hipId))
        {
            client.DefaultRequestHeaders.Add(AbdmConstants.HeaderXHipId, hipId);
        }
        return client;
    }
}