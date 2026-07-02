using System.Text.Json;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Helpers;
using WEBABDMM2API.Logging;
using WEBABDMM2API.Models.Entities;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Services.Implementations;

public sealed class UserInitiateCallbackService : IUserInitiateCallbackService
{
    private readonly ICallbackLogRepository _callbackLogRepository;
    private readonly IWorkflowTransactionRepository _workflowRepository;
    private readonly IUserInitiatedTransactionRepository _userInitiateCallbackRepository;    private readonly IUserInitiateService _userInitiateService;
    private readonly IAuthorizationService _authorizationService;
    private readonly IAppLogger _logger;

    public UserInitiateCallbackService(ICallbackLogRepository callbackLogRepository,IAppLogger logger,
        IWorkflowTransactionRepository workflowRepository, 
        IUserInitiatedTransactionRepository userInitiateCallbackRepository,
        IUserInitiateService userInitiateService,
        IAuthorizationService authorizationService
        )
    {
        _callbackLogRepository = callbackLogRepository;
        _logger = logger;
        _workflowRepository = workflowRepository;
        _userInitiateCallbackRepository = userInitiateCallbackRepository;
        _userInitiateService = userInitiateService;
        _authorizationService = authorizationService;
    }

    private async Task<string> GetAccessTokenAsync()
    {
        var tokenResponse = await _authorizationService.GetSessionTokenAsync();

        if (!tokenResponse.Success || tokenResponse.Data is null)
        {
            throw new Exception(tokenResponse.Message);
        }

        var token = JsonSerializer.Deserialize<SessionTokenResponse>(
            JsonSerializer.Serialize(tokenResponse.Data)
        );

        if (token is null || string.IsNullOrWhiteSpace(token.AccessToken))
        {
            throw new Exception("Failed to extract access token.");
        }

        return token.AccessToken;
    }

    // 5.3.4 
    public async Task<ApiResponse<object>> HandleDiscoveryCallbackAsync(DiscoveryCallbackResponse response)
    {
        _logger.LogInformation("Processing Discovery Callback | TransactionId: {TransactionId}", response.TransactionId);

        await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
        {
            RequestId = response.TransactionId,
            CallbackType = AbdmConstants.CallbackDiscovery,
            RequestBody = JsonSerializer.Serialize(response),
            TransactionId = response.TransactionId,
            ReceivedAtUtc = DateTime.UtcNow
        });

        await _userInitiateCallbackRepository.InsertTransactionAsync(
        new UserInitiatedTransactionEntity
        {
            TransactionId = response.TransactionId,
            RequestId = Guid.NewGuid().ToString(),
            PatientName = response.Patient.Name,
            AbhaAddress = response.Patient.Id,
            HipId = string.Empty,
            Gender = response.Patient.Gender,
            YearOfBirth = response.Patient.YearOfBirth,
            CurrentStep = Models.Enums.UserInitiatedStep.DiscoveryCompleted,
            Status = Models.Enums.UserInitiatedStatus.InProgress,
            ResponsePayload = JsonSerializer.Serialize(response),
            CreatedAtUtc = DateTime.UtcNow,
            UpdatedAtUtc = DateTime.UtcNow
        });

        // Fetch Record from LinkCareContext Table then have to call another api from here
        // that is /api/hiecm/user-initiated-linking/v3/patient/care-context/on-discover
        // and we have to pass care context details in that api so after that we succefully passed then 
        // we have to countinue here and return 200 else retunr bad request or 500 error

        var accessToken = await GetAccessTokenAsync();

        var res = await _userInitiateService.DiscoveryResponseAsync(accessToken, response.TransactionId);

        if (!res.Success)
        {
            _logger.LogError("Failed to process discovery callback | TransactionId: {TransactionId}", response.TransactionId);
            //throw new Exception($"Failed to process discovery callback: {res.Message}");
            return new ApiResponse<object>(false, 400, res.Message, res.Data);
        }

