# ABDM 6.3.6 - Health Information Notify API

## Overview

**ABDM 6.3.6** is the final step in the health data exchange workflow. This API allows both **HIP** (Health Information Provider) and **HIU** (Health Information User) to send status notifications back to the **Consent Manager (CM)** about the outcome of data transfer operations.

### Key Characteristics:
- **Direction**: HIP/HIU → ABDM CM (Callback)
- **HTTP Method**: POST
- **Endpoint**: `/api/hiecm/data-flow/v3/health-information/notify`
- **Response Code**: 202 Accepted
- **Authentication**: Bearer Token (JWT)

---

## When is 6.3.6 Called?

### HIP Notifications (After pushing data to HIU)
After HIP successfully pushes encrypted health data to HIU (step 6.3.5), HIP notifies CM:

```
Timeline: 6.3.1 → 6.3.2 → 6.3.3 → 6.3.4 → 6.3.5 (data push) → 6.3.6 (HIP notifies)
                                                 ↓
                                    HIP to HIU dataPushUrl
                                                 ↓
                                    HIU receives data
                                                 ↓
                                    HIU notifies CM (6.3.6)
```

### HIU Notifications (After receiving data from HIP)
After HIU successfully receives the encrypted health data, HIU also notifies CM about receipt status:

```
HIP Push → HIU Receives → HIU Notifies CM
```

---

## Request Structure (6.3.6)

### Headers (Required)
```
Authorization: Bearer {JWT_ACCESS_TOKEN}
REQUEST-ID: {UUID}           // Unique tracking ID
TIMESTAMP: {ISO_DATETIME}    // When request was initiated (ISO 8601 format)
X-CM-ID: {CM_IDENTIFIER}     // Consent Manager identifier (e.g., "IN2810014366")
Content-Type: application/json
```

### Request Body Structure

```json
{
  "notification": {
    "consentId": "97c3668e-49e3-4121-b2d3-1ca6d949cd8a",
    "transactionId": "e3472dad-86c5-42df-9afd-d7c13df2a564",
    "doneAt": "2023-05-24T10:51:08.374Z",
    "notifier": {
      "type": "HIP",                    // or "HIU"
      "id": "HIP-HOSPITAL"              // or HIU identifier
    },
    "statusNotification": {
      "sessionStatus": "TRANSFERRED",   // HIP: TRANSFERRED or FAILED
                                        // HIU: RECEIVED or FAILED
      "hipId": "HIP-HOSPITAL",
      "statusResponses": [
        {
          "careContextReference": "b18d2e56-c5d2-41d0-bbe9-32a8b7579f74",
          "hiStatus": "OK",             // HIP: OK or ERRORED
                                        // HIU: OK or ERRORED
          "description": "test care context"
        }
      ]
    }
  }
}
```

### Response (from ABDM CM)
```
HTTP 202 Accepted

{
  "status": "Notification is Accepted"
}
```

---

## C# Implementation Architecture

### 1. Models (in `Models/Request/DataFlowRequests.cs`)

```csharp
// Main request wrapper
public sealed class HealthInformationNotifyRequest
{
    public string Authorization { get; set; }
    public HealthInfoNotification? Notification { get; set; }
}

// Core notification object
public sealed class HealthInfoNotification
{
    public string ConsentId { get; set; }
    public string TransactionId { get; set; }
    public DateTime DoneAt { get; set; }
    public NotifierInfo? Notifier { get; set; }
    public StatusNotification? StatusNotification { get; set; }
}

// Identifies caller (HIP or HIU)
public sealed class NotifierInfo
{
    public string Type { get; set; }  // "HIP" or "HIU"
    public string Id { get; set; }
}

// Transfer status details
public sealed class StatusNotification
{
    public string SessionStatus { get; set; }  // TRANSFERRED, FAILED, RECEIVED
    public string HipId { get; set; }
    public List<StatusResponse> StatusResponses { get; set; }
}

// Per care context status
public sealed class StatusResponse
{
    public string CareContextReference { get; set; }
    public string HiStatus { get; set; }       // OK, DELIVERED, ERRORED
    public string Description { get; set; }
}
```

---

### 2. Service Interface (`Services/Interfaces/IHealthInformationNotifyService.cs`)

```csharp
public interface IHealthInformationNotifyService
{
    /// <summary>
    /// Notifies ABDM CM that HIP has transferred health data to HIU.
    /// Called after successful 6.3.5 data push.
    /// </summary>
    Task<ApiResponse<object>> NotifyHealthInformationTransferStatusAsync(
        string consentId,
        string transactionId,
        string hipId,
        List<CareContextStatus> careContextStatuses,
        string accessToken,
        string sessionStatus = "TRANSFERRED");

    /// <summary>
    /// Notifies ABDM CM that HIU has received health data from HIP.
    /// Called after successful data receipt by HIU.
    /// </summary>
    Task<ApiResponse<object>> NotifyHealthInformationReceiptStatusAsync(
        string consentId,
        string transactionId,
        string hiuId,
        List<CareContextStatus> careContextStatuses,
        string accessToken,
        string sessionStatus = "RECEIVED");
}

// Helper class for care context status
public sealed class CareContextStatus
{
    public string CareContextReference { get; set; }
    public string HiStatus { get; set; }
    public string? Description { get; set; }
}
```

