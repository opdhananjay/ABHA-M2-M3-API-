# ABDM 6.3.6 Implementation Guide - Step by Step

## What is ABDM 6.3.6?

**ABDM 6.3.6** is a **callback notification API** that HIP and HIU use to inform the ABDM Consent Manager about the status of health data transfers.

Think of it like an acknowledgment: 
- **HIP says**: "I successfully sent the encrypted health data to HIU"
- **HIU says**: "I successfully received the encrypted health data from HIP"

---

## Why is 6.3.6 Needed?

Without 6.3.6, the Consent Manager wouldn't know:
- Did the data actually reach HIU?
- Was the transfer successful or did it fail?
- Which care contexts failed?
- When exactly did the transfer happen?

**6.3.6 closes this communication loop.**

---

## When is 6.3.6 Called?

### Timeline

```
Patient Initiates Request
         ↓
HIP Receives Request
         ↓
HIP Encrypts Data with HIU's Public Key (6.3.5)
         ↓
HIP Pushes Encrypted Data to HIU's dataPushUrl (6.3.5)
         ↓
✓ HIP Notifies CM: "I pushed the data" (6.3.6) ← HIP NOTIFICATION
         ↓
HIU Receives Data at dataPushUrl
         ↓
HIU Verifies Checksum
         ↓
HIU Decrypts Data with Private Key
         ↓
✓ HIU Notifies CM: "I received the data" (6.3.6) ← HIU NOTIFICATION
         ↓
Data Available to Patient
```

---

## How It Works in Our Code

### 1. After Successful Data Push (6.3.5)

In `HealthDataPushService.cs`, after successfully POSTing encrypted data to HIU:

```csharp
// 6.3.5 Push was successful
if (response.IsSuccessStatusCode)
{
    // Prepare 6.3.6 notification
    var careContextStatuses = new List<CareContextStatus>
    {
        new CareContextStatus
        {
            CareContextReference = careContextReference,
            HiStatus = "OK",
            Description = "Health information transferred successfully"
        }
    };

    // Call 6.3.6 Notify Service
    var notifyResponse = await _notifyService
        .NotifyHealthInformationTransferStatusAsync(
            consentId,
            transactionId,
            hipId,
            careContextStatuses,
            accessToken);

    return notifyResponse;
}
```

### 2. Service Builds the Notification Request

`HealthInformationNotifyService.cs` constructs the notification:

```csharp
public async Task<ApiResponse<object>> 
    NotifyHealthInformationTransferStatusAsync(...)
{
    // Build the request body
    var notifyRequest = new HealthInformationNotifyRequest
    {
        Notification = new HealthInfoNotification
        {
            ConsentId = consentId,
            TransactionId = transactionId,
            DoneAt = DateTime.UtcNow,  // When transfer completed
            Notifier = new NotifierInfo
            {
                Type = "HIP",            // This is a HIP notification
                Id = hipId               // Which HIP is sending this
            },
            StatusNotification = new StatusNotification
            {
                SessionStatus = "TRANSFERRED",  // Success status
                HipId = hipId,
                StatusResponses = careContextStatuses
                    .Select(cc => new StatusResponse
                    {
                        CareContextReference = cc.CareContextReference,
                        HiStatus = cc.HiStatus,
                        Description = cc.Description
                    })
                    .ToList()
            }
        }
    };

    // Serialize to JSON
    var json = JsonSerializer.Serialize(notifyRequest);

    // Send to ABDM CM
    return await SendNotificationAsync(json, accessToken);
}
```

### 3. Send to ABDM Endpoint

```csharp
private async Task<HttpResponseMessage> SendNotificationAsync(
    string jsonBody, 
    string accessToken)
{
    var client = _httpClientFactory.CreateClient();

    // Add required headers
    client.DefaultRequestHeaders.Authorization = 
        new AuthenticationHeaderValue("Bearer", accessToken);
    client.DefaultRequestHeaders.Add("REQUEST-ID", Guid.NewGuid().ToString());
    client.DefaultRequestHeaders.Add("TIMESTAMP", 
        DateTime.UtcNow.ToString("O"));  // ISO 8601 format
    client.DefaultRequestHeaders.Add("X-CM-ID", _settings.CmId);

    // POST to ABDM CM endpoint
    var content = new StringContent(
        jsonBody, 
        Encoding.UTF8, 
        "application/json");

    var response = await client.PostAsync(
        "https://abdm-gateway/api/hiecm/data-flow/v3/health-information/notify",
        content);

    return response;  // Should be 202 Accepted
}
```

---