        _logger.LogInformation("Discovery callback processed successfully | TransactionId: {TransactionId}", response.TransactionId);
        return new ApiResponse<object>(true, 202, "Discovery callback processed successfully");
    }

    public async Task<ApiResponse<object>> HandleOnDiscoverCallbackAsync(OnDiscoverCallbackResponse response)
    {
        _logger.LogInformation(
            "Processing On-Discover Callback | TransactionId: {TransactionId} | RequestId: {RequestId}",
            response.TransactionId,
            response.Response?.RequestId                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                         
        );

        await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
        {
            RequestId = response.Response?.RequestId ?? response.TransactionId,
            CallbackType = AbdmConstants.CallbackOnDiscover,
            RequestBody = JsonSerializer.Serialize(response),
            TransactionId = response.TransactionId,
            ReceivedAtUtc = DateTime.UtcNow
        });

        // Check if error is present in the response
        if (response.Error is not null)
        {
            _logger.LogError(
                "On-Discover callback received with error | TransactionId: {TransactionId} | Code: {Code} | Message: {Message}",
                response.TransactionId,
                response.Error.Code,
                response.Error.Message
            );

            var errorMessage = $"{response.Error.Code}: {response.Error.Message}";

            await _userInitiateCallbackRepository.UpdateStepAsync(
                response.TransactionId,
                Models.Enums.UserInitiatedStep.Failed,
                Models.Enums.UserInitiatedStatus.Failed,
                errorMessage
            );

            return new ApiResponse<object>(false, 400, "On-Discover callback received with error", response.Error);
        }

        // Update transaction status
        await _userInitiateCallbackRepository.UpdateStepAsync(
            response.TransactionId,
            Models.Enums.UserInitiatedStep.DiscoveryCompleted,
            Models.Enums.UserInitiatedStatus.InProgress
        );

        _logger.LogInformation(
            "On-Discover callback processed successfully | TransactionId: {TransactionId} | PatientCount: {PatientCount}",
            response.TransactionId,
            response.Patient?.Count ?? 0
        );

        return new ApiResponse<object>(true, 202, "On-Discover callback processed successfully");
    }

    //public async Task HandlePatientVerificationCallbackAsync(PatientVerificationCallbackResponse response)
    //{
    //    _logger.LogInformation("Processing Patient Verification Callback | TransactionId: {TransactionId}", response.TransactionId);

    //    await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
    //    {
    //        RequestId = response.TransactionId,
    //        CallbackType = "PatientVerification",
    //        RequestBody = JsonSerializer.Serialize(response),
    //        TransactionId = response.TransactionId,
    //        ReceivedAtUtc = DateTime.UtcNow
    //    });

    //    // Add your business logic here
    //}

    public async Task<ApiResponse<object>> HandleLinkInitCallbackAsync(LinkInitCallbackResponse response)
    {
        _logger.LogInformation(
            "Processing Link Init Callback | TransactionId: {TransactionId} | AbhaAddress: {AbhaAddress}",
            response.TransactionId,
            response.AbhaAddress
        );

        await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
        {
            RequestId = response.TransactionId,
            CallbackType = AbdmConstants.CallbackLinkInit,
            RequestBody = JsonSerializer.Serialize(response),
            TransactionId = response.TransactionId,
            ReceivedAtUtc = DateTime.UtcNow
        });

        // Check if error is present in the response
        if (response.Error is not null)
        {
            _logger.LogError(
                "Link Init callback received with error | TransactionId: {TransactionId} | Code: {Code} | Message: {Message}",
                response.TransactionId,
                response.Error.Code,
                response.Error.Message
            );

            var errorMessage = $"{response.Error.Code}: {response.Error.Message}";

            await _userInitiateCallbackRepository.UpdateStepAsync(
                response.TransactionId,
                Models.Enums.UserInitiatedStep.Failed,
                Models.Enums.UserInitiatedStatus.Failed,
                errorMessage
            );

            return new ApiResponse<object>(false, 400, "Link Init callback received with error", response.Error);
        }

        // Update transaction status
        await _userInitiateCallbackRepository.UpdateStepAsync(
            response.TransactionId,
            Models.Enums.UserInitiatedStep.LinkInitRequested,
            Models.Enums.UserInitiatedStatus.InProgress
        );

        // Call on-init response API
        var accessToken = await GetAccessTokenAsync();

        var res = await _userInitiateService.LinkInitResponseAsync(accessToken, response.TransactionId);

        if (!res.Success)
        {
            _logger.LogError(
                "Failed to process link init callback | TransactionId: {TransactionId}",
                response.TransactionId
            );
            return new ApiResponse<object>(false, 400, res.Message, res.Data);
        }

        _logger.LogInformation(
            "Link Init callback processed successfully | TransactionId: {TransactionId}",
            response.TransactionId
        );

        return new ApiResponse<object>(true, 202, "Link Init callback processed successfully");
    }

    public async Task<ApiResponse<object>> HandleOnInitCallbackAsync(OnInitCallbackResponse response)
    {
        _logger.LogInformation(
            "Processing On-Init Callback | TransactionId: {TransactionId} | RequestId: {RequestId}",
            response.TransactionId,
            response.Response?.RequestId
        );

        await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
        {
            RequestId = response.Response?.RequestId ?? response.TransactionId,
            CallbackType = AbdmConstants.CallbackOnInit,
            RequestBody = JsonSerializer.Serialize(response),
            TransactionId = response.TransactionId,
            ReceivedAtUtc = DateTime.UtcNow
        });

        // Check if error is present in the response
        if (response.Error is not null)
        {
            _logger.LogError(
                "On-Init callback received with error | TransactionId: {TransactionId} | Code: {Code} | Message: {Message}",
                response.TransactionId,
                response.Error.Code,
                response.Error.Message
            );

            var errorMessage = $"{response.Error.Code}: {response.Error.Message}";

            await _userInitiateCallbackRepository.UpdateStepAsync(
                response.TransactionId,
                Models.Enums.UserInitiatedStep.Failed,
                Models.Enums.UserInitiatedStatus.Failed,
                errorMessage
            );

            return new ApiResponse<object>(false, 400, "On-Init callback received with error", response.Error);
        }

        // Update transaction status
        await _userInitiateCallbackRepository.UpdateStepAsync(
            response.TransactionId,
            Models.Enums.UserInitiatedStep.LinkInitCompleted,
            Models.Enums.UserInitiatedStatus.InProgress
        );

        // Store link reference number and authentication type for confirm step
        if (response.Link is not null)
        {
            await _userInitiateCallbackRepository.SetLinkReferenceAsync(
                response.TransactionId,
                response.Link.ReferenceNumber,
                response.Link.AuthenticationType
            );
        }

        // Call link confirm API
        var accessToken = await GetAccessTokenAsync();

        var res = await _userInitiateService.PatientHealthRecordConfirmAsync(accessToken, response.TransactionId);

        if (!res.Success)
        {
            _logger.LogError(
                "Failed to process on-init callback | TransactionId: {TransactionId}",
                response.TransactionId
            );
            return new ApiResponse<object>(false, 400, res.Message, res.Data);
        }

        _logger.LogInformation(
            "On-Init callback processed successfully | TransactionId: {TransactionId} | ReferenceNumber: {ReferenceNumber}",
            response.TransactionId,
            response.Link?.ReferenceNumber
        );

        return new ApiResponse<object>(true, 202, "On-Init callback processed successfully");
    }

    // 5.3.10 HIE-CM callback for health record confirmation
    public async Task<ApiResponse<object>> HandleLinkConfirmCallbackAsync(LinkConfirmCallbackResponse response)
    {
        _logger.LogInformation(
            "Processing Link Confirm Callback | LinkRefNumber: {LinkRefNumber}",
            response.Confirmation?.LinkRefNumber
        );

        await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
        {
            RequestId = response.Confirmation?.LinkRefNumber ?? response.RequestId,
            CallbackType = AbdmConstants.CallbackLinkConfirm,
            RequestBody = JsonSerializer.Serialize(response),
            TransactionId = response.TransactionId,
            ReceivedAtUtc = DateTime.UtcNow
        });

        // Check if error is present in the response
        if (response.Error is not null)
        {
            _logger.LogError(
                "Link Confirm callback received with error | LinkRefNumber: {LinkRefNumber} | Code: {Code} | Message: {Message}",
                response.Confirmation?.LinkRefNumber,
                response.Error.Code,
                response.Error.Message
            );

            return new ApiResponse<object>(false, 400, "Link Confirm callback received with error", response.Error);
        }

        // Validate confirmation details
        if (response.Confirmation is null || string.IsNullOrEmpty(response.Confirmation.LinkRefNumber))
        {
            _logger.LogWarning("Link Confirm callback received without confirmation details");

            return new ApiResponse<object>(
                false,
                400,
                "Invalid confirmation details"
            );
        }

        // Find transaction by LinkReferenceNumber and update status
        // TODO: Add method to find by LinkReferenceNumber if needed
        // For now, we use the TransactionId if available

        if (!string.IsNullOrEmpty(response.TransactionId))
        {
            await _userInitiateCallbackRepository.UpdateStepAsync(
                response.TransactionId,
                Models.Enums.UserInitiatedStep.LinkConfirmRequested,
                Models.Enums.UserInitiatedStatus.InProgress
            );

            // Call on-confirm response API
            var accessToken = await GetAccessTokenAsync();

            var res = await _userInitiateService.LinkConfirmResponseAsync(accessToken, response.TransactionId);

            if (!res.Success)
            {
                _logger.LogError(
                    "Failed to process link confirm callback | TransactionId: {TransactionId}",
                    response.TransactionId
                );
                return new ApiResponse<object>(false, 400, res.Message, res.Data);
            }
        }

        _logger.LogInformation(
            "Link Confirm callback processed successfully | LinkRefNumber: {LinkRefNumber} | Token: {Token}",
            response.Confirmation.LinkRefNumber,
            response.Confirmation.Token
        );

        return new ApiResponse<object>(true, 202, "Link Confirm callback processed successfully");
    }

    // 5.3.12 HIE-CM response on health record on-confirm
    public async Task<ApiResponse<object>> HandleOnConfirmCallbackAsync(OnConfirmCallbackResponse response)
    {
        _logger.LogInformation(
            "Processing On-Confirm Callback | RequestId: {RequestId} | TransactionId: {TransactionId}",
            response.Response?.RequestId,
            response.TransactionId
        );

        await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
        {
            RequestId = response.Response?.RequestId ?? response.TransactionId,
            CallbackType = AbdmConstants.CallbackOnConfirm,
            RequestBody = JsonSerializer.Serialize(response),
            TransactionId = response.TransactionId,
            ReceivedAtUtc = DateTime.UtcNow
        });

        // Check if error is present in the response
        if (response.Error is not null)
        {
            _logger.LogError(
                "On-Confirm callback received with error | RequestId: {RequestId} | Code: {Code} | Message: {Message}",
                response.Response?.RequestId,
                response.Error.Code,
                response.Error.Message
            );

            var errorMessage = $"{response.Error.Code}: {response.Error.Message}";

            if (!string.IsNullOrEmpty(response.TransactionId))
            {
                await _userInitiateCallbackRepository.UpdateStepAsync(
                    response.TransactionId,
                    Models.Enums.UserInitiatedStep.Failed,
                    Models.Enums.UserInitiatedStatus.Failed,
                    errorMessage
                );
            }

            return new ApiResponse<object>(false, 400, "On-Confirm callback received with error", response.Error);
        }

        // Validate patient data
        if (response.Patient is null || response.Patient.Count == 0)
        {
            _logger.LogWarning("On-Confirm callback received without patient data");

            return new ApiResponse<object>(
                false,
                400,
                "Invalid patient data"
            );
        }

        // Update transaction status to completed
        if (!string.IsNullOrEmpty(response.TransactionId))
        {
            await _userInitiateCallbackRepository.MarkLinkCompletedAsync(response.TransactionId);

            await _userInitiateCallbackRepository.UpdateStepAsync(
                response.TransactionId,
                Models.Enums.UserInitiatedStep.LinkCompleted,
                Models.Enums.UserInitiatedStatus.Completed
            );
        }

        var patientCount = response.Patient.Count;
        var careContextCount = response.Patient.Sum(p => p.CareContexts?.Count ?? 0);

        _logger.LogInformation(
            "On-Confirm callback processed successfully | RequestId: {RequestId} | PatientCount: {PatientCount} | CareContextCount: {CareContextCount}",
            response.Response?.RequestId,
            patientCount,
            careContextCount
        );

        return new ApiResponse<object>(true, 202, "On-Confirm callback processed successfully");
    }
}