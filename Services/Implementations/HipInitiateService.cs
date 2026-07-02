using Microsoft.AspNetCore.Mvc.Formatters;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Helpers;
using WEBABDMM2API.Logging;
using WEBABDMM2API.Models.Configuration;
using WEBABDMM2API.Models.Entities;
using WEBABDMM2API.Models.Enums;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Services.Implementations;

/// <summary>
/// Implements HIP-initiated ABDM operations.
/// Calls ABDM Gateway APIs for link tokens, care context linking, and notifications.
/// </summary>
public sealed class HipInitiateService : IHipInitiateService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AbdmGatewaySettings _settings;
    private readonly IAppLogger _logger;
    private readonly IWorkflowTransactionRepository _workflowRepository;

    private static readonly JsonSerializerOptions s_jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public HipInitiateService(
        IHttpClientFactory httpClientFactory,
        IOptions<AbdmGatewaySettings> settings,
        IWorkflowTransactionRepository workflowRepository,
        IAppLogger logger)
    {
        _httpClientFactory = httpClientFactory;
        _settings = settings.Value;
        _logger = logger;
        _workflowRepository = workflowRepository;
    }

    public async Task<ApiResponse<object>> RequestLinkTokenGenerationAsync(
    LinkTokenGenerationRequest linkTokenGenerationRequest,
    string accessToken)
    {
        var requestId = Guid.NewGuid().ToString();

        // Generate transaction ID at the start to ensure it's
        // available for workflow tracking even if ABDM call fails
        var transactionId = Guid.NewGuid().ToString();

        var request = new LinkTokenGenerationRequest
        {
            abhaAddress = linkTokenGenerationRequest.abhaAddress,
            abhaNumber = linkTokenGenerationRequest.abhaNumber,
            name = linkTokenGenerationRequest.name,
            gender = linkTokenGenerationRequest.gender,
            yearOfBirth = linkTokenGenerationRequest.yearOfBirth
        };

        // STEP 1: Save workflow FIRST
        await _workflowRepository.InsertTransactionAsync(new WorkflowTransactionEntity
        {
             TransactionId = transactionId,
             LinkRequestId = requestId,
             AbhaAddress = request.abhaAddress,
             HipId = _settings.XHipId,
             Status = WorkflowStatus.InProgress,
             CurrentStep = WorkflowStep.LinkTokenRequested,
             CreatedAtUtc = DateTime.UtcNow,
        });

        var client = CreateAuthorizedClient(
            accessToken,
            _settings.XHipId
        );

        var json = JsonSerializer.Serialize(request, s_jsonOptions);

        var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json"
        );

        _logger.LogAbdmRequest(
            _settings.Endpoints.LinkTokenGeneration,
            requestId,
            request.abhaAddress
        );

        var response = await client.PostAsync(
            _settings.Endpoints.LinkTokenGeneration,
            content
        );

        var responseBody = await response.Content.ReadAsStringAsync();

        // STEP 2: If ABDM fails → update workflow
        if (!response.IsSuccessStatusCode)
        {
            await _workflowRepository.UpdateStepAsync(
                transactionId,
                WorkflowStep.Failed,
                WorkflowStatus.Failed,
                responseBody
            );

            _logger.LogError(
                "ABDM Link Token Generation Failed | RequestId: {RequestId} | Response: {Response}",
                requestId,
                responseBody
            );

            return new ApiResponse<object>(
                false,
                (int)response.StatusCode,
                "Link token generation failed.",
                responseBody
            );
        }

        _logger.LogInformation(
            "Link token generation requested successfully for ABHA: {AbhaAddress} | RequestId: {RequestId}",
            request.abhaAddress,
            requestId
        );

        return new ApiResponse<object>(
            true,
            (int)response.StatusCode,
            "Link token generation initiated successfully.",
            new
            {
                RequestId = requestId,
                TransactionId = transactionId,
                AbdmResponse = responseBody
            }
        );
    }

    public async Task<ApiResponse<object>> LinkCareContextAsync(
      LinkCareContextReq request,
      string accessToken)
    {
        string requestId = Guid.NewGuid().ToString();

        var client = CreateAuthorizedClient(
            accessToken,
            _settings.XHipId
        );

        var json = JsonSerializer.Serialize(
            request,
            s_jsonOptions
        );

        var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json"
        );

        // STEP 1: Find existing linked workflow
        var transaction = await _workflowRepository.GetLatestActiveByAbhaAddressAsync(request.AbhaAddress);

        if (transaction is null)
        {
            _logger.LogWarning(
                "No active workflow found for ABHA: {AbhaAddress}",
                request.AbhaAddress
            );

            return new ApiResponse<object>(
                false,
                StatusCodes.Status404NotFound,
                "No linked workflow found for patient."
            );
        }

        await _workflowRepository.UpdateStepAsync(
            transaction.TransactionId,
            WorkflowStep.CareContextLinkRequested,
            WorkflowStatus.InProgress
        );

        // Updating request payload in workflow for better traceability and debugging
        await _workflowRepository.SetRequestPayloadCareContextAsync(
            transaction.TransactionId,
            JsonSerializer.Serialize(request)
        );

        _logger.LogAbdmRequest(
            _settings.Endpoints.LinkCareContext,
            requestId,
            request.AbhaAddress
        );

        content.Headers.Add("X-LINK-TOKEN", transaction.LinkToken);

        var response = await client.PostAsync(
            _settings.Endpoints.LinkCareContext,
            content
        );

        var responseBody = await response.Content.ReadAsStringAsync();

        // Failure case
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "Link Care Context Failed | RequestId: {RequestId} | Response: {Response}",
                requestId,
                responseBody
            );

            return new ApiResponse<object>(
                false,
                (int)response.StatusCode,
                "Care context linking failed.",
                responseBody
            );
        }

        _logger.LogInformation(
            "Care context link requested successfully | RequestId: {RequestId} | ABHA: {AbhaAddress}",
            requestId,
            request.AbhaAddress
        );

        return new ApiResponse<object>(
            true,
            (int)response.StatusCode,
            "Care context linking initiated successfully.",
            responseBody
        );
    }

    public async Task<ApiResponse<object>> GetAllPatientLinksAsync(
    GetAllPatientLinksRequest request,
    string accessToken)
    {
        var client = CreateAuthorizedClient(accessToken);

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
            _settings.Endpoints.GetAllPatientLinks,
            request.RequestId
        );

        var response = await client.PostAsync(
            _settings.Endpoints.GetAllPatientLinks,
            content
        );

        var responseBody = await response.Content.ReadAsStringAsync();

        // Failure response
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogError(
                "Get Patient Links Failed | RequestId: {RequestId} | Response: {Response}",
                request.RequestId,
                responseBody
            );

            return new ApiResponse<object>(
                false,
                (int)response.StatusCode,
                "Failed to fetch patient links.",
                responseBody
            );
        }

        _logger.LogInformation(
            "Patient links fetched successfully | RequestId: {RequestId}",
            request.RequestId
        );

        return new ApiResponse<object>(
            true,
            (int)response.StatusCode,
            "Patient links fetched successfully.",
            responseBody
        );
    }

    public async Task<ApiResponse<object>> NotifyCareContextUpdateAsync(
     NotifyCareContextRequest request,
     string accessToken)
    {
        var requestId = Guid.NewGuid().ToString();

        // STEP 1: Find existing linked workflow
        var transaction =
            await _workflowRepository
                .GetLatestActiveByAbhaAddressAsync(
                    request.Notification.Patient.Id
                );

        if (transaction is null)
        {
            _logger.LogWarning(
                "No active workflow found for ABHA: {AbhaAddress}",
                request.Notification.Patient.Id
            );

            return new ApiResponse<object>(
                false,
                StatusCodes.Status404NotFound,
                "No linked workflow found for patient."
            );
        }

        // STEP 2: Validate link token
        if (string.IsNullOrWhiteSpace(transaction.LinkToken))
        {
            _logger.LogWarning(
                "Link token missing for TransactionId: {TransactionId}",
                transaction.TransactionId
            );

            return new ApiResponse<object>(
                false,
                StatusCodes.Status400BadRequest,
                "Link token not found. Please generate token again."
            );
        }

        // STEP 3: Update workflow step
        await _workflowRepository.UpdateStepAsync(
            transaction.TransactionId,
            WorkflowStep.NotifyCareContextRequested,
            WorkflowStatus.InProgress
        );

        var client = CreateAuthorizedClient(
            accessToken,
            request.Notification.Hip.Id
        );

        var json = JsonSerializer.Serialize(
            request,
            s_jsonOptions
        );

        var content = new StringContent(
            json,
            Encoding.UTF8,
            "application/json"
        );

        // STEP 4: Add X-LINK-TOKEN header
        //content.Headers.Add(
        //    "X-LINK-TOKEN",
        //    transaction.LinkToken
        //);

        _logger.LogAbdmRequest(
            _settings.Endpoints.NotifyCareContextUpdate,
            requestId,
            request.Notification.Patient.Id
        );

        // STEP 5: Call ABDM API
        var response = await client.PostAsync(
            _settings.Endpoints.NotifyCareContextUpdate,
            content
        );

        var responseBody =
            await response.Content.ReadAsStringAsync();

        // STEP 6: Handle failure
        if (!response.IsSuccessStatusCode)
        {
            await _workflowRepository.UpdateStepAsync(
                transaction.TransactionId,
                WorkflowStep.Failed,
                WorkflowStatus.Failed,
                responseBody
            );

            _logger.LogError(
                "Notify Care Context Failed | TransactionId: {TransactionId} | RequestId: {RequestId} | Response: {Response}",
                transaction.TransactionId,
                requestId,
                responseBody
            );

            return new ApiResponse<object>(
                false,
                (int)response.StatusCode,
                "Failed to notify care context update.",
                responseBody
            );
        }

        // STEP 7: Save notify request id
        await _workflowRepository.SetNotifyRequestIdAsync(
            transaction.TransactionId,
            requestId
        );

        _logger.LogInformation(
            "Notify care context update sent successfully | TransactionId: {TransactionId} | RequestId: {RequestId}",
            transaction.TransactionId,
            requestId
        );

        return new ApiResponse<object>(
            true,
            (int)response.StatusCode,
            "Care context update notification sent successfully.",
            new
            {
                RequestId = requestId,
                TransactionId = transaction.TransactionId,
                AbdmResponse = responseBody
            }
        );
    }

    public async Task<ApiResponse<object>> SendSmsNotificationAsync(
     SmsNotificationRequest request,
     string accessToken)
    {

        // STEP 1: Find existing workflow
        var transaction =
            await _workflowRepository
                .GetLatestActiveByAbhaAddressAsync(
                    request.AbhaAddress
                );

        if (transaction is null)
        {
            return new ApiResponse<object>(
                false,
                StatusCodes.Status404NotFound,
                "No active workflow found."
            );
        }

        // STEP 3: Update workflow
        await _workflowRepository.UpdateStepAsync(
            transaction.TransactionId,
            WorkflowStep.SmsNotificationRequested,
            WorkflowStatus.InProgress
        );

        var client = CreateAuthorizedClient(
            accessToken,
            _settings.XHipId
        );

        request.Timestamp = DateTimeOffset.UtcNow.ToString("o");

        request.RequestId = Guid.NewGuid().ToString();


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
            _settings.Endpoints.SmsNotification,
            request.RequestId,
            request.Notification.PhoneNo
        );

        var response = await client.PostAsync(
            _settings.Endpoints.SmsNotification,
            content
        );

        var responseBody = await response.Content.ReadAsStringAsync();

        // Failure case
        if (!response.IsSuccessStatusCode)
        {
            await _workflowRepository.UpdateStepAsync(
                transaction.TransactionId,
                WorkflowStep.Failed,
                WorkflowStatus.Failed,
                responseBody
            );

            _logger.LogError(
                "SMS Notification Failed | TransactionId: {TransactionId} | RequestId: {RequestId} | Response: {Response}",
                transaction.TransactionId,
                request.RequestId,
                responseBody
            );

            return new ApiResponse<object>(
                false,
                (int)response.StatusCode,
                "SMS notification failed.",
                responseBody
            );
        }

        // Save SMS request id
        await _workflowRepository.SetSmsRequestIdAsync(
            transaction.TransactionId,
            request.RequestId
        );

        _logger.LogInformation(
            "SMS notification sent successfully | RequestId: {RequestId} | ABHA: {AbhaAddress}",
            request.RequestId,
            request.Notification.PhoneNo
        );

        return new ApiResponse<object>(
            true,
            (int)response.StatusCode,
            "SMS notification sent successfully.",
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
