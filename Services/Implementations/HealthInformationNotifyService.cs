using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using WEBABDMM2API.Helpers;
using WEBABDMM2API.Logging;
using WEBABDMM2API.Models.Configuration;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Services.Implementations
{
    /// <summary>
    /// Implementation of health information notify service for ABDM 6.3.6
    /// Sends data transfer/receipt status notifications to Consent Manager
    /// </summary>
    public sealed class HealthInformationNotifyService : IHealthInformationNotifyService
    {
        private readonly IAppLogger _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly AbdmGatewaySettings _settings;

        private static readonly JsonSerializerOptions s_jsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        public HealthInformationNotifyService(
            IAppLogger logger,
            IHttpClientFactory httpClientFactory,
            IOptions<AbdmGatewaySettings> settings)
        {
            _logger = logger;
            _httpClientFactory = httpClientFactory;
            _settings = settings.Value;
        }

        /// <summary>
        /// Notifies ABDM CM that HIP has completed data transfer (6.3.6)
        /// 
        /// Called by HIP after pushing data to HIU via 6.3.5
        /// Indicates whether data transfer was successful or failed
        /// </summary>
        public async Task<ApiResponse<object>> NotifyHealthInformationTransferStatusAsync(
            string consentId,
            string transactionId,
            string sessionStatus,
            List<(string CareContextReference, string HiStatus, string? Description)> careContextStatuses,
            string hipId,
            string accessToken)
        {
            try
            {
                // ========================================
                // STEP 1: VALIDATE MANDATORY INPUTS
                // ========================================
                if (string.IsNullOrWhiteSpace(consentId))
                {
                    _logger.LogError("ConsentId is null or empty in NotifyHealthInformationTransferStatusAsync");
                    throw new ArgumentException("ConsentId cannot be null or empty.", nameof(consentId));
                }

                if (string.IsNullOrWhiteSpace(transactionId))
                {
                    _logger.LogError("TransactionId is null or empty in NotifyHealthInformationTransferStatusAsync");
                    throw new ArgumentException("TransactionId cannot be null or empty.", nameof(transactionId));
                }

                if (string.IsNullOrWhiteSpace(sessionStatus))
                {
                    _logger.LogError("SessionStatus is null or empty in NotifyHealthInformationTransferStatusAsync");
                    throw new ArgumentException("SessionStatus cannot be null or empty.", nameof(sessionStatus));
                }

                if (careContextStatuses == null || careContextStatuses.Count == 0)
                {
                    _logger.LogError("CareContextStatuses is null or empty in NotifyHealthInformationTransferStatusAsync");
                    throw new ArgumentException("CareContextStatuses cannot be null or empty.", nameof(careContextStatuses));
                }

                if (string.IsNullOrWhiteSpace(hipId))
                {
                    _logger.LogError("HipId is null or empty in NotifyHealthInformationTransferStatusAsync");
                    throw new ArgumentException("HipId cannot be null or empty.", nameof(hipId));
                }

                if (string.IsNullOrWhiteSpace(accessToken))
                {
                    _logger.LogError("AccessToken is null or empty in NotifyHealthInformationTransferStatusAsync");
                    throw new ArgumentException("AccessToken cannot be null or empty.", nameof(accessToken));
                }

                // Validate session status for HIP
                if (!sessionStatus.Equals("TRANSFERRED", StringComparison.OrdinalIgnoreCase) &&
                    !sessionStatus.Equals("FAILED", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogError(
                        "Invalid sessionStatus for HIP | Status: {Status} | Expected: TRANSFERRED or FAILED",
                        sessionStatus);
                    throw new ArgumentException(
                        "SessionStatus for HIP must be TRANSFERRED or FAILED",
                        nameof(sessionStatus));
                }

                _logger.LogInformation(
                    "Starting health information transfer status notification | TransactionId: {TransactionId} | ConsentId: {ConsentId} | SessionStatus: {SessionStatus}",
                    transactionId,
                    consentId,
                    sessionStatus);

                // ========================================
                // STEP 2: BUILD NOTIFICATION REQUEST
                // ========================================
                var statusResponses = careContextStatuses
                    .Select(cc => new StatusResponse
                    {
                        CareContextReference = cc.CareContextReference,
                        HiStatus = cc.HiStatus,
                        Description = cc.Description ?? string.Empty
                    })
                    .ToList();

                var notifyRequest = new HealthInformationNotifyRequest
                {
                    ConsentId = consentId,
                    TransactionId = transactionId,
                    DoneAt = DateTime.UtcNow,
                    Notifier = new NotifierInfo
                    {
                        Type = "HIP",
                        Id = hipId
                    },
                    StatusNotification = new StatusNotification
                    {
                        SessionStatus = sessionStatus,
                        HipId = hipId,
                        StatusResponses = statusResponses
                    }
                };

                var json = JsonSerializer.Serialize(notifyRequest, s_jsonOptions);

                _logger.LogInformation(
                    "Health information transfer status notification built | TransactionId: {TransactionId} | CareContextCount: {Count}",
                    transactionId,
                    statusResponses.Count);

                // ========================================
                // STEP 3: SEND NOTIFICATION TO ABDM CM
                // ========================================
                return await SendNotificationToAbdmAsync(
                    transactionId,
                    consentId,
                    json,
                    accessToken,
                    "HIP Transfer");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error sending health information transfer status notification | TransactionId: {TransactionId} | ConsentId: {ConsentId}",
                    transactionId,
                    consentId);

                return new ApiResponse<object>(
                    false,
                    500,
                    $"Error: {ex.Message}",
                    null
                );
            }
        }

        /// <summary>
        /// Notifies ABDM CM that HIU has received data (6.3.6)
        /// 
        /// Called by HIU after receiving data from HIP via 6.3.5
        /// Indicates whether data receipt was successful or failed
        /// </summary>
        public async Task<ApiResponse<object>> NotifyHealthInformationReceiptStatusAsync(
            string consentId,
            string transactionId,
            string sessionStatus,
            List<(string CareContextReference, string HiStatus, string? Description)> careContextStatuses,
            string hiuId,
            string accessToken)
        {
            try
            {
                // ========================================
                // STEP 1: VALIDATE MANDATORY INPUTS
                // ========================================
                if (string.IsNullOrWhiteSpace(consentId))
                {
                    _logger.LogError("ConsentId is null or empty in NotifyHealthInformationReceiptStatusAsync");
                    throw new ArgumentException("ConsentId cannot be null or empty.", nameof(consentId));
                }

                if (string.IsNullOrWhiteSpace(transactionId))
                {
                    _logger.LogError("TransactionId is null or empty in NotifyHealthInformationReceiptStatusAsync");
                    throw new ArgumentException("TransactionId cannot be null or empty.", nameof(transactionId));
                }

                if (string.IsNullOrWhiteSpace(sessionStatus))
                {
                    _logger.LogError("SessionStatus is null or empty in NotifyHealthInformationReceiptStatusAsync");
                    throw new ArgumentException("SessionStatus cannot be null or empty.", nameof(sessionStatus));
                }

                if (careContextStatuses == null || careContextStatuses.Count == 0)
                {
                    _logger.LogError("CareContextStatuses is null or empty in NotifyHealthInformationReceiptStatusAsync");
                    throw new ArgumentException("CareContextStatuses cannot be null or empty.", nameof(careContextStatuses));
                }

                if (string.IsNullOrWhiteSpace(hiuId))
                {
                    _logger.LogError("HiuId is null or empty in NotifyHealthInformationReceiptStatusAsync");
                    throw new ArgumentException("HiuId cannot be null or empty.", nameof(hiuId));
                }

                if (string.IsNullOrWhiteSpace(accessToken))
                {
                    _logger.LogError("AccessToken is null or empty in NotifyHealthInformationReceiptStatusAsync");
                    throw new ArgumentException("AccessToken cannot be null or empty.", nameof(accessToken));
                }

                // Validate session status for HIU
                if (!sessionStatus.Equals("RECEIVED", StringComparison.OrdinalIgnoreCase) &&
                    !sessionStatus.Equals("FAILED", StringComparison.OrdinalIgnoreCase))
                {
                    _logger.LogError(
                        "Invalid sessionStatus for HIU | Status: {Status} | Expected: RECEIVED or FAILED",
                        sessionStatus);
                    throw new ArgumentException(
                        "SessionStatus for HIU must be RECEIVED or FAILED",
                        nameof(sessionStatus));
                }

                _logger.LogInformation(
                    "Starting health information receipt status notification | TransactionId: {TransactionId} | ConsentId: {ConsentId} | SessionStatus: {SessionStatus}",
                    transactionId,
                    consentId,
                    sessionStatus);

                // ========================================
                // STEP 2: BUILD NOTIFICATION REQUEST
                // ========================================
                var statusResponses = careContextStatuses
                    .Select(cc => new StatusResponse
                    {
                        CareContextReference = cc.CareContextReference,
                        HiStatus = cc.HiStatus,
                        Description = cc.Description ?? string.Empty
                    })
                    .ToList();

                var notifyRequest = new HealthInformationNotifyRequest
                {
                    ConsentId = consentId,
                    TransactionId = transactionId,
                    DoneAt = DateTime.UtcNow,
                    Notifier = new NotifierInfo
                    {
                        Type = "HIU",
                        Id = hiuId
                    },
                    StatusNotification = new StatusNotification
                    {
                        SessionStatus = sessionStatus,
                        StatusResponses = statusResponses
                    }
                };

                var json = JsonSerializer.Serialize(notifyRequest, s_jsonOptions);

                _logger.LogInformation(
                    "Health information receipt status notification built | TransactionId: {TransactionId} | CareContextCount: {Count}",
                    transactionId,
                    statusResponses.Count);

                // ========================================
                // STEP 3: SEND NOTIFICATION TO ABDM CM
                // ========================================
                return await SendNotificationToAbdmAsync(
                    transactionId,
                    consentId,
                    json,
                    accessToken,
                    "HIU Receipt");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error sending health information receipt status notification | TransactionId: {TransactionId} | ConsentId: {ConsentId}",
                    transactionId,
                    consentId);

                return new ApiResponse<object>(
                    false,
                    500,
                    $"Error: {ex.Message}",
                    null
                );
            }
        }

        /// <summary>
        /// Common method to send notification to ABDM CM (6.3.6)
        /// </summary>
        private async Task<ApiResponse<object>> SendNotificationToAbdmAsync(
            string transactionId,
            string consentId,
            string jsonPayload,
            string accessToken,
            string notificationType)
        {
            try
            {
                // ========================================
                // STEP 1: CREATE AUTHORIZED HTTP CLIENT
                // ========================================
                var client = _httpClientFactory.CreateClient("AbdmGateway");
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
                client.Timeout = TimeSpan.FromSeconds(_settings.TimeoutSeconds);

                // Add required headers for 6.3.6
                var requestId = Guid.NewGuid().ToString();
                client.DefaultRequestHeaders.Add("REQUEST-ID", requestId);
                client.DefaultRequestHeaders.Add("TIMESTAMP", DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"));
                client.DefaultRequestHeaders.Add("X-CM-ID", _settings.XCmId ?? "IN2810014366");

                // ========================================
                // STEP 2: SEND NOTIFICATION REQUEST
                // ========================================
                _logger.LogInformation(
                    "Sending {NotificationType} notification to ABDM CM | TransactionId: {TransactionId} | ConsentId: {ConsentId} | Endpoint: {Endpoint}",
                    notificationType,
                    transactionId,
                    consentId,
                    _settings.Endpoints.HealthInformationNotify);

                var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(
                    _settings.Endpoints.HealthInformationNotify,
                    content);

                var responseBody = await response.Content.ReadAsStringAsync();

                // ========================================
                // STEP 3: HANDLE RESPONSE
                // ========================================
                if (response.StatusCode == System.Net.HttpStatusCode.Accepted || // 202 Accepted
                    response.IsSuccessStatusCode)
                {
                    _logger.LogInformation(
                        "{NotificationType} notification sent successfully to ABDM CM | TransactionId: {TransactionId} | ConsentId: {ConsentId} | StatusCode: {StatusCode}",
                        notificationType,
                        transactionId,
                        consentId,
                        (int)response.StatusCode);

                    return new ApiResponse<object>(
                        true,
                        (int)response.StatusCode,
                        $"{notificationType} notification sent successfully",
                        new { transactionId, consentId, statusCode = (int)response.StatusCode }
                    );
                }

                // Handle unsuccessful response
                _logger.LogError(
                    "Failed to send {NotificationType} notification to ABDM CM | TransactionId: {TransactionId} | ConsentId: {ConsentId} | StatusCode: {StatusCode} | Response: {Response}",
                    notificationType,
                    transactionId,
                    consentId,
                    (int)response.StatusCode,
                    responseBody);

                return new ApiResponse<object>(
                    false,
                    (int)response.StatusCode,
                    $"Failed to send {notificationType} notification",
                    new { transactionId, consentId, statusCode = (int)response.StatusCode, error = responseBody }
                );
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(
                    ex,
                    "HTTP error while sending {NotificationType} notification to ABDM CM | TransactionId: {TransactionId}",
                    notificationType,
                    transactionId);

                return new ApiResponse<object>(
                    false,
                    500,
                    $"HTTP error: {ex.Message}",
                    null
                );
            }
            catch (TaskCanceledException ex)
            {
                _logger.LogError(
                    ex,
                    "Timeout occurred while sending {NotificationType} notification to ABDM CM | TransactionId: {TransactionId}",
                    notificationType,
                    transactionId);

                return new ApiResponse<object>(
                    false,
                    504,
                    "Request timeout",
                    null
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error while sending {NotificationType} notification to ABDM CM | TransactionId: {TransactionId}",
                    notificationType,
                    transactionId);

                return new ApiResponse<object>(
                    false,
                    500,
                    $"Unexpected error: {ex.Message}",
                    null
                );
            }
        }
    }
}
