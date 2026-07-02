using Microsoft.Extensions.Options;
using System.Text.Json;
using System.Text.Json.Serialization;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Models.Configuration;
using WEBABDMM2API.Models.Entities;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Services.Implementations;

/// <summary>
/// Service implementation for HIU consent request operations.
/// Orchestrates consent request flow with ABDM.
/// </summary>
public sealed class HiuConsentService : IHiuConsentService
{
    private readonly IHiuConsentRepository _repository;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ICallbackLogRepository _callbackLogRepository;
    private readonly IAuthorizationService _authService;
    private readonly AbdmGatewaySettings _settings;
    private readonly ILogger<HiuConsentService> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    public HiuConsentService(
        IHiuConsentRepository repository,
        IHttpClientFactory httpClientFactory,
        ICallbackLogRepository callbackLogRepository,
        IAuthorizationService authService,
        IOptions<AbdmGatewaySettings> settings,
        ILogger<HiuConsentService> logger)
    {
        _repository = repository;
        _httpClientFactory = httpClientFactory;
        _callbackLogRepository = callbackLogRepository;
        _authService = authService;
        _settings = settings.Value;
        _logger = logger;
    }

    public async Task<HiuConsentApiResponse<object>> InitiateConsentRequestAsync(
        HiuConsentInitiateRequest request)
    {
        try
        {
            // Validate request
            if (request?.Consent == null)
            {
                _logger.LogWarning("Invalid consent request: null or missing consent details");
                return new HiuConsentApiResponse<object>(
                    false, 400, "Invalid request: consent details are required");
            }

            var patientId = request.Consent.Patient?.Id ?? string.Empty; // Abha Address 

            if (string.IsNullOrWhiteSpace(patientId))
            {
                _logger.LogWarning("Invalid consent request: patient ID is required");
                return new HiuConsentApiResponse<object>(
                    false, 400, "Invalid request: patient ABHA address is required");
            }

            var hipId = request.Consent.Hip?.Id ?? string.Empty;   

            //if (string.IsNullOrWhiteSpace(hipId))
            //{
            //    _logger.LogWarning("Invalid consent request: HIP ID is required");
            //    return new HiuConsentApiResponse<object>(
            //        false, 400, "Invalid request: HIP ID is required");
            //}

            var requestId = Guid.NewGuid().ToString();

            // Create entity for database storage
            var entity = new ConsentRequestEntity
            {
                RequestId = requestId,
                PatientAbhaAddress = patientId,
                PatientAbhaNumber = null,
                HipId = hipId,
                HiuId = request.Consent.Hiu.Id,
                PurposeCode = request.Consent.Purpose?.Code,
                PurposeText = request.Consent.Purpose?.Text,
                HiTypesJson = request.Consent.HiTypes?.Count > 0 ? JsonSerializer.Serialize(request.Consent.HiTypes, JsonOptions) : null,
                PermissionFromUtc = request.Consent.Permission?.DateRange?.From,
                PermissionToUtc = request.Consent.Permission?.DateRange?.To,
                AccessMode = request.Consent.Permission?.AccessMode,
                FrequencyUnit = request.Consent.Permission?.Frequency?.Unit,
                FrequencyValue = request.Consent.Permission?.Frequency?.Value,
                FrequencyRepeats = request.Consent.Permission?.Frequency?.Repeats,
                Status = "REQUESTED",
                CreatedAtUtc = DateTime.UtcNow,
                RequestPayload = JsonSerializer.Serialize(request, JsonOptions)
            };

            // Insert into database
            var insertedEntity = await _repository.InsertConsentRequestAsync(entity);

            _logger.LogInformation(
                "Consent request initiated | kgjerkRequestId: {RequestId} | PatientAbha: {PatientAbha} | HipId: {HipId}",
                requestId, patientId, hipId);

            // Get access token from authorization service
            var accessToken = await _authService.GetAccessTokenForAbdmCallAsync();

            if (string.IsNullOrWhiteSpace(accessToken))
            {
                _logger.LogError("Failed to obtain access token for ABDM call");
                return new HiuConsentApiResponse<object>(
                    false, 500, "Failed to obtain authorization token");
            }

            var abdmRequest = new
            {
                consent = new
                {
                    purpose = request.Consent.Purpose,
                    patient = request.Consent.Patient,
                    //hip = request.Consent.Hip,  // OPTIONAL 
                    hiu = request.Consent.Hiu,
                    requester = request.Consent.Requester,
                    hiTypes = request.Consent.HiTypes,

                    permission = new
                    {
                        accessMode = request.Consent.Permission.AccessMode,

                        dateRange = new
                        {
                            from = request.Consent.Permission.DateRange.From
                                .ToUniversalTime()
                                .ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"),

                            to = request.Consent.Permission.DateRange.To
                                .ToUniversalTime()
                                .ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'")
                        },

                        dataEraseAt = request.Consent.Permission.DataEraseAt
                                    .ToUniversalTime()
                                    .ToString("yyyy-MM-dd'T'HH:mm:ss.fff'Z'"),

                        frequency = request.Consent.Permission.Frequency
                    },

                    //careContexts = request.Consent.CareContexts  // OPTIONAL
                }
            };

            using (var client = _httpClientFactory.CreateClient("AbdmGateway"))
            {
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");
                client.DefaultRequestHeaders.Add("X-HIP-ID", _settings.XHipId);
                client.DefaultRequestHeaders.Add("REQUEST-ID", requestId);

                var jsonContent = JsonSerializer.Serialize(abdmRequest, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                    DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
                    WriteIndented = false
                });

                var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");

                var response = await client.PostAsync(_settings.Endpoints.ConsentInitUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation(
                        "Consent request successfully sent to ABDM | RequestId: {RequestId}",
                        requestId);

                    var successContent = await response.Content.ReadAsStringAsync();

                    return new HiuConsentApiResponse<object>(
                        true, 200, "Consent request initiated successfully",
                        new { requestId, patientAbhaAddress = patientId });
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();

                    _logger.LogError(
                        "Failed to initiate consent request with ABDM | RequestId: {RequestId} | StatusCode: {StatusCode} | Error: {Error}",
                        requestId, response.StatusCode, errorContent);

                    return new HiuConsentApiResponse<object>(
                        false, (int)response.StatusCode, $"Failed to initiate consent: {errorContent}");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error initiating consent request");
            return new HiuConsentApiResponse<object>(
                false, 500, $"Error initiating consent request: {ex.Message}");
        }
    }

    public async Task<HiuConsentApiResponse<object>> ProcessConsentInitCallbackAsync(
        string requestId,
        string consentRequestId,
        string responsePayload)
    {
        try
        {
            // Log callback
            var callbackLogEntity = new CallbackLogEntity
            {
                RequestId = requestId,
                CallbackType = "ConsentInitCallback",
                RequestBody = responsePayload,
                TransactionId = null,
                AbhaAddress = null,
                ReceivedAtUtc = DateTime.UtcNow
            };
            await _callbackLogRepository.InsertCallbackLogAsync(callbackLogEntity);

            // Update database with init response
            var rowsAffected = await _repository.UpdateConsentInitAsync(
                requestId,
                consentRequestId,
                responsePayload);

            if (rowsAffected == 0)
            {
                _logger.LogWarning(
                    "Consent init callback: no matching request found | RequestId: {RequestId}",
                    requestId);
                return new HiuConsentApiResponse<object>(
                    false, 404, "Consent request not found");
            }

            _logger.LogInformation(
                "Consent init callback processed | RequestId: {RequestId} | ConsentRequestId: {ConsentRequestId}",
                requestId, consentRequestId);

            return new HiuConsentApiResponse<object>(
                true, 202, "Consent init callback acknowledged");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing consent init callback | RequestId: {RequestId}",
                requestId);
            return new HiuConsentApiResponse<object>(
                false, 500, $"Error processing callback: {ex.Message}");
        }
    }

