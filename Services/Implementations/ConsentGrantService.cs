using Azure.Core;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Runtime;
using System.Text;
using System.Text.Json;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Helpers;
using WEBABDMM2API.Models.Configuration;
using WEBABDMM2API.Models.Entities;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Services.Implementations
{
    public class ConsentGrantService: IConsentGrantService
    {

        private readonly ILogger<ConsentGrantService> _logger;
        private readonly IConsentGrantRepository _consentGrantRepository;
        private readonly IHealthInformationRequestRepository _healthInformationRequestRepository;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly AbdmGatewaySettings _settings;
        private readonly IHealthDataService _healthDataService;
        private readonly IFhirBundleService _fhirBundleService;
        private readonly IEncryptionService _encryptionService;
        private readonly IHealthDataPushService _healthDataPushService;

        private static readonly JsonSerializerOptions s_jsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        public ConsentGrantService(
            ILogger<ConsentGrantService> logger,
            IConsentGrantRepository consentGrantRepository,
            IHealthInformationRequestRepository healthInformationRequestRepository,
            IHttpClientFactory httpClientFactory,
            IOptions<AbdmGatewaySettings > settings,
            IHealthDataService healthDataService,
            IFhirBundleService fhirBundleService,
            IHealthDataPushService healthDataPushService
            )
        {
            _logger = logger;
            _consentGrantRepository = consentGrantRepository;
            _healthInformationRequestRepository = healthInformationRequestRepository;
            _httpClientFactory = httpClientFactory;
            _settings = settings.Value;
            _healthDataService = healthDataService;
            _fhirBundleService = fhirBundleService;
            _healthDataPushService = healthDataPushService;
        }

        /// <summary>
        /// Process the consent notification from ABDM.
        /// </summary>
        public async Task<ApiResponse<object>> ProcessConsentNotification(
                ConsentHipNotifyRequest request,
                string requestId,
                string hipId)
        {
            // Extract values from nested structure
            var notification = request.Notification;
            var consentDetail = notification?.ConsentDetail;

            var consentId = notification?.ConsentId ?? consentDetail?.ConsentId ?? "";
            var status = notification?.Status ?? "";
            var patientId = consentDetail?.Patient?.Id ?? "";
            var careContexts = consentDetail?.CareContexts ?? [];
            var purpose = consentDetail?.Purpose;
            var permission = consentDetail?.Permission;
            var hiTypes = consentDetail?.HiTypes ?? [];
            var signature = notification?.Signature ?? "";

            var existingConsent = await _consentGrantRepository.GetConsentGrantByConsentIdAsync(consentId);

            if (status.Equals("GRANTED", StringComparison.OrdinalIgnoreCase))
            {
                if (existingConsent is null)
                {
                    await _consentGrantRepository.InsertConsentGrantAsync(
                    new ConsentGrantEntity
                    {
                        ConsentId = consentId,
                        RequestId = requestId,
                        PatientAbhaAddress = patientId,
                        HipId = hipId,
                        HiuId = consentDetail?.Hip?.Id ?? "",
                        Status = status,
                        PurposeCode = purpose?.Code,
                        PurposeText = purpose?.Text,
                        PurposeRefUri = purpose?.RefUri,
                        HiTypesJson = JsonSerializer.Serialize(hiTypes),
                        AccessMode = permission?.AccessMode,
                        PermissionFromUtc = permission?.DateRange?.From,
                        PermissionToUtc = permission?.DateRange?.To,
                        DataEraseAtUtc = permission?.DataEraseAt,
                        FrequencyUnit = permission?.Frequency?.Unit,
                        FrequencyValue = permission?.Frequency?.Value,
                        FrequencyRepeats = permission?.Frequency?.Repeats,
                        Signature = signature,
                        CreatedAtUtc = DateTime.UtcNow,
                        RequestPayload = JsonSerializer.Serialize(request)
                    });
                }

                return new ApiResponse<object>(true, 200, "");
            }

            if (status.Equals("REVOKED", StringComparison.OrdinalIgnoreCase))
            {
                if (existingConsent is not null)
                {
                    existingConsent.Status = "REVOKED";
                    existingConsent.RevokedAtUtc =
                        DateTime.UtcNow;

                    existingConsent.UpdatedAtUtc =
                        DateTime.UtcNow;

                    existingConsent.ResponsePayload =
                        JsonSerializer.Serialize(request);

                    await _consentGrantRepository
                        .UpdateConsentGrantAsync(existingConsent);
                }

                return new ApiResponse<object>(true,200,"");
            }

            return new ApiResponse<object>(false,400,"");
        }

        /// <summary>
        /// Process the HIP's response to the on-notify callback. 6.3.2 
        /// </summary>
        /// 
        /// <summary>
        /// Sends acknowledgement to ABDM that the HIP has successfully processed
        /// the consent notification callback (6.3.2).
        ///
        /// API: POST /api/hiecm/consent/v3/request/hip/on-notify
        /// 
        /// This method:
        /// 1. Validates all required inputs
        /// 2. Fetches consent record from database to verify it exists
        /// 3. Builds acknowledgement payload with consent status
        /// 4. Sends response back to ABDM
        /// </summary>
        public async Task ProcessConsentOnNotifyResponse(
            string requestId,
            string consentId,
            string cmId,
            string accessToken)
        {
            // ========================================
            // STEP 1: VALIDATE MANDATORY INPUTS
            // ========================================
            if (string.IsNullOrWhiteSpace(requestId))
            {
                _logger.LogError("RequestId is null or empty in ProcessConsentOnNotifyResponse");
                throw new ArgumentException("RequestId cannot be null or empty.", nameof(requestId));
            }

            if (string.IsNullOrWhiteSpace(consentId))
            {
                _logger.LogError("ConsentId is null or empty in ProcessConsentOnNotifyResponse");
                throw new ArgumentException("ConsentId cannot be null or empty.", nameof(consentId));
            }

            if (string.IsNullOrWhiteSpace(cmId))
            {
                _logger.LogError("CM Id is null or empty in ProcessConsentOnNotifyResponse");
                throw new ArgumentException("CM Id cannot be null or empty.", nameof(cmId));
            }

            if (string.IsNullOrWhiteSpace(accessToken))
            {
                _logger.LogError("Access token is null or empty in ProcessConsentOnNotifyResponse");
                throw new ArgumentException("Access token cannot be null or empty.", nameof(accessToken));
            }

            try
            {
                // ========================================
                // STEP 2: FETCH CONSENT RECORD FROM DATABASE
                // ========================================
                _logger.LogInformation(
                    "Fetching consent record from database | ConsentId: {ConsentId} | RequestId: {RequestId}",
                    consentId,
                    requestId);

                var consentGrant = await _consentGrantRepository.GetConsentGrantByConsentIdAsync(consentId);

                // Check if consent record exists
                if (consentGrant is null)
                {
                    _logger.LogError(
                        "Consent record not found in database | ConsentId: {ConsentId} | RequestId: {RequestId}",
                        consentId,
                        requestId);

                    // Send error response to ABDM indicating consent not found
                    await SendConsentOnNotifyErrorResponse(
                        requestId,
                        consentId,
                        cmId,
                        accessToken,
                        "CONSENT_NOT_FOUND",
                        "Consent record not found in HIP database");

                    return;
                }

                _logger.LogInformation(
                    "Consent record found in database | ConsentId: {ConsentId} | Status: {Status} | RequestId: {RequestId}",
                    consentId,
                    consentGrant.Status,
                    requestId);

                // ========================================
                // STEP 3: VALIDATE CONSENT STATUS
                // ========================================
                if (!consentGrant.Status.Equals("GRANTED", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning(
                        "Consent is not in GRANTED status | ConsentId: {ConsentId} | Status: {Status} | RequestId: {RequestId}",
                        consentId,
                        consentGrant.Status,
                        requestId);

                    // Send error response to ABDM indicating invalid consent status
                    await SendConsentOnNotifyErrorResponse(
                        requestId,
                        consentId,
                        cmId,
                        accessToken,
                        "INVALID_CONSENT_STATUS",
                        $"Consent is in {consentGrant.Status} status, expected GRANTED");

                    return;
                }

                // ========================================
                // STEP 4: BUILD ACKNOWLEDGEMENT PAYLOAD
                // ========================================
                _logger.LogInformation(
                    "Building acknowledgement payload | ConsentId: {ConsentId} | RequestId: {RequestId}",
                    consentId,
                    requestId);

                var payload = new ConsentHipOnNotifyRequest
                {
                    Acknowledgement = new ConsentAcknowledgement
                    {
                        Status = "OK",
                        ConsentId = consentId
                    },
                    Response = new ConsentResponseDetail
                    {
                        RequestId = requestId
                    }
                };

                // ========================================
                // STEP 5: CREATE AUTHORIZED HTTP CLIENT
                // ========================================
                var client = CreateAuthorizedClient(accessToken, cmId);

                // ========================================
                // STEP 6: SERIALIZE AND SEND PAYLOAD
                // ========================================
                _logger.LogInformation(
                    "Sending Consent On-Notify acknowledgement to ABDM | ConsentId: {ConsentId} | RequestId: {RequestId} | Endpoint: {Endpoint}",
                    consentId,
                    requestId,
                    _settings.Endpoints.ConsentOnNotify);

                var json = JsonSerializer.Serialize(payload, s_jsonOptions);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(
                    _settings.Endpoints.ConsentOnNotify,
                    content);

                var responseBody = await response.Content.ReadAsStringAsync();

                // ========================================
                // STEP 7: PROCESS RESPONSE
                // ========================================
                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation(
                        "Consent On-Notify acknowledgement sent successfully to ABDM | ConsentId: {ConsentId} | RequestId: {RequestId} | StatusCode: {StatusCode}",
                        consentId,
                        requestId,
                        (int)response.StatusCode);

                    // Update consent record to mark as acknowledged
                    try
                    {
                        consentGrant.IsAcknowledgedByHip = true;
                        consentGrant.UpdatedAtUtc = DateTime.UtcNow;
                        consentGrant.ResponsePayload = JsonSerializer.Serialize(payload);

                        await _consentGrantRepository.UpdateConsentGrantAsync(consentGrant);

                        _logger.LogInformation(
                            "Consent record updated to mark acknowledgement sent | ConsentId: {ConsentId}",
                            consentId);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(
                            ex,
                            "Failed to update consent record after sending acknowledgement | ConsentId: {ConsentId}",
                            consentId); 
                    }

                    return;
                }

                // Handle unsuccessful response
                _logger.LogError(
                    "Failed to send Consent On-Notify acknowledgement to ABDM | ConsentId: {ConsentId} | RequestId: {RequestId} | StatusCode: {StatusCode} | Response: {Response}",
                    consentId,
                    requestId,
                    (int)response.StatusCode,
                    responseBody);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(
                    ex,
                    "HTTP error while sending Consent On-Notify acknowledgement | ConsentId: {ConsentId} | RequestId: {RequestId}",
                    consentId,
                    requestId);

                throw;
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(
                    ex,
                    "Timeout occurred while sending Consent On-Notify acknowledgement | ConsentId: {ConsentId} | RequestId: {RequestId}",
                    consentId,
                    requestId);

                throw;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error while sending Consent On-Notify acknowledgement | ConsentId: {ConsentId} | RequestId: {RequestId}",
                    consentId,
                    requestId);

                throw;
            }
        }

        /// <summary>
        /// Send error response to ABDM when consent validation fails.
        /// </summary>
        private async Task SendConsentOnNotifyErrorResponse(
            string requestId,
            string consentId,
            string cmId,
            string accessToken,
            string errorCode,
            string errorMessage)
        {
            try
            {
                _logger.LogWarning(
                    "Sending error response to ABDM | ConsentId: {ConsentId} | ErrorCode: {ErrorCode} | Message: {Message}",
                    consentId,
                    errorCode,
                    errorMessage);

                var errorPayload = new ConsentHipOnNotifyRequest
                {
                    Error = new ErrorDetail
                    {
                        Code = errorCode,
                        Message = errorMessage
                    },
                    Response = new ConsentResponseDetail
                    {
                        RequestId = requestId
                    }
                };

                var client = CreateAuthorizedClient(accessToken, cmId);
                var json = JsonSerializer.Serialize(errorPayload, s_jsonOptions);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(
                    _settings.Endpoints.ConsentOnNotify,
                    content);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation(
                        "Error response sent successfully to ABDM | ConsentId: {ConsentId} | ErrorCode: {ErrorCode}",
                        consentId,
                        errorCode);
                }
                else
                {
                    _logger.LogError(
                        "Failed to send error response to ABDM | ConsentId: {ConsentId} | ErrorCode: {ErrorCode} | StatusCode: {StatusCode}",
                        consentId,
                        errorCode,
                        (int)response.StatusCode);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error sending error response to ABDM | ConsentId: {ConsentId} | ErrorCode: {ErrorCode}",
                    consentId,
                    errorCode);
            }
        }


        /// <summary>
        /// Process callback acknowledgement from ABDM (6.3.2).
        /// This is ABDM's response confirming it received HIP's on-notify acknowledgement.
        /// </summary>
        public async Task ProcessConsentOnNotifyCallbackAcknowledgement(
            ConsentHipOnNotifyRequest request,
            string consentId,
            string cmId,
            string accessToken)
        {
            try
            {
                // Validate inputs
                if (string.IsNullOrWhiteSpace(consentId))
                {
                    _logger.LogWarning("ConsentId is null or empty in ProcessConsentOnNotifyCallbackAcknowledgement");
                    return;
                }

                // Retrieve the consent grant record
                var consentGrant = await _consentGrantRepository.GetConsentGrantByConsentIdAsync(consentId);
                if (consentGrant is null)
                {
                    _logger.LogWarning(
                        "Consent grant not found for ConsentId: {ConsentId} when processing on-notify callback acknowledgement",
                        consentId);
                    return;
                }

                // Case 1: ABDM acknowledges successful receipt
                if (request.Acknowledgement != null)
                {
                    var status = request.Acknowledgement.Status;

                    if (status.Equals("OK", StringComparison.OrdinalIgnoreCase))
                    {
                        consentGrant.IsAcknowledgedByHip = true;
                        consentGrant.UpdatedAtUtc = DateTime.UtcNow;
                        consentGrant.ResponsePayload = JsonSerializer.Serialize(request);

                        await _consentGrantRepository.UpdateConsentGrantAsync(consentGrant);

                        _logger.LogInformation(
                            "Consent on-notify acknowledgement confirmed by ABDM. ConsentId: {ConsentId}, Status: {Status}",
                            consentId,
                            status);
                    }
                    else
                    {
                        _logger.LogWarning(
                            "Unexpected acknowledgement status from ABDM. ConsentId: {ConsentId}, Status: {Status}",
                            consentId,
                            status);
                    }
                }
                // Case 2: ABDM reports an error
                else if (request.Error != null)
                {
                    consentGrant.Status = "ERROR";
                    consentGrant.UpdatedAtUtc = DateTime.UtcNow;
                    consentGrant.ResponsePayload = JsonSerializer.Serialize(request);

                    await _consentGrantRepository.UpdateConsentGrantAsync(consentGrant);

                    _logger.LogError(
                        "Error received in Consent on-notify callback acknowledgement from ABDM. ConsentId: {ConsentId}, ErrorCode: {ErrorCode}, ErrorMessage: {ErrorMessage}",
                        consentId,
                        request.Error.Code,
                        request.Error.Message);
                }
                else
                {
                    _logger.LogWarning(
                        "Invalid callback acknowledgement: neither acknowledgement nor error present. ConsentId: {ConsentId}",
                        consentId);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error processing Consent on-notify callback acknowledgement. ConsentId: {ConsentId}",
                    consentId);
                throw;
            }
        }

        /// <summary>
        /// Process health information request callback from ABDM (6.3.3).
        /// Called when HIU requests health information from HIP via ABDM.
        /// API: POST {callback_URL}/api/v3/hip/health-information/request
        /// Stores request details in database for later processing (6.3.5).
        /// </summary>
        public async Task ProcessHealthInformationRequestCallback(
            string consentId,
            string transactionId,
            string requestId,
            DateTime dateRangeFrom,
            DateTime dateRangeTo,
            string dataPushUrl,
            string accessToken,
            string cryptoAlgorithm,
            string curve,
            string dhPublicKey,
            string nonce,
            object requestPayload)
        {
            try
            {
                // ========================================
                // STEP 1: VALIDATE MANDATORY INPUTS
                // ========================================
                if (string.IsNullOrWhiteSpace(consentId))
                {
                    _logger.LogError("ConsentId is null or empty in ProcessHealthInformationRequestCallback");
                    throw new ArgumentException("ConsentId cannot be null or empty.", nameof(consentId));
                }

                if (string.IsNullOrWhiteSpace(transactionId))
                {
                    _logger.LogError("TransactionId is null or empty in ProcessHealthInformationRequestCallback");
                    throw new ArgumentException("TransactionId cannot be null or empty.", nameof(transactionId));
                }

                if (string.IsNullOrWhiteSpace(requestId))
                {
                    _logger.LogError("RequestId is null or empty in ProcessHealthInformationRequestCallback");
                    throw new ArgumentException("RequestId cannot be null or empty.", nameof(requestId));
                }

                if (string.IsNullOrWhiteSpace(dataPushUrl))
                {
                    _logger.LogError("DataPushUrl is null or empty in ProcessHealthInformationRequestCallback");
                    throw new ArgumentException("DataPushUrl cannot be null or empty.", nameof(dataPushUrl));
                }

                // ========================================
                // STEP 2: VALIDATE CONSENT EXISTS AND IS GRANTED
                // ========================================
                var consentGrant = await _consentGrantRepository.GetConsentGrantByConsentIdAsync(consentId);
                if (consentGrant is null)
                {
                    _logger.LogWarning(
                        "Consent not found for health information request. ConsentId: {ConsentId}, TransactionId: {TransactionId}",
                        consentId,
                        transactionId);
                    throw new InvalidOperationException($"Consent not found for ConsentId: {consentId}");
                }

                if (!consentGrant.Status.Equals("GRANTED", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogWarning(
                        "Consent is not GRANTED. Cannot process health information request. ConsentId: {ConsentId}, Status: {Status}",
                        consentId,
                        consentGrant.Status);
                    throw new InvalidOperationException($"Consent status is {consentGrant.Status}, expected GRANTED");
                }

                // ========================================
                // STEP 3: VALIDATE DATE RANGE AGAINST CONSENT
                // ========================================
                if (dateRangeFrom < consentGrant.PermissionFromUtc || dateRangeTo > consentGrant.PermissionToUtc)
                {
                    _logger.LogWarning(
                        "Requested date range exceeds consent permission. ConsentId: {ConsentId}, RequestedFrom: {RequestedFrom}, RequestedTo: {RequestedTo}, PermissionFrom: {PermissionFrom}, PermissionTo: {PermissionTo}",
                        consentId,
                        dateRangeFrom,
                        dateRangeTo,
                        consentGrant.PermissionFromUtc,
                        consentGrant.PermissionToUtc);
                    throw new InvalidOperationException("Requested date range exceeds consent permission");
                }

                // ========================================
                // STEP 4: STORE HEALTH INFORMATION REQUEST IN DATABASE
                // ========================================
                var healthInfoRequest = new HealthInformationRequestEntity
                {
                    TransactionId = transactionId,
                    RequestId = requestId,
                    ConsentId = consentId,
                    DateRangeFrom = dateRangeFrom,
                    DateRangeTo = dateRangeTo,
                    DataPushUrl = dataPushUrl,
                    CryptoAlgorithm = cryptoAlgorithm,
                    Curve = curve,
                    DhPublicKey = dhPublicKey,
                    Nonce = nonce,
                    Status = "RECEIVED",
                    ReceivedAtUtc = DateTime.UtcNow,
                    RequestPayload = JsonSerializer.Serialize(requestPayload)
                };

                await _healthInformationRequestRepository.InsertHealthInformationRequestAsync(healthInfoRequest);

                _logger.LogInformation(
                    "Health information request validated and stored successfully. ConsentId: {ConsentId}, TransactionId: {TransactionId}, DateRange: {From} to {To}",
                    consentId,
                    transactionId,
                    dateRangeFrom,
                    dateRangeTo);

                // ========================================
                // STEP 5: SEND ACKNOWLEDGEMENT TO ABDM (6.3.4)
                // ========================================
                await SendHealthInformationOnRequestAcknowledgement(
                    consentId,
                    requestId,
                    accessToken);

                // ========================================
                // STEP 6: UPDATE REQUEST STATUS TO ACKNOWLEDGED
                // ========================================
                await _healthInformationRequestRepository.UpdateStatusToAcknowledgedAsync(transactionId);

                _logger.LogInformation(
                    "Health information request processing completed. ConsentId: {ConsentId}, TransactionId: {TransactionId}",
                    consentId,
                    transactionId);


                //========================================
                //STEP 7: Fetch Data from Db According to Date Range and HI Type Json 
                //========================================

                _logger.LogInformation(
                    "Fetching health data from database | TransactionId: {TransactionId} | PatientAbhaAddress: {AbhaAddress}",
                    transactionId,
                    consentGrant.PatientAbhaAddress);

                var hiTypesData = await _healthDataService.PrepareHealthDataMain(
                    consentGrant.HiTypesJson,
                    consentGrant.PatientAbhaAddress,
                    dateRangeFrom,
                    dateRangeTo);

                if (hiTypesData is null)
                {
                    _logger.LogWarning(
                        "No health data found for the specified criteria | TransactionId: {TransactionId} | PatientAbhaAddress: {AbhaAddress}",
                        transactionId,
                        consentGrant.PatientAbhaAddress);

                    await _healthInformationRequestRepository.UpdateStatusToErrorAsync(
                        transactionId,
                        "No health data found for the specified date range and HI types");

                    return;
                }

                _logger.LogInformation(
                    "Health data retrieved successfully | TransactionId: {TransactionId}",
                    transactionId);

                //============================================================
                //STEP 8: Pass data to FHIR service to prepare FHIR bundle JSON
                //=============================================================

                _logger.LogInformation(
                    "Converting health data to FHIR bundle | TransactionId: {TransactionId}",
                    transactionId);

                var fhirBundle = await _fhirBundleService.prepareFhirBundleJson(hiTypesData);

                if (fhirBundle is null)
                {
                    _logger.LogError(
                        "Failed to create FHIR bundle from health data | TransactionId: {TransactionId}",
                        transactionId);

                    await _healthInformationRequestRepository.UpdateStatusToErrorAsync(
                        transactionId,
                        "Failed to create FHIR bundle from health data");

                    return;
                }

                var serializedFhirBundle = JsonSerializer.Serialize(fhirBundle, s_jsonOptions);

                _logger.LogInformation(
                    "FHIR bundle created successfully | TransactionId: {TransactionId} | BundleSize: {BundleSize}",
                    transactionId,
                    serializedFhirBundle.Length);

                //============================================================
                //STEP 9: Encrypt data and push to HIU (6.3.5)
                //=============================================================

                _logger.LogInformation(
                    "Starting encrypted data push to HIU | TransactionId: {TransactionId} | DataPushUrl: {DataPushUrl}",
                    transactionId,
                    dataPushUrl);

                // Build key material from health information request
                var dhPublicKeyObject = JsonSerializer.Deserialize<DhPublicKey>(healthInfoRequest.DhPublicKey);

                var keyMaterialForPush = new KeyMaterial
                {
                    CryptoAlg = healthInfoRequest.CryptoAlgorithm,
                    Curve = healthInfoRequest.Curve,
                    Nonce = healthInfoRequest.Nonce,
                    DhPublicKey = dhPublicKeyObject
                };

                // Push encrypted data to HIU
                var pushResult = await _healthDataPushService.PushHealthDataToHiuAsync(
                    transactionId,
                    dataPushUrl,
                    serializedFhirBundle,
                    keyMaterialForPush,
                    consentGrant.PatientAbhaAddress, // Using ABHA address as care context reference
                    accessToken,
                    consentId,  // For 6.3.6 notification
                    consentGrant.HipId); // For 6.3.6 notification

                if (!pushResult.Success)
                {
                    _logger.LogError(
                        "Failed to push health data to HIU | TransactionId: {TransactionId} | Error: {Error}",
                        transactionId,
                        pushResult.Message);

                    await _healthInformationRequestRepository.UpdateStatusToErrorAsync(
                        transactionId,
                        $"Data push failed: {pushResult.Message}");

                    return;
                }

                _logger.LogInformation(
                    "Health data pushed to HIU successfully | TransactionId: {TransactionId} | StatusCode: {StatusCode}",
                    transactionId,
                    pushResult.StatusCode);

                // ========================================
                // STEP 10: UPDATE REQUEST STATUS TO PUSHED
                // ========================================
                await _healthInformationRequestRepository.UpdateStatusToPushedAsync(transactionId, DateTime.UtcNow);

                _logger.LogInformation(
                    "Health information request completed successfully | TransactionId: {TransactionId} | ConsentId: {ConsentId}",
                    transactionId,
                    consentId);

                await Task.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error processing health information request callback. ConsentId: {ConsentId}, TransactionId: {TransactionId}",
                    consentId,
                    transactionId);

                // Mark request as ERROR in database
                try
                {
                    await _healthInformationRequestRepository.UpdateStatusToErrorAsync(
                        transactionId,
                        $"Error: {ex.Message}");
                }
                catch (Exception updateEx)
                {
                    _logger.LogError(
                        updateEx,
                        "Failed to update request status to ERROR. TransactionId: {TransactionId}",
                        transactionId);
                }

                throw;
            }
        }







        /// <summary>
        /// Send health information on-request acknowledgement to ABDM (6.3.4).
        /// HIP acknowledges receipt of health information request.
        /// </summary>
        private async Task SendHealthInformationOnRequestAcknowledgement(
            string transactionId,
            string requestId,
            string accessToken)
        {
            try
            {
                _logger.LogInformation(
                    "Sending health information on-request acknowledgement. TransactionId: {TransactionId}, RequestId: {RequestId}",
                    transactionId,
                    requestId);

                // Create authorized HTTP client
                var client = _httpClientFactory.CreateClient("AbdmGateway");
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

                // Build acknowledgement payload
                var payload = new
                {
                    hiRequest = new
                    {
                        transactionId = transactionId,
                        sessionStatus = "ACKNOWLEDGED"
                    },
                    response = new
                    {
                        requestId = requestId
                    }
                };

                var json = JsonSerializer.Serialize(payload, s_jsonOptions);
                var content = new StringContent(json, Encoding.UTF8, System.Net.Http.Headers.MediaTypeHeaderValue.Parse("application/json"));

                // Send acknowledgement to ABDM
                var response = await client.PostAsync(
                    _settings.Endpoints.HealthInfoOnRequest, 
                    content);

                var responseBody = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError(
                        "Failed to send health information on-request acknowledgement. TransactionId: {TransactionId}, StatusCode: {StatusCode}, Response: {Response}",
                        transactionId,
                        (int)response.StatusCode,
                        responseBody);
                    return;
                }

                _logger.LogInformation(
                    "Health information on-request acknowledgement sent successfully. TransactionId: {TransactionId}",
                    transactionId);
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(
                    ex,
                    "HTTP error while sending health information on-request acknowledgement. TransactionId: {TransactionId}",
                    transactionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error sending health information on-request acknowledgement. TransactionId: {TransactionId}",
                    transactionId);
            }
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
}