## Request Structure (What Gets Sent to ABDM)

### Headers

```
POST /api/hiecm/data-flow/v3/health-information/notify HTTP/1.1

Authorization: Bearer eyJhbGciOiJSUzUxMiJ9.eyJz...
REQUEST-ID: 18235d89-cb13-479d-ad71-7a57d5f669a8
TIMESTAMP: 2023-05-24T10:51:08.374Z
X-CM-ID: IN2810014366
Content-Type: application/json
```

### Body (HIP Notification - After Data Push)

```json
{
  "notification": {
    "consentId": "97c3668e-49e3-4121-b2d3-1ca6d949cd8a",
    "transactionId": "e3472dad-86c5-42df-9afd-d7c13df2a564",
    "doneAt": "2023-05-24T10:51:08.374Z",
    "notifier": {
      "type": "HIP",
      "id": "HIP-HOSPITAL"
    },
    "statusNotification": {
      "sessionStatus": "TRANSFERRED",        // Success!
      "hipId": "HIP-HOSPITAL",
      "statusResponses": [
        {
          "careContextReference": "b18d2e56-c5d2-41d0-bbe9-32a8b7579f74",
          "hiStatus": "OK",                  // Care context successful
          "description": "Health information transferred successfully"
        }
      ]
    }
  }
}
```

### Body (HIU Notification - After Data Receipt)

```json
{
  "notification": {
    "consentId": "97c3668e-49e3-4121-b2d3-1ca6d949cd8a",
    "transactionId": "e3472dad-86c5-42df-9afd-d7c13df2a564",
    "doneAt": "2023-05-24T10:51:10.500Z",    // A few seconds later
    "notifier": {
      "type": "HIU",                          // Now it's HIU
      "id": "HIU-CLINIC"
    },
    "statusNotification": {
      "sessionStatus": "RECEIVED",            // Success!
      "statusResponses": [
        {
          "careContextReference": "b18d2e56-c5d2-41d0-bbe9-32a8b7579f74",
          "hiStatus": "OK",                   // Care context received
          "description": "Health information received and decrypted"
        }
      ]
    }
  }
}
```

### Response from ABDM CM

```
HTTP 202 Accepted

{
  "status": "Notification is Accepted"
}
```

---

## Key Fields Explained

### Notification Object

| Field | Purpose | Example |
|-------|---------|---------|
| `consentId` | Links back to patient consent | UUID |
| `transactionId` | Links back to health info request | UUID |
| `doneAt` | When transfer completed | ISO timestamp |
| `notifier` | Who is sending (HIP or HIU) | `{ "type": "HIP", "id": "HIP-ID" }` |
| `statusNotification` | Transfer status details | See below |

### StatusNotification Object

| Field | Purpose | Values |
|-------|---------|--------|
| `sessionStatus` | Overall transfer result | `TRANSFERRED`, `FAILED`, `RECEIVED` |
| `hipId` | Which HIP (for HIP notifications) | HIP identifier |
| `statusResponses` | Per care context results | List of StatusResponse |

### StatusResponse Object (Per Care Context)

| Field | Purpose | Values |
|-------|---------|--------|
| `careContextReference` | Which care context | Care context ID |
| `hiStatus` | Status for this context | `OK`, `ERRORED` |
| `description` | Optional detail message | Any string |

---

## Failure Scenarios

### HIP Failure (6.3.6 with FAILED status)

When HIP couldn't push data:

```json
{
  "notification": {
    "consentId": "...",
    "transactionId": "...",
    "doneAt": "2023-05-24T10:51:08.374Z",
    "notifier": { "type": "HIP", "id": "HIP-HOSPITAL" },
    "statusNotification": {
      "sessionStatus": "FAILED",           // ← FAILED
      "hipId": "HIP-HOSPITAL",
      "statusResponses": [
        {
          "careContextReference": "...",
          "hiStatus": "ERRORED",           // ← ERRORED
          "description": "Network timeout while pushing data"
        }
      ]
    }
  }
}
```

### HIU Failure (6.3.6 with FAILED status)

When HIU couldn't receive or decrypt:

```json
{
  "notification": {
    "consentId": "...",
    "transactionId": "...",
    "doneAt": "2023-05-24T10:51:10.500Z",
    "notifier": { "type": "HIU", "id": "HIU-CLINIC" },
    "statusNotification": {
      "sessionStatus": "FAILED",           // ← FAILED
      "statusResponses": [
        {
          "careContextReference": "...",
          "hiStatus": "ERRORED",           // ← ERRORED
          "description": "Checksum mismatch - data corruption detected"
        }
      ]
    }
  }
}
```

