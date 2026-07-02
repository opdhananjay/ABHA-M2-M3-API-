using System.Text.Json;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Helpers;
using WEBABDMM2API.Logging;
using WEBABDMM2API.Models.Entities;
using WEBABDMM2API.Models.Enums;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Services.Implementations;

/// <summary>
/// Orchestrates the LinkAndShareDocument workflow using a state machine pattern.
/// 
/// Flow:
/// 1. Check DB for existing valid link token for the ABHA address
/// 2. If no token → call ABDM Link Token Generation API (async callback)
/// 3. On link token callback → store token, proceed to Link Care Context
/// 4. On care context callback → store reference, call Notify + SMS simultaneously
/// 5. On notify/SMS callbacks → mark workflow complete
/// 
/// Each ABDM response arrives asynchronously via callback endpoints.
/// </summary>
public sealed class LinkAndShareDocumentService : ILinkAndShareDocumentService
{
    private readonly IAuthorizationService _authorizationService;
    private readonly IHipInitiateService _hipInitiateService;
    private readonly IWorkflowTransactionRepository _workflowRepository;
    private readonly ICallbackLogRepository _callbackLogRepository;
    private readonly IAppLogger _logger;
    private readonly ILinkedCareContextRepository _linkedCareContextRepository;

    public LinkAndShareDocumentService(
        IAuthorizationService authorizationService,
        IHipInitiateService hipInitiateService,
        IWorkflowTransactionRepository workflowRepository,
        ICallbackLogRepository callbackLogRepository,
        IAppLogger logger,
        ILinkedCareContextRepository linkedCareContextRepository)
    {
        _authorizationService = authorizationService;
        _hipInitiateService = hipInitiateService;
        _workflowRepository = workflowRepository;
        _callbackLogRepository = callbackLogRepository;
        _logger = logger;
        _linkedCareContextRepository = linkedCareContextRepository;
    }

    //public async Task<ApiResponse<string>> InitiateWorkflowAsync(LinkAndShareDocumentRequest request)
    //{
    //    var transactionId = Guid.NewGuid().ToString("N");
    //    var sanitizedAbha = InputSanitizer.SanitizeAbhaAddress(request.AbhaAddress);

    //    _logger.LogWorkflowStep(transactionId, nameof(WorkflowStep.Initiated), "Starting");

    //    // Create workflow transaction record
    //    var transaction = new WorkflowTransactionEntity
    //    {
    //        TransactionId = transactionId,
    //        AbhaAddress = sanitizedAbha,
    //        HipId = request.HipId,
    //        PatientReference = request.PatientReference,
    //        CareContextReference = request.CareContextReference,
    //        CareContextDisplay = request.CareContextDisplay,
    //        CurrentStep = WorkflowStep.Initiated,
    //        Status = WorkflowStatus.InProgress,
    //        CreatedAtUtc = DateTime.UtcNow,
    //        UpdatedAtUtc = DateTime.UtcNow
    //    };

    //    await _workflowRepository.InsertTransactionAsync(transaction);

    //    // Step 1: Check for existing valid link token
    //    var existingToken = await _linkTokenRepository.GetActiveLinkTokenAsync(sanitizedAbha, request.HipId);

    //    if (existingToken is not null)
    //    {
    //        _logger.LogInformation(
    //            "Active link token found for ABHA: {AbhaAddress}. Skipping token generation.",
    //            sanitizedAbha);

    //        // Store token in workflow and proceed directly to care context linking
    //        await _workflowRepository.SetLinkTokenAsync(transactionId, existingToken.LinkToken);
    //        await _workflowRepository.UpdateStepAsync(transactionId, WorkflowStep.LinkTokenReceived, WorkflowStatus.InProgress);

    //        // Proceed to link care context
    //        await ProceedToLinkCareContextAsync(transactionId, existingToken.LinkToken, request);
    //    }
    //    else
    //    {
    //        _logger.LogInformation(
    //            "No active link token for ABHA: {AbhaAddress}. Requesting new token from ABDM.",
    //            sanitizedAbha);