---

### 3. Service Implementation (`Services/Implementations/HealthInformationNotifyService.cs`)

```csharp
public sealed class HealthInformationNotifyService : IHealthInformationNotifyService
{
    private readonly IAppLogger _logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AbdmGatewaySettings _settings;

    public async Task<ApiResponse<object>> NotifyHealthInformationTransferStatusAsync(
        string consentId,
        string transactionId,
        string hipId,
        List<CareContextStatus> careContextStatuses,
        string accessToken,
        string sessionStatus = "TRANSFERRED")
    {
        try
        {
            // 1. VALIDATE INPUTS
            ValidateInputs(consentId, transactionId, hipId, careContextStatuses, accessToken);

            _logger.LogInformation(
                "Notifying CM of health information transfer | ConsentId: {ConsentId} | TransactionId: {TransactionId}",
                consentId,
                transactionId);

            // 2. BUILD NOTIFICATION REQUEST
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
                Notification = new HealthInfoNotification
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
                }
            };

            // 3. SERIALIZE AND SEND
            var json = JsonSerializer.Serialize(notifyRequest, s_jsonOptions);
            var response = await SendNotificationAsync(json, accessToken);

            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation(
                    "CM notified of transfer successfully | ConsentId: {ConsentId}",
                    consentId);

                return new ApiResponse<object>(
                    true,
                    202,
                    "Notification sent to ABDM CM successfully",
                    new { consentId, transactionId }
                );
            }

            return HandleFailureResponse(response, consentId, transactionId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error notifying CM of transfer");
            return HandleException(ex);
        }
    }

    public async Task<ApiResponse<object>> NotifyHealthInformationReceiptStatusAsync(
        string consentId,
        string transactionId,
        string hiuId,
        List<CareContextStatus> careContextStatuses,
        string accessToken,
        string sessionStatus = "RECEIVED")
    {
        // Similar implementation for HIU notifications
        // sessionStatus options: "RECEIVED" or "FAILED"
        // Type in Notifier: "HIU"
    }
}
```

---

## Integration Flow (6.3.5 → 6.3.6)

### Step 1: HealthDataPushService calls 6.3.6
In `HealthDataPushService.PushHealthDataToHiuAsync()`:

```csharp
// After successful 6.3.5 data push
if (response.IsSuccessStatusCode)
{
    // Notify CM about transfer
    var careContextStatuses = new List<CareContextStatus>
    {
        new CareContextStatus
        {
            CareContextReference = careContextReference,
            HiStatus = "OK",
            Description = "Health information transferred successfully"
        }
    };

    var notifyResponse = await _notifyService.NotifyHealthInformationTransferStatusAsync(
        consentId,
        transactionId,
        hipId,
        careContextStatuses,
        accessToken);

    _logger.LogInformation(
        "6.3.6 Notification sent | Status: {Status}",
        notifyResponse.Success);

    return new ApiResponse<object>(true, 202, "Success", notifyResponse.Data);
}
```

### Step 2: Orchestration in ConsentGrantService
The `ConsentGrantService` orchestrates the complete flow:

```
ProcessHealthInformationRequestCallback()
    ↓
1. Validate inputs
2. Check consent status
3. Fetch health data
4. Convert to FHIR bundle
5. Encrypt health data
6. Call PushHealthDataToHiuAsync()  ← 6.3.5 (and triggers 6.3.6)
7. Get response
8. Log results
9. Update database
```

---

## Request/Response Headers

### Request Headers for 6.3.6 Call
```csharp
client.DefaultRequestHeaders.Add("REQUEST-ID", Guid.NewGuid().ToString());
client.DefaultRequestHeaders.Add("TIMESTAMP", DateTime.UtcNow.ToString("O"));
client.DefaultRequestHeaders.Add("X-CM-ID", _settings.CmId);  // From settings
client.DefaultRequestHeaders.Authorization = 
    new AuthenticationHeaderValue("Bearer", accessToken);
```

### Example Values
- **REQUEST-ID**: `18235d89-cb13-479d-ad71-7a57d5f669a8`
- **TIMESTAMP**: `2022-10-06T10:10:00.587Z`
- **X-CM-ID**: `IN2810014366`

---

## Status Codes and Meanings

### HIP Notifications
**Session Status Options:**
- `TRANSFERRED`: Data successfully pushed to HIU dataPushUrl
- `FAILED`: Data push failed (network error, invalid key, etc.)