---

## Code Integration Points

### 1. HealthDataPushService (Handles both 6.3.5 and 6.3.6)

**File**: `Services/Implementations/HealthDataPushService.cs`

```csharp
public async Task<ApiResponse<object>> PushHealthDataToHiuAsync(
    string transactionId,
    string dataPushUrl,
    string fhirBundleJson,
    KeyMaterial keyMaterial,
    string careContextReference,
    string accessToken,
    string consentId = "",      // NEW - for 6.3.6
    string hipId = "")          // NEW - for 6.3.6
{
    // ... 6.3.5 Push logic ...

    if (response.IsSuccessStatusCode)
    {
        // AUTO-TRIGGER 6.3.6
        await _notifyService.NotifyHealthInformationTransferStatusAsync(...);
    }
}
```

### 2. HealthInformationNotifyService (Handles 6.3.6)

**File**: `Services/Implementations/HealthInformationNotifyService.cs`

```csharp
public async Task<ApiResponse<object>> 
    NotifyHealthInformationTransferStatusAsync(
        string consentId,
        string transactionId,
        string hipId,
        List<CareContextStatus> careContextStatuses,
        string accessToken,
        string sessionStatus = "TRANSFERRED")
{
    // Build and send notification
}

public async Task<ApiResponse<object>> 
    NotifyHealthInformationReceiptStatusAsync(
        string consentId,
        string transactionId,
        string hiuId,
        List<CareContextStatus> careContextStatuses,
        string accessToken,
        string sessionStatus = "RECEIVED")
{
    // Build and send notification (HIU variant)
}
```

### 3. Orchestrator (ConsentGrantService)

**File**: `Services/Implementations/ConsentGrantService.cs`

Calls `PushHealthDataToHiuAsync()` with all 8 parameters:

```csharp
var pushResult = await _healthDataPushService.PushHealthDataToHiuAsync(
    transactionId,
    dataPushUrl,
    serializedFhirBundle,
    keyMaterial,
    careContextReference,
    accessToken,
    consentId,      // NEW
    hipId           // NEW
);
```

---

## Testing 6.3.6 in Isolation

### Unit Test Example

```csharp
[Test]
public async Task NotifyHealthInformationTransfer_Success()
{
    // Arrange
    var mockHttpClient = new Mock<IHttpClientFactory>();
    var mockLogger = new Mock<IAppLogger>();
    var service = new HealthInformationNotifyService(
        mockLogger.Object,
        mockHttpClient.Object,
        settings);

    var careContextStatuses = new List<CareContextStatus>
    {
        new CareContextStatus
        {
            CareContextReference = "ref123",
            HiStatus = "OK"
        }
    };

    // Act
    var result = await service.NotifyHealthInformationTransferStatusAsync(
        "consent-id",
        "txn-id",
        "HIP-001",
        careContextStatuses,
        "token");

    // Assert
    Assert.IsTrue(result.Success);
    Assert.AreEqual(202, result.StatusCode);
}
```

---

## Configuration Required

### appsettings.json

```json
{
  "AbdmGatewaySettings": {
    "CmId": "IN2810014366",
    "TimeoutSeconds": 30
  }
}
```

### Dependency Injection (Startup)

```csharp
services.AddScoped<IHealthInformationNotifyService, 
    HealthInformationNotifyService>();
```

---

## Logging Output

When 6.3.6 is executed, you'll see logs like:

```
[INF] Notifying CM of health information transfer | ConsentId: 97c3668e-49e3-4121-b2d3-1ca6d949cd8a | TransactionId: e3472dad-86c5-42df-9afd-d7c13df2a564

[INF] Sending health data notification to ABDM CM | TransactionId: e3472dad-86c5-42df-9afd-d7c13df2a564 | NotificationUrl: https://abdm-gateway/api/hiecm/data-flow/v3/health-information/notify

[INF] CM notified of transfer successfully | ConsentId: 97c3668e-49e3-4121-b2d3-1ca6d949cd8a | StatusCode: 202
```

---

## Summary

1. **6.3.6 is a callback** from HIP/HIU to ABDM CM
2. **Called after 6.3.5 data push** or data receipt
3. **Reports status**: TRANSFERRED/FAILED (HIP) or RECEIVED/FAILED (HIU)
4. **Per care context status**: OK or ERRORED
5. **Provides audit trail** of data transfer
6. **Automatically triggered** after successful push
7. **Response expected**: 202 Accepted from ABDM CM

The implementation is **complete** and **integrated** with your existing codebase!