    //        // Step 2: Request link token from ABDM (response comes via callback)
    //        var accessToken = await _authorizationService.GetAccessTokenForAbdmCallAsync();
    //        var linkRequestId = await _hipInitiateService.RequestLinkTokenGenerationAsync(
    //            sanitizedAbha, request.HipId, accessToken);

    //        await _workflowRepository.SetLinkRequestIdAsync(transactionId, linkRequestId);
    //        await _workflowRepository.UpdateStepAsync(transactionId, WorkflowStep.LinkTokenRequested, WorkflowStatus.InProgress);

    //        _logger.LogWorkflowStep(transactionId, nameof(WorkflowStep.LinkTokenRequested), "Awaiting ABDM callback");
    //    }

    //    return ApiResponse<string>.SuccessResponse(
    //        transactionId,
    //        "Workflow initiated. Use transaction ID to track progress.");
    //}

    public async Task ProcessLinkTokenCallbackAsync(
    LinkTokenCallbackResponse response)
    {
        _logger.LogAbdmCallback(
            AbdmConstants.CallbackLinkToken,
            response.Response.RequestId,
            response.Error is null
        );

        // Save callback log
        await _callbackLogRepository.InsertCallbackLogAsync(
            new CallbackLogEntity
            {
                RequestId = response.Response.RequestId,
                CallbackType = AbdmConstants.CallbackLinkToken,
                RequestBody = JsonSerializer.Serialize(response),
                ReceivedAtUtc = DateTime.UtcNow
            });

        WorkflowTransactionEntity? transaction = null;

        // ERROR CALLBACK
        if (response.Error is not null)
        {
            // Try by requestId first
            transaction =
                await _workflowRepository
                    .GetByRequestIdAsync(
                        response.Response.RequestId
                    );

            // Fallback by ABHA if available
            if (transaction is null &&
                !string.IsNullOrWhiteSpace(response.AbhaAddress))
            {
                transaction =
                    await _workflowRepository
                        .GetLatestActiveByAbhaAddressAsync(
                            response.AbhaAddress
                        );
            }

            if (transaction is null)
            {
                _logger.LogWarning(
                    "No workflow transaction found for error callback. RequestId: {RequestId}",
                    response.Response.RequestId
                );

                return;
            }

            var errorMessage =
                $"{response.Error.Code} {response.Error.Message}";

            await _workflowRepository.UpdateStepAsync(
                transaction.TransactionId,
                WorkflowStep.Failed,
                WorkflowStatus.Failed,
                errorMessage
            );

            _logger.LogError(
                "ABDM Link Token Failed | TransactionId: {TransactionId} | Error: {Error}",
                transaction.TransactionId,
                errorMessage
            );

            return;
        }

        // SUCCESS CALLBACK
        transaction =
            await _workflowRepository
                .GetLatestActiveByAbhaAddressAsync(
                    response.AbhaAddress
                );

        if (transaction is null)
        {
            _logger.LogWarning(
                "No workflow transaction found for ABHA: {AbhaAddress}",
                response.AbhaAddress
            );

            return;
        }

        // VALIDATE TOKEN
        if (string.IsNullOrWhiteSpace(response.LinkToken))
        {
            await _workflowRepository.UpdateStepAsync(
                transaction.TransactionId,
                WorkflowStep.Failed,
                WorkflowStatus.Failed,
                "Link token missing in callback."
            );

            return;
        }

        // STORE TOKEN
        await _workflowRepository.SetLinkTokenAsync(
            transaction.TransactionId,
            response.LinkToken
        );

        // UPDATE STEP
        await _workflowRepository.UpdateStepAsync(
            transaction.TransactionId,
            WorkflowStep.LinkTokenReceived,
            WorkflowStatus.InProgress
        );

        _logger.LogInformation(
            "Link token stored successfully | TransactionId: {TransactionId}",
            transaction.TransactionId
        );
    }