    public async Task<HiuConsentApiResponse<object>> CheckConsentStatusAsync(
        string consentRequestId)
    {
        try
        {
            // Retrieve consent request from database
            var consentRequest = await _repository.GetConsentByConsentRequestIdAsync(consentRequestId);
            if (consentRequest == null)
            {
                _logger.LogWarning(
                    "Consent request not found for status check | ConsentRequestId: {ConsentRequestId}",
                    consentRequestId);
                return new HiuConsentApiResponse<object>(
                    false, 404, "Consent request not found");
            }

            var requestId = Guid.NewGuid().ToString();

            // Get access token from authorization service
            var accessToken = await _authService.GetAccessTokenForAbdmCallAsync();
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                _logger.LogError("Failed to obtain access token for ABDM call");
                return new HiuConsentApiResponse<object>(
                    false, 500, "Failed to obtain authorization token");
            }

            // Call ABDM API to check status
            var statusCheckUrl = $"{_settings.BaseUrl}/api/hiecm/consent/v3/request/status";

            var statusCheckRequest = new HiuConsentStatusCheckRequest
            {
                RequestId = requestId,
                ConsentRequestId = consentRequestId
            };

            using (var client = _httpClientFactory.CreateClient("AbdmGateway"))
            {
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");
                client.DefaultRequestHeaders.Add("X-HIP-ID", consentRequest.HipId);

                var jsonContent = JsonSerializer.Serialize(statusCheckRequest, JsonOptions);
                var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");

                var response = await client.PostAsync(statusCheckUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation(
                        "Consent status check sent to ABDM | ConsentRequestId: {ConsentRequestId}",
                        consentRequestId);

                    return new HiuConsentApiResponse<object>(
                        true, 200, "Status check initiated",
                        new { requestId, consentRequestId });
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogError(
                        "Failed to check consent status with ABDM | ConsentRequestId: {ConsentRequestId} | Error: {Error}",
                        consentRequestId, errorContent);

                    return new HiuConsentApiResponse<object>(
                        false, (int)response.StatusCode, $"Failed to check status: {errorContent}");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error checking consent status | ConsentRequestId: {ConsentRequestId}",
                consentRequestId);
            return new HiuConsentApiResponse<object>(
                false, 500, $"Error checking consent status: {ex.Message}");
        }
    }

