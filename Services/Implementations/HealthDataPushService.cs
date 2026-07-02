using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Security.Cryptography;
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
    /// Implementation of health data push service for ABDM 6.3.5.
    /// Manages encryption, checksum generation, and data push to HIU.
    /// </summary>
    public sealed class HealthDataPushService : IHealthDataPushService
    {
        private readonly IAppLogger _logger;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IEncryptionService _encryptionService;
        private readonly IHealthInformationNotifyService _notifyService;
        private readonly AbdmGatewaySettings _settings;

        private static readonly JsonSerializerOptions s_jsonOptions = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = true
        };

        public HealthDataPushService(
            IAppLogger logger,
            IHttpClientFactory httpClientFactory,
            IEncryptionService encryptionService,
            IHealthInformationNotifyService notifyService,
            IOptions<AbdmGatewaySettings> settings)
        {
            _logger = logger;
            _httpClientFactory = httpClientFactory;
            _encryptionService = encryptionService;
            _notifyService = notifyService;
            _settings = settings.Value;
        }

        /// <summary>
        /// Pushes encrypted health data to HIU (6.3.5) and notifies CM (6.3.6).
        /// 
        /// Process:
        /// 1. Encrypt the FHIR bundle using provided key material
        /// 2. Calculate SHA-256 checksum of encrypted content
        /// 3. Build data push request with encrypted content and checksum
        /// 4. Send POST request to HIU dataPushUrl (6.3.5)
        /// 5. Handle response (202 Accepted expected)
        /// 6. Notify ABDM CM of transfer status (6.3.6)
        /// </summary>
        public async Task<ApiResponse<object>> PushHealthDataToHiuAsync(
            string transactionId,
            string dataPushUrl,
            string fhirBundleJson,
            KeyMaterial keyMaterial,
            string careContextReference,
            string accessToken,
            string consentId = "",
            string hipId = "")
        {
            try
            {
                // ========================================
                // STEP 1: VALIDATE MANDATORY INPUTS
                // ========================================
                if (string.IsNullOrWhiteSpace(transactionId))
                {
                    _logger.LogError("TransactionId is null or empty in PushHealthDataToHiuAsync");
                    throw new ArgumentException("TransactionId cannot be null or empty.", nameof(transactionId));
                }

                if (string.IsNullOrWhiteSpace(dataPushUrl))
                {
                    _logger.LogError("DataPushUrl is null or empty in PushHealthDataToHiuAsync");
                    throw new ArgumentException("DataPushUrl cannot be null or empty.", nameof(dataPushUrl));
                }

                if (string.IsNullOrWhiteSpace(fhirBundleJson))
                {
                    _logger.LogError("FhirBundleJson is null or empty in PushHealthDataToHiuAsync");
                    throw new ArgumentException("FhirBundleJson cannot be null or empty.", nameof(fhirBundleJson));
                }

                if (keyMaterial == null)
                {
                    _logger.LogError("KeyMaterial is null in PushHealthDataToHiuAsync");
                    throw new ArgumentNullException(nameof(keyMaterial), "KeyMaterial cannot be null.");
                }

                if (string.IsNullOrWhiteSpace(careContextReference))
                {
                    _logger.LogError("CareContextReference is null or empty in PushHealthDataToHiuAsync");
                    throw new ArgumentException("CareContextReference cannot be null or empty.", nameof(careContextReference));
                }

                if (string.IsNullOrWhiteSpace(accessToken))
                {
                    _logger.LogError("AccessToken is null or empty in PushHealthDataToHiuAsync");
                    throw new ArgumentException("AccessToken cannot be null or empty.", nameof(accessToken));
                }

                _logger.LogInformation(
                    "Starting health data push to HIU | TransactionId: {TransactionId} | DataPushUrl: {DataPushUrl}",
                    transactionId,
                    dataPushUrl);

                // ========================================
                // STEP 2: ENCRYPT FHIR BUNDLE
                // ========================================
                _logger.LogInformation(
                    "Encrypting FHIR bundle | TransactionId: {TransactionId}",
                    transactionId);

                var encryptedContent = await _encryptionService.EncryptAsync(fhirBundleJson, keyMaterial);

                if (string.IsNullOrWhiteSpace(encryptedContent))
                {
                    _logger.LogError(
                        "Failed to encrypt FHIR bundle - encrypted content is empty | TransactionId: {TransactionId}",
                        transactionId);
                    throw new InvalidOperationException("Encryption resulted in empty content.");
                }

                _logger.LogInformation(
                    "FHIR bundle encrypted successfully | TransactionId: {TransactionId} | EncryptedContentLength: {Length}",
                    transactionId,
                    encryptedContent.Length);

                // ========================================
                // STEP 3: CALCULATE CHECKSUM
                // ========================================
                _logger.LogInformation(
                    "Calculating SHA-256 checksum for encrypted content | TransactionId: {TransactionId}",
                    transactionId);

                var checksum = CalculateChecksum(encryptedContent);

                _logger.LogInformation(
                    "Checksum calculated successfully | TransactionId: {TransactionId} | Checksum: {Checksum}",
                    transactionId,
                    checksum);

                // ========================================
                // STEP 4: BUILD DATA PUSH REQUEST
                // ========================================
                _logger.LogInformation(
                    "Building health data push request | TransactionId: {TransactionId}",
                    transactionId);

                var dataPushRequest = new HealthDataPushRequest
                {
                    PageNumber = 1,
                    PageCount = 1, // Single page for now - can be extended for pagination
                    TransactionId = transactionId,
                    Entries = new List<HealthDataPushEntry>
                    {
                        new HealthDataPushEntry
                        {
                            Content = encryptedContent,
                            Media = "application/fhir+json",
                            Checksum = checksum,
                            CareContextReference = careContextReference
                        }
                    },
                    KeyMaterial = keyMaterial
                };

                var json = JsonSerializer.Serialize(dataPushRequest, s_jsonOptions);

                _logger.LogInformation(
                    "Data push request built successfully | TransactionId: {TransactionId} | PayloadLength: {PayloadLength}",
                    transactionId,
                    json.Length);

                _logger.LogDebug(
                    "Serialized data push request payload | TransactionId: {TransactionId} | Payload: {Payload}",
                    transactionId,
                    json);

                // ========================================
                // STEP 5: CREATE AUTHORIZED HTTP CLIENT
                // ========================================
                var client = _httpClientFactory.CreateClient();
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
                client.Timeout = TimeSpan.FromSeconds(_settings.TimeoutSeconds);

                // ========================================
                // STEP 6: SEND DATA PUSH REQUEST
                // ========================================
                _logger.LogInformation(
                    "Sending health data push to HIU | TransactionId: {TransactionId} | URL: {DataPushUrl}",
                    transactionId,
                    dataPushUrl);

                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync(dataPushUrl, content);

                var responseBody = await response.Content.ReadAsStringAsync();

                // ========================================
                // STEP 7: HANDLE RESPONSE
                // ========================================
                if (response.StatusCode == System.Net.HttpStatusCode.Accepted || // 202 Accepted is expected
                    response.IsSuccessStatusCode)
                {
                    _logger.LogInformation(
                        "Health data pushed to HIU successfully | TransactionId: {TransactionId} | StatusCode: {StatusCode}",
                        transactionId,
                        (int)response.StatusCode);

                    // ========================================
                    // STEP 8: SEND 6.3.6 NOTIFICATION TO ABDM CM
                    // ========================================
                    if (!string.IsNullOrWhiteSpace(consentId) && !string.IsNullOrWhiteSpace(hipId))
                    {
                        _logger.LogInformation(
                            "Sending 6.3.6 transfer status notification to ABDM CM | TransactionId: {TransactionId} | ConsentId: {ConsentId}",
                            transactionId,
                            consentId);

                        var notifyResult = await _notifyService.NotifyHealthInformationTransferStatusAsync(
                            consentId,
                            transactionId,
                            "TRANSFERRED",
                            new List<(string, string, string?)>
                            {
                                (careContextReference, "OK", "Health information transferred successfully")
                            },
                            hipId,
                            accessToken);

                        if (notifyResult.Success)
                        {
                            _logger.LogInformation(
                                "6.3.6 transfer status notification sent successfully | TransactionId: {TransactionId}",
                                transactionId);
                        }
                        else
                        {
                            _logger.LogError(
                                "Failed to send 6.3.6 transfer status notification | TransactionId: {TransactionId} | Error: {Error}",
                                transactionId,
                                notifyResult.Message);
                        }
                    }

                    return new ApiResponse<object>(
                        true,
                        (int)response.StatusCode,
                        "Health data pushed to HIU successfully",
                        new { transactionId, statusCode = (int)response.StatusCode }
                    );
                }

                // Handle unsuccessful response
                _logger.LogError(
                    "Failed to push health data to HIU | TransactionId: {TransactionId} | StatusCode: {StatusCode} | Response: {Response}",
                    transactionId,
                    (int)response.StatusCode,
                    responseBody);

                return new ApiResponse<object>(
                    false,
                    (int)response.StatusCode,
                    "Failed to push health data to HIU",
                    new { transactionId, statusCode = (int)response.StatusCode, error = responseBody }
                );
            }
            catch (HttpRequestException ex)
            {
                _logger.LogError(
                    ex,
                    "HTTP error while pushing health data to HIU | TransactionId: {TransactionId}",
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
                    "Timeout occurred while pushing health data to HIU | TransactionId: {TransactionId}",
                    transactionId);

                return new ApiResponse<object>(
                    false,
                    504,
                    "Request timeout while pushing health data to HIU",
                    null
                );
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Unexpected error while pushing health data to HIU | TransactionId: {TransactionId}",
                    transactionId);

                return new ApiResponse<object>(
                    false,
                    500,
                    $"Unexpected error: {ex.Message}",
                    null
                );
            }
        }

        /// <summary>
        /// Calculates SHA-256 checksum of encrypted content.
        /// Used for data integrity verification by HIU.
        /// </summary>
        public string CalculateChecksum(string encryptedContent)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(encryptedContent))
                {
                    throw new ArgumentException("Encrypted content cannot be null or empty.", nameof(encryptedContent));
                }

                using (var sha256 = SHA256.Create())
                {
                    var contentBytes = Encoding.UTF8.GetBytes(encryptedContent);
                    var checksumBytes = sha256.ComputeHash(contentBytes);
                    return BitConverter.ToString(checksumBytes).Replace("-", "").ToLower();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error calculating checksum for encrypted content");

                throw;
            }
        }
    }
}