    public async Task ProcessCareContextCallbackAsync(CareContextCallbackResponse response)
    {
        _logger.LogAbdmCallback(
            AbdmConstants.CallbackCareContextLink,
            response.Response.RequestId,
            response.Error is null
        );

        // STEP 1: Save callback log
        await _callbackLogRepository.InsertCallbackLogAsync(
            new CallbackLogEntity
            {
                RequestId = response.Response.RequestId,
                CallbackType = AbdmConstants.CallbackCareContextLink,
                RequestBody = JsonSerializer.Serialize(response),
                ReceivedAtUtc = DateTime.UtcNow
            });

        // STEP 2: Find workflow transaction
        var transaction = await _workflowRepository.GetByRequestIdAsync(
            response.Response.RequestId
        );

        // Fallback by ABHA
        if (transaction is null &&
            !string.IsNullOrWhiteSpace(response.AbhaAddress))
        {
            transaction = await _workflowRepository.GetLatestActiveByAbhaAddressAsync(
                response.AbhaAddress
            );
        }

        // No transaction found
        if (transaction is null)
        {
            _logger.LogWarning(
                "No workflow transaction found for care context callback | RequestId: {RequestId} | AbhaAddress: {AbhaAddress}",
                response.Response.RequestId,
                response.AbhaAddress
            );
            return;
        }

        // STEP 3: Handle error callback
        if (response.Error is not null)
        {
            var errorMessage = $"{response.Error.Code} {response.Error.Message}";

            await _workflowRepository.UpdateStepAsync(
                transaction.TransactionId,
                WorkflowStep.Failed,
                WorkflowStatus.Failed,
                errorMessage
            );

            _logger.LogError(
                "Care context linking failed | TransactionId: {TransactionId} | RequestId: {RequestId} | Error: {Error}",
                transaction.TransactionId,
                response.Response.RequestId,
                errorMessage
            );

            return;
        }

        // STEP 4: Validate status
        if (string.IsNullOrWhiteSpace(response.Status))
        {
            await _workflowRepository.UpdateStepAsync(
                transaction.TransactionId,
                WorkflowStep.Failed,
                WorkflowStatus.Failed,
                "Care context callback status missing."
            );
            return;
        }

        _logger.LogInformation(
            "Care context status updated to SUCCESS | TransactionId: {TransactionId} | RequestId: {RequestId}",
            transaction.TransactionId,
            response.Response.RequestId
        );

        // STEP 6: Insert into LinkedCareContexts master table (ONE ROW with JSON arrays)
        try
        {
            var requestPayload = transaction.RequestPayloadCareContext;

            if (string.IsNullOrWhiteSpace(requestPayload))
            {
                _logger.LogWarning(
                    "RequestPayloadCareContext is null or empty | TransactionId: {TransactionId}",
                    transaction.TransactionId
                );
            }
            else
            {
                try
                {
                    var careContextRequest = JsonSerializer.Deserialize<LinkCareContextReq>(requestPayload);

                    if (careContextRequest?.Patient is null || careContextRequest.Patient.Count == 0)
                    {
                        _logger.LogWarning(
                            "No patients in LinkCareContextReq payload | TransactionId: {TransactionId}",
                            transaction.TransactionId
                        );
                    }
                    else
                    {
                        // Count total care contexts across all patients
                        int totalCareContexts = careContextRequest.Patient
                            .Where(p => p.CareContexts != null)
                            .Sum(p => p.CareContexts.Count);

                        // Serialize patients array to JSON for storage
                        var patientsJson = JsonSerializer.Serialize(careContextRequest.Patient);

                        var linkedContextEntity = new LinkedCareContextEntity
                        {
                            // ABHA Identity
                            AbhaAddress = careContextRequest.AbhaAddress ?? transaction.AbhaAddress,
                            AbhaNumber = careContextRequest.AbhaNumber,

                            // HIP
                            HipId = transaction.HipId,

                            // Patients & Care Contexts as JSON array
                            PatientsJson = patientsJson,
                            PatientCount = careContextRequest.Patient.Count,
                            CareContextCount = totalCareContexts,

                            // ABDM Tracking
                            LinkRequestId = response.Response.RequestId,
                            LinkReferenceNumber = null,

                            // Status
                            IsLinked = true,

                            // Audit - store complete raw payload
                            RawPayload = requestPayload,

                            // Timestamps
                            LinkedAtUtc = DateTime.UtcNow,
                            CreatedAtUtc = DateTime.UtcNow
                        };

                        await _linkedCareContextRepository.InsertAsync(linkedContextEntity);

                        _logger.LogInformation(
                            "Linked Care Context inserted | TransactionId: {TransactionId} | ABHA: {AbhaAddress} | PatientCount: {PatientCount} | CareContextCount: {CareContextCount}",
                            transaction.TransactionId,
                            linkedContextEntity.AbhaAddress,
                            linkedContextEntity.PatientCount,
                            linkedContextEntity.CareContextCount
                        );
                    }
                }
                catch (JsonException parseEx)
                {
                    _logger.LogWarning(
                        "Failed to parse RequestPayloadCareContext JSON | TransactionId: {TransactionId} | Error: {Error}",
                        transaction.TransactionId,
                        parseEx.Message
                    );
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(
                "Error inserting Linked Care Context | TransactionId: {TransactionId} | Error: {Error}",
                transaction.TransactionId,
                ex.Message
            );
            // Don't throw - allow workflow to continue even if master table insert fails
        }

        // STEP 7: Update workflow with request ID for future lookups
        await _workflowRepository.SetCareContextRequestIdAsync(
            transaction.TransactionId,
            response.Response.RequestId
        );

        // STEP 8: Update workflow step
        await _workflowRepository.UpdateStepAsync(
            transaction.TransactionId,
            WorkflowStep.CareContextLinked,
            WorkflowStatus.InProgress
        );

        _logger.LogWorkflowStep(
            transaction.TransactionId,
            nameof(WorkflowStep.CareContextLinked),
            response.Status
        );

        _logger.LogInformation(
            "Care context callback processed successfully | TransactionId: {TransactionId}",
            transaction.TransactionId
        );
    }

    public async Task ProcessNotifyCareContextCallbackAsync(
    NotifyCareContextCallbackResponse response)
    {

        JsonSerializer.Serialize(response);

        _logger.LogAbdmCallback(
            AbdmConstants.CallbackNotifyCareContext,
            response.Response.RequestId,
            response.Error is null
        );

        // Save callback log
        await _callbackLogRepository.InsertCallbackLogAsync(
            new CallbackLogEntity
            {
                RequestId = response.Response.RequestId,
                CallbackType = AbdmConstants.CallbackNotifyCareContext,
                RequestBody = JsonSerializer.Serialize(response),
                ReceivedAtUtc = DateTime.UtcNow
            });

        WorkflowTransactionEntity? transaction = null;

        // STEP 1: Try finding workflow using request id
        //transaction = await _workflowRepository.GetByRequestIdAsync(
        //        response.Response.RequestId
        //    );

        // STEP 2: Fallback using ABHA  // BECAUSE ABHA ADDRESS IS NOT IN RESPONSE 
        //if (transaction is null &&
        //    !string.IsNullOrWhiteSpace(response.AbhaAddress))
        //{
        //    transaction =
        //        await _workflowRepository
        //            .GetLatestActiveByAbhaAddressAsync(
        //                response.AbhaAddress
        //            );
        //}

        // STEP 3: FIND LAST TOKEN GENERATION TRANSACTION - 

        if(transaction is null)
        {
            transaction = await _workflowRepository.GetLatestTransactionWithinSecondsAsync();
        }

        // STEP 3: Validate workflow
        if (transaction is null)
        {
            _logger.LogWarning(
                "No workflow transaction found for notify callback | RequestId: {RequestId}",
                response.Response.RequestId
            );

            return;
        }

        // STEP 4: Handle ABDM error callback
        if (response.Error is not null)
        {
            var errorMessage =
                $"{response.Error.Code} {response.Error.Message}";

            await _workflowRepository.UpdateStepAsync(
                transaction.TransactionId,
                WorkflowStep.Failed,
                WorkflowStatus.Failed,
                errorMessage
            );

            _logger.LogError(
                "Notify Care Context Failed | TransactionId: {TransactionId} | Error: {Error}",
                transaction.TransactionId,
                errorMessage
            );

            return;
        }

        // STEP 5: Success flow
        await _workflowRepository.UpdateStepAsync(
            transaction.TransactionId,
            WorkflowStep.NotifyCareContextConfirmed,
            WorkflowStatus.InProgress
        );

        _logger.LogWorkflowStep(
            transaction.TransactionId,
            nameof(WorkflowStep.NotifyCareContextConfirmed),
            "Notify care context confirmed successfully"
        );

        _logger.LogInformation(
            "Notify care context callback processed successfully | TransactionId: {TransactionId}",
            transaction.TransactionId
        );

        // OPTIONAL FUTURE:
        // await TryCompleteWorkflowAsync(transaction.TransactionId);
    }

    public async Task ProcessSmsNotificationCallbackAsync(
    SmsNotificationCallbackResponse response)
    {
        _logger.LogAbdmCallback(
            AbdmConstants.CallbackSmsNotification,
            response.Response.RequestId,
            response.Error is null
        );

        // Save callback log
        await _callbackLogRepository.InsertCallbackLogAsync(
            new CallbackLogEntity
            {
                RequestId = response.Response.RequestId,
                CallbackType = AbdmConstants.CallbackSmsNotification,
                RequestBody = JsonSerializer.Serialize(response),
                ReceivedAtUtc = DateTime.UtcNow
            });

        WorkflowTransactionEntity? transaction = null;

        // STEP 1: Try finding workflow using request id
        transaction =
            await _workflowRepository.GetByRequestIdAsync(
                response.Response.RequestId
            );

        // STEP 2: Fallback using phone number / ABHA if available
        //if (transaction is null &&
        //    !string.IsNullOrWhiteSpace(response.PhoneNumber))
        //{
        //    transaction =
        //        await _workflowRepository
        //            .GetLatestActiveByPhoneNumberAsync(
        //                response.PhoneNumber
        //            );
        //}

        // STEP 3: Validate workflow
        if (transaction is null)
        {
            _logger.LogWarning(
                "No workflow transaction found for SMS callback | RequestId: {RequestId}",
                response.Response.RequestId
            );

            return;
        }

        // STEP 4: Handle ABDM error callback
        if (response.Error is not null)
        {
            var errorMessage =
                $"{response.Error.Code} {response.Error.Message}";

            await _workflowRepository.UpdateStepAsync(
                transaction.TransactionId,
                WorkflowStep.Failed,
                WorkflowStatus.Failed,
                errorMessage
            );

            _logger.LogError(
                "SMS Notification Failed | TransactionId: {TransactionId} | Error: {Error}",
                transaction.TransactionId,
                errorMessage
            );

            return;
        }

        // STEP 5: Success flow
        await _workflowRepository.UpdateStepAsync(
            transaction.TransactionId,
            WorkflowStep.SmsNotificationConfirmed,
            WorkflowStatus.InProgress
        );

        _logger.LogWorkflowStep(
            transaction.TransactionId,
            nameof(WorkflowStep.SmsNotificationConfirmed),
            "SMS notification confirmed successfully"
        );

        _logger.LogInformation(
            "SMS notification callback processed successfully | TransactionId: {TransactionId}",
            transaction.TransactionId
        );
    }

}