    public async Task<HiuConsentApiResponse<object>> ProcessConsentStatusCallbackAsync(
        string consentRequestId,
        string status,
        string responsePayload)
    {
        try
        {
            // Log callback
            var callbackLogEntity = new CallbackLogEntity
            {
                RequestId = Guid.NewGuid().ToString(),
                CallbackType = "ConsentStatusCallback",
                RequestBody = responsePayload,
                TransactionId = null,
                AbhaAddress = null,
                ReceivedAtUtc = DateTime.UtcNow
            };
            await _callbackLogRepository.InsertCallbackLogAsync(callbackLogEntity);

            // Update database with status
            var rowsAffected = await _repository.UpdateConsentStatusAsync(
                consentRequestId,
                status,
                responsePayload);

            if (rowsAffected == 0)
            {
                _logger.LogWarning(
                    "Consent status callback: no matching request found | ConsentRequestId: {ConsentRequestId}",
                    consentRequestId);
                return new HiuConsentApiResponse<object>(
                    false, 404, "Consent request not found");
            }

            _logger.LogInformation(
                "Consent status callback processed | ConsentRequestId: {ConsentRequestId} | Status: {Status}",
                consentRequestId, status);

            return new HiuConsentApiResponse<object>(
                true, 202, "Consent status callback acknowledged");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing consent status callback | ConsentRequestId: {ConsentRequestId}",
                consentRequestId);
            return new HiuConsentApiResponse<object>(
                false, 500, $"Error processing callback: {ex.Message}");
        }
    }

    public async Task<HiuConsentApiResponse<object>> ProcessConsentNotifyCallbackAsync(
        string consentRequestId,
        string? consentId,
        string status,
        string responsePayload)
    {
        try
        {
            // Log callback
            var callbackLogEntity = new CallbackLogEntity
            {
                RequestId = Guid.NewGuid().ToString(),
                CallbackType = "ConsentNotifyCallback",
                RequestBody = responsePayload,
                TransactionId = consentId,
                AbhaAddress = null,
                ReceivedAtUtc = DateTime.UtcNow
            };

            await _callbackLogRepository.InsertCallbackLogAsync(callbackLogEntity);

            // Update database with notify response
            var rowsAffected = await _repository.UpdateConsentNotifyAsync(
                consentRequestId,
                consentId,
                status,
                responsePayload);

            if (rowsAffected == 0)
            {
                _logger.LogWarning(
                    "Consent notify callback: no matching request found | ConsentRequestId: {ConsentRequestId}",
                    consentRequestId);
                return new HiuConsentApiResponse<object>(
                    false, 404, "Consent request not found");
            }

            var accessToken = await _authService.GetAccessTokenForAbdmCallAsync();

            await SendConsentNotifyAcknowledgementAsync(consentId, consentRequestId, accessToken);

            _logger.LogInformation(
                "Consent notify callback processed | ConsentRequestId: {ConsentRequestId} | ConsentId: {ConsentId} | Status: {Status}",
                consentRequestId, consentId ?? "N/A", status);

            return new HiuConsentApiResponse<object>(
                true, 202, "Consent notify callback acknowledged");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing consent notify callback | ConsentRequestId: {ConsentRequestId}",
                consentRequestId);
            return new HiuConsentApiResponse<object>(
                false, 500, $"Error processing callback: {ex.Message}");
        }
    }

    public async Task<HiuConsentApiResponse<object>> SendConsentNotifyAcknowledgementAsync(
        string consentId,
        string consentRequestId,
        string accessToken)
    {
        try
        {
            // Retrieve consent request from database
            var consentRequest = await _repository.GetConsentByConsentIdAsync(consentId);
            if (consentRequest == null)
            {
                _logger.LogWarning(
                    "Consent not found for acknowledgement | ConsentId: {ConsentId}",
                    consentId);
                return new HiuConsentApiResponse<object>(
                    false, 404, "Consent not found");
            }

            // Prepare acknowledgement
            var acknowledgeRequest = new HiuConsentNotifyAcknowledgementRequest
            {
                Acknowledgement = new List<HiuConsentNotifyAck>
                {
                    new HiuConsentNotifyAck
                    {
                        Status = "OK",
                        ConsentId = consentId
                    }
                },
                Response = new ResponseHiuConsNotifyAcknReq
                {
                    RequestId = consentRequestId
                }
            };

            // Call ABDM API to send acknowledgement
            var acknowledgeUrl = $"{_settings.BaseUrl}/api/hiecm/consent/v3/request/hiu/on-notify";

            using (var client = _httpClientFactory.CreateClient("AbdmGateway"))
            {
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");
                //client.DefaultRequestHeaders.Add("X-HIU-ID", consentRequest.HipId);

                var jsonContent = JsonSerializer.Serialize(acknowledgeRequest, JsonOptions);
                
                var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");

                var response = await client.PostAsync(acknowledgeUrl, content);

                

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation(
                        "Consent notify acknowledgement sent to ABDM | ConsentId: {ConsentId}",
                        consentId);

                    return new HiuConsentApiResponse<object>(
                        true, 200, "Acknowledgement sent successfully");
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogError(
                        "Failed to send consent notify acknowledgement | ConsentId: {ConsentId} | Error: {Error}",
                        consentId, errorContent);

                    return new HiuConsentApiResponse<object>(
                        false, (int)response.StatusCode, $"Failed to send acknowledgement: {errorContent}");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error sending consent notify acknowledgement | ConsentId: {ConsentId}",
                consentId);
            return new HiuConsentApiResponse<object>(
                false, 500, $"Error sending acknowledgement: {ex.Message}");
        }
    }

    public async Task<HiuConsentApiResponse<object>> FetchConsentArtefactAsync(
        string consentId)
    {
        try
        {
            // Retrieve consent request from database
            var consentRequest = await _repository.GetConsentByConsentIdAsync(consentId);
            if (consentRequest == null)
            {
                _logger.LogWarning(
                    "Consent not found for artefact fetch | ConsentId: {ConsentId}",
                    consentId);
                return new HiuConsentApiResponse<object>(
                    false, 404, "Consent not found");
            }

            var requestId = Guid.NewGuid().ToString();

            // Get access token from authorization service
            var accessToken = await _authService.GetAccessTokenForAbdmCallAsync();
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                _logger.LogError("Failed to obtain access token for ABDM call");
                return new HiuConsentApiResponse<object>(
                    false, 500, "Failed to obtain authorization token");
            }

            // Prepare fetch request
            var fetchRequest = new HiuConsentFetchRequest
            {
                ConsentId = consentId,
                PageNumber = 1,
                PageCount = 1
            };

            // Call ABDM API to fetch artefact
            var fetchUrl = $"{_settings.BaseUrl}/api/hiecm/consent/v3/fetch";

            using (var client = _httpClientFactory.CreateClient())
            {
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");
                client.DefaultRequestHeaders.Add("X-HIP-ID", consentRequest.HipId);

                var jsonContent = JsonSerializer.Serialize(fetchRequest, JsonOptions);
                var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");

                var response = await client.PostAsync(fetchUrl, content);

                if (response.IsSuccessStatusCode)
                {
                    _logger.LogInformation(
                        "Consent artefact fetch initiated | ConsentId: {ConsentId}",
                        consentId);

                    return new HiuConsentApiResponse<object>(
                        true, 200, "Artefact fetch initiated",
                        new { requestId, consentId });
                }
                else
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    _logger.LogError(
                        "Failed to fetch consent artefact | ConsentId: {ConsentId} | Error: {Error}",
                        consentId, errorContent);

                    return new HiuConsentApiResponse<object>(
                        false, (int)response.StatusCode, $"Failed to fetch artefact: {errorContent}");
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error fetching consent artefact | ConsentId: {ConsentId}",
                consentId);
            return new HiuConsentApiResponse<object>(
                false, 500, $"Error fetching artefact: {ex.Message}");
        }
    }

    public async Task<HiuConsentApiResponse<object>> ProcessConsentArtefactCallbackAsync(
        string consentId,
        ConsentArtefact? artefact,
        string responsePayload)
    {
        try
        {
            // Log callback
            var callbackLogEntity = new CallbackLogEntity
            {
                RequestId = Guid.NewGuid().ToString(),
                CallbackType = "ConsentArtefactCallback",
                RequestBody = responsePayload,
                TransactionId = consentId,
                AbhaAddress = null,
                ReceivedAtUtc = DateTime.UtcNow
            };
            await _callbackLogRepository.InsertCallbackLogAsync(callbackLogEntity);

            // Extract permission details from artefact
            DateTime? permissionFromUtc = artefact?.Permission?.DateRange?.From;
            DateTime? permissionToUtc = artefact?.Permission?.DateRange?.To;
            string? purposeCode = artefact?.Purpose?.Code;
            string? purposeText = artefact?.Purpose?.Text;
            string? accessMode = artefact?.Permission?.AccessMode;
            string? hiTypes = artefact?.HiTypes?.Count > 0 
                ? JsonSerializer.Serialize(artefact.HiTypes, JsonOptions) 
                : null;
            string? frequencyUnit = artefact?.Permission?.Frequency?.Unit;
            int? frequencyValue = artefact?.Permission?.Frequency?.Value;
            int? frequencyRepeats = artefact?.Permission?.Frequency?.Repeats;

            // Update database with artefact details
            var rowsAffected = await _repository.UpdateConsentArtefactAsync(
                consentId,
                permissionFromUtc,
                permissionToUtc,
                purposeCode,
                purposeText,
                accessMode,
                hiTypes,
                frequencyUnit,
                frequencyValue,
                frequencyRepeats,
                responsePayload);

            if (rowsAffected == 0)
            {
                _logger.LogWarning(
                    "Consent artefact callback: no matching consent found | ConsentId: {ConsentId}",
                    consentId);
                return new HiuConsentApiResponse<object>(
                    false, 404, "Consent not found");
            }

            _logger.LogInformation(
                "Consent artefact callback processed | ConsentId: {ConsentId}",
                consentId);

            return new HiuConsentApiResponse<object>(
                true, 202, "Consent artefact callback acknowledged");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error processing consent artefact callback | ConsentId: {ConsentId}",
                consentId);
            return new HiuConsentApiResponse<object>(
                false, 500, $"Error processing callback: {ex.Message}");
        }
    }

    public async Task<List<ConsentRequestSummary>> GetPendingRequestsAsync(string patientAbhaAddress)
    {
        try
        {
            var entities = await _repository.GetPendingRequestsAsync(patientAbhaAddress);
            return MapToSummaries(entities);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error retrieving pending requests | PatientAbha: {PatientAbha}",
                patientAbhaAddress);
            return [];
        }
    }

    public async Task<List<ConsentRequestSummary>> GetApprovedRequestsAsync(string patientAbhaAddress)
    {
        try
        {
            var entities = await _repository.GetApprovedRequestsAsync(patientAbhaAddress);
            return MapToSummaries(entities);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error retrieving approved requests | PatientAbha: {PatientAbha}",
                patientAbhaAddress);
            return [];
        }
    }

    public async Task<List<ConsentRequestSummary>> GetConsentRequestsByPatientAsync(
        string patientAbhaAddress,
        int pageNumber,
        int pageSize)
    {
        try
        {
            var entities = await _repository.GetConsentRequestsByPatientAsync(
                patientAbhaAddress, pageNumber, pageSize);
            return MapToSummaries(entities);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error retrieving consent requests | PatientAbha: {PatientAbha}",
                patientAbhaAddress);
            return [];
        }
    }

    public async Task<ConsentRequestSummary?> GetConsentRequestDetailsAsync(string consentRequestId)
    {
        try
        {
            var entity = await _repository.GetConsentByConsentRequestIdAsync(consentRequestId);
            return entity != null ? MapToSummary(entity) : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error retrieving consent request details | ConsentRequestId: {ConsentRequestId}",
                consentRequestId);
            return null;
        }
    }

    public async Task<ConsentRequestSummary?> GetConsentRequestByConsentIdAsync(string consentId)
    {
        try
        {
            var entity = await _repository.GetConsentByConsentIdAsync(consentId);
            return entity != null ? MapToSummary(entity) : null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error retrieving consent request by ConsentId | ConsentId: {ConsentId}",
                consentId);
            return null;
        }
    }

    /// <summary>
    /// Maps a single entity to summary.
    /// </summary>
    private static ConsentRequestSummary MapToSummary(ConsentRequestEntity entity)
    {
        var hiTypes = new List<string>();
        if (!string.IsNullOrEmpty(entity.HiTypesJson))
        {
            try
            {
                hiTypes = JsonSerializer.Deserialize<List<string>>(entity.HiTypesJson, JsonOptions) ?? [];
            }
            catch { }
        }

        return new ConsentRequestSummary
        {
            Id = entity.Id,
            RequestId = entity.RequestId,
            ConsentRequestId = entity.ConsentRequestId ?? string.Empty,
            ConsentId = entity.ConsentId,
            PatientAbhaAddress = entity.PatientAbhaAddress,
            HipId = entity.HipId,
            PurposeText = entity.PurposeText,
            Status = entity.Status,
            ArtefactFetched = entity.ArtefactFetched,
            CreatedAtUtc = entity.CreatedAtUtc,
            ApprovedAtUtc = entity.ApprovedAtUtc,
            RejectedAtUtc = entity.RejectedAtUtc,
            HiTypes = hiTypes
        };
    }

    /// <summary>
    /// Maps multiple entities to summaries.
    /// </summary>
    private static List<ConsentRequestSummary> MapToSummaries(List<ConsentRequestEntity> entities)
    {
        return entities.Select(MapToSummary).ToList();
    }
}