**Care Context Status Options:**
- `OK`: Data for this care context transferred successfully
- `ERRORED`: Data for this care context failed to transfer

### HIU Notifications
**Session Status Options:**
- `RECEIVED`: Data successfully received and decrypted
- `FAILED`: Data reception failed (corrupt data, invalid checksum, etc.)

**Care Context Status Options:**
- `OK`: Care context data received and processed successfully
- `ERRORED`: Care context data reception/processing failed

---

## Error Handling

### Validation Errors
```csharp
if (string.IsNullOrWhiteSpace(consentId))
    throw new ArgumentException("ConsentId cannot be null or empty");

if (careContextStatuses == null || careContextStatuses.Count == 0)
    throw new ArgumentException("At least one care context status required");
```

### HTTP Errors
```csharp
if (!response.IsSuccessStatusCode)
{
    var responseBody = await response.Content.ReadAsStringAsync();
    _logger.LogError(
        "CM notification failed | Status: {StatusCode} | Response: {Response}",
        response.StatusCode,
        responseBody);

    return new ApiResponse<object>(false, (int)response.StatusCode, 
        "CM notification failed", null);
}
```

### Network Errors
```csharp
catch (HttpRequestException ex)
{
    _logger.LogError(ex, "HTTP error while notifying CM");
    return new ApiResponse<object>(false, 500, "HTTP error", null);
}
catch (TaskCanceledException ex)
{
    _logger.LogError(ex, "Timeout while notifying CM");
    return new ApiResponse<object>(false, 504, "Request timeout", null);
}
```

---

## Dependency Injection Setup

In `Extensions/ServiceCollectionExtensions.cs`:

```csharp
services.AddScoped<IHealthInformationNotifyService, HealthInformationNotifyService>();
```

This allows `HealthDataPushService` to inject and use the notify service:

```csharp
public HealthDataPushService(
    IAppLogger logger,
    IHttpClientFactory httpClientFactory,
    IEncryptionService encryptionService,
    IHealthInformationNotifyService notifyService,
    IOptions<AbdmGatewaySettings> settings)
{
    _notifyService = notifyService;
    // ...
}
```

---

## Configuration Settings

In `appsettings.json`:

```json
{
  "AbdmGatewaySettings": {
    "CmId": "IN2810014366",
    "NotifyUrl": "https://abdm-gateway/api/hiecm/data-flow/v3/health-information/notify",
    "TimeoutSeconds": 30,
    "DataPushUrl": "https://hiu-server/api/notification",
    "AccessToken": "eyJhbGciOiJSUzUxMiJ9..."
  }
}
```

---

## Logging & Monitoring

All 6.3.6 operations are logged with structured context:

```csharp
_logger.LogInformation(
    "Notifying CM of health information transfer | ConsentId: {ConsentId} | TransactionId: {TransactionId} | Status: {SessionStatus}",
    consentId,
    transactionId,
    sessionStatus);

_logger.LogInformation(
    "CM notified of transfer successfully | ConsentId: {ConsentId} | CareContextCount: {Count}",
    consentId,
    careContextStatuses.Count);

_logger.LogError(
    ex,
    "Failed to notify CM about transfer | ConsentId: {ConsentId}",
    consentId);
```

---

## Complete Workflow Timeline

```
Patient consents in ABDM → 6.3.1 Consent Notification
                              ↓
HIP receives consent → 6.3.2 Consent Acknowledgement
                              ↓
Patient initiates data request via HIU → 6.3.3 Health Info Request
                              ↓
HIP receives request → 6.3.4 Health Info Request Acknowledgement
                              ↓
HIP fetches FHIR data
HIP encrypts with HIU's public key
HIP calculates checksum
HIP POSTs to HIU dataPushUrl → 6.3.5 Health Data Push
                              ↓
HIP notifies CM: "I transferred the data" → 6.3.6 (HIP notification)
                              ↓
HIU receives encrypted data
HIU verifies checksum
HIU decrypts with private key
HIU notifies CM: "I received the data" → 6.3.6 (HIU notification)
                              ↓
[Data Exchange Complete]
```

---

## Testing Considerations

1. **Mock ABDM CM endpoint** to capture notification requests
2. **Verify header values** (REQUEST-ID, TIMESTAMP, X-CM-ID)
3. **Test failure scenarios**: Network timeouts, invalid tokens, missing care contexts
4. **Validate JSON structure** matches ABDM spec exactly
5. **Test both HIP and HIU notification paths**
6. **Monitor logs** for all 6 steps of the data exchange workflow

---

## References

- ABDM Data Flow Specification v2.0
- API Endpoint: `/api/hiecm/data-flow/v3/health-information/notify`
- Response Code: 202 Accepted
- Related APIs: 6.3.5 (Data Push), 6.3.1-6.3.4 (Request/Acknowledgement Flow)
