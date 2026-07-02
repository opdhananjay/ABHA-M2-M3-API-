# ABDM 6.3.6 Implementation - Architecture & Integration

## System Architecture Overview

```
┌─────────────────────────────────────────────────────────────────────────────┐
│                           ABDM Complete Data Flow                            │
└─────────────────────────────────────────────────────────────────────────────┘

        Patient ABHA Account
                 ↓
    ┌─────────────────────────┐
    │   ABDM Consent Manager  │
    │                         │
    │  (6.3.1 Notify)  ←←←←←←┤
    │  (6.3.6 Receive) ←←←←←←┤
    └────────┬────────────────┘
             │
             │ 6.3.3 (Request)
             ↓
    ┌──────────────────────────────┐      ┌──────────────────────────────┐
    │   HIP                        │      │   HIU                        │
    │ (Health Info Provider)       │      │ (Health Info User)           │
    │                              │      │                              │
    │ 6.3.2 Acknowledge ←→         │      │  6.3.3 Request Receives      │
    │ 6.3.4 Acknowledge ←→         │      │                              │
    │                              │      │                              │
    │ ProcessHealthInfoCallback    │      │  Waits for data at           │
    │   • Fetch FHIR data          │      │  dataPushUrl endpoint        │
    │   • Encrypt (6.3.5)          │      │                              │
    │   • Push to HIU              │      │                              │
    │   • Notify CM (6.3.6)        │      │                              │
    │     ↓ (sends notification)   │      │                              │
    │     └──────────────────→ RECEIVES DATA ←─ 6.3.5 POST (encrypted)    │
    │                         AT DATAPUSHURL   │                          │
    │                              │      │   │ Decrypt & Process        │
    │                              │      │   │ Notify CM (6.3.6) →       │
    │                              │      │                              │
    └──────────────────────────────┘      └──────────────────────────────┘
             ↑                                         ↑
             │        6.3.6 Notification              │ 6.3.6 Notification
             │        "TRANSFERRED"/"FAILED"          │ "RECEIVED"/"FAILED"
             │                                        │
             └────────────────────→ ←────────────────┘
                    [Back to ABDM CM]
```

---

## 6.3.5 & 6.3.6 Integration in HealthDataPushService

```
HealthDataPushService.PushHealthDataToHiuAsync()
├─ Step 1: Validate inputs
│   ├─ transactionId
│   ├─ dataPushUrl
│   ├─ fhirBundleJson
│   ├─ keyMaterial
│   ├─ careContextReference
│   ├─ accessToken
│   ├─ consentId (NEW - for 6.3.6)
│   └─ hipId (NEW - for 6.3.6)
│
├─ Step 2: Encrypt FHIR bundle
│   └─ EncryptionService.EncryptAsync()
│       [Uses ECDH key exchange]
│
├─ Step 3: Calculate SHA-256 checksum
│   └─ CalculateChecksum()
│
├─ Step 4: Build HealthDataPushRequest
│   └─ struct:
│       {
│         "transactionId": "...",
│         "entries": [
│           {
│             "content": "encrypted_data",
│             "media": "application/fhir+json",
│             "checksum": "sha256_hash",
│             "careContextReference": "..."
│           }
│         ],
│         "keyMaterial": { ... }
│       }
│
├─ Step 5: Create authorized HTTP client
│   ├─ Set Bearer token
│   ├─ Set timeout
│   └─ POST JSON to dataPushUrl
│
├─ Step 6: Send POST request (6.3.5)
│   ├─ POST to HIU dataPushUrl
│   └─ Expect 202 Accepted
│
├─ Step 7: Handle response
│   ├─ Success?
│   │   ├─ YES → Proceed to 6.3.6
│   │   └─ NO  → Return error
│   │
│   └─ [6.3.6 Notification Path]
│       ├─ Log success
│       ├─ IF consentId and hipId provided:
│       │   ├─ Call IHealthInformationNotifyService
│       │   └─ NotifyHealthInformationTransferStatusAsync()
│       │       │
│       │       ├─ Build HealthInformationNotifyRequest
│       │       │   {
│       │       │     "notification": {
│       │       │       "consentId": "...",
│       │       │       "transactionId": "...",
│       │       │       "doneAt": "2023-05-24T10:51:08.374Z",
│       │       │       "notifier": {
│       │       │         "type": "HIP",
│       │       │         "id": "HIP-HOSPITAL"
│       │       │       },
│       │       │       "statusNotification": {
│       │       │         "sessionStatus": "TRANSFERRED",
│       │       │         "hipId": "HIP-HOSPITAL",
│       │       │         "statusResponses": [
│       │       │           {
│       │       │             "careContextReference": "...",
│       │       │             "hiStatus": "OK",
│       │       │             "description": "..."
│       │       │           }
│       │       │         ]
│       │       │       }
│       │       │     }
│       │       │   }
│       │       │
│       │       ├─ POST to /api/hiecm/data-flow/v3/health-information/notify
│       │       ├─ Add headers:
│       │       │   REQUEST-ID: UUID
│       │       │   TIMESTAMP: ISO_DATETIME
│       │       │   X-CM-ID: CONSENT_MANAGER_ID
│       │       │   Authorization: Bearer token
│       │       │
│       │       └─ Expect 202 Accepted response
│       │
│       └─ Return success response
│
└─ Step 8: Return ApiResponse<object>
    ├─ Success: { success: true, data: { transactionId, statusCode } }
    └─ Error: { success: false, errorMessage: "..." }
```

---

## Class Diagram: Services & Models

```
┌─────────────────────────────────────────────────────────────────────┐
│                        Service Layer                                │
└─────────────────────────────────────────────────────────────────────┘

IHealthDataPushService
├─ Method: PushHealthDataToHiuAsync()
│   ├─ Input: (transactionId, dataPushUrl, fhirBundleJson, keyMaterial,
│   │           careContextReference, accessToken, consentId, hipId)
│   └─ Output: ApiResponse<object>
│
└─ Implementation: HealthDataPushService
    ├─ Dependencies:
    │   ├─ IAppLogger
    │   ├─ IHttpClientFactory
    │   ├─ IEncryptionService (for ECDH encryption)
    │   ├─ IHealthInformationNotifyService (NEW - for 6.3.6)
    │   └─ AbdmGatewaySettings
    │
    ├─ Public Method:
    │   └─ PushHealthDataToHiuAsync() [8 parameters]
    │       └─ Calls: _notifyService.NotifyHealthInformationTransferStatusAsync()
    │
    └─ Private Method:
        └─ CalculateChecksum() [SHA-256]


IHealthInformationNotifyService (NEW)
├─ Method 1: NotifyHealthInformationTransferStatusAsync()
│   ├─ Input: (consentId, transactionId, sessionStatus, 
│   │           careContextStatuses, hipId, accessToken)
│   └─ Output: ApiResponse<object>
│
├─ Method 2: NotifyHealthInformationReceiptStatusAsync()
│   ├─ Input: (consentId, transactionId, sessionStatus,
│   │           careContextStatuses, hiuId, accessToken)
│   └─ Output: ApiResponse<object>
│
└─ Implementation: HealthInformationNotifyService
    ├─ Dependencies:
    │   ├─ IAppLogger
    │   ├─ IHttpClientFactory
    │   └─ AbdmGatewaySettings
    │
    └─ Private Method:
        └─ SendNotificationToAbdmAsync() [Shared logic]
            └─ POST to ABDM CM with headers:
                ├─ REQUEST-ID
                ├─ TIMESTAMP
                ├─ X-CM-ID
                └─ Authorization: Bearer


┌─────────────────────────────────────────────────────────────────────┐
│                         Model Layer                                 │
└─────────────────────────────────────────────────────────────────────┘

HealthDataPushRequest (6.3.5)
├─ PageNumber: int
├─ PageCount: int
├─ TransactionId: string
├─ Entries: List<DataEntry>
│   └─ DataEntry
│       ├─ Content: string (encrypted)
│       ├─ Media: string ("application/fhir+json")
│       ├─ Checksum: string (SHA-256)
│       └─ CareContextReference: string
└─ KeyMaterial: KeyMaterial


HealthInformationNotifyRequest (6.3.6)
└─ Notification: HealthInfoNotification
    ├─ ConsentId: string
    ├─ TransactionId: string
    ├─ DoneAt: DateTime
    ├─ Notifier: NotifierInfo
    │   ├─ Type: string ("HIP" or "HIU")
    │   └─ Id: string
    └─ StatusNotification: StatusNotification
        ├─ SessionStatus: string ("TRANSFERRED"/"FAILED"/"RECEIVED")
        ├─ HipId: string (optional)
        └─ StatusResponses: List<StatusResponse>
            ├─ CareContextReference: string
            ├─ HiStatus: string ("OK"/"ERRORED")
            └─ Description: string (optional)
```

---

## Data Flow Timeline with Status Codes

```
Time    Actor       Action                              API      Status
────    ─────       ──────                              ───      ──────

T1      ABDM CM     Patient consents                    6.3.1    202
         ├→ HIP

T2      HIP         Acknowledges consent                6.3.2    200

T3      ABDM CM     Sends health info request           6.3.3    202
         ├→ HIP
         ├→ HIU (dataPushUrl provided)

T4      HIP         Acknowledges request                6.3.4    200

T5      HIP         FETCHES HEALTH DATA
        └─ Fetches FHIR bundle from EHR system
           Encrypted with HIU's public key (ECDH)

T6      HIP         Calculates SHA-256 checksum
        │ of encrypted content
        └─ Builds HealthDataPushRequest

T7      HIP         PUSHES DATA TO HIU                  6.3.5    202
        ├─ POST to dataPushUrl (encrypted)
        └─ Response: "Data received"

T8      HIP         NOTIFIES ABDM CM                    6.3.6    202
        │ Status: "TRANSFERRED"
        ├─ Per care context: "OK"
        └─ CM acknowledges: "Notification accepted"

T9      HIU         RECEIVES DATA
        ├─ Verifies checksum
        ├─ Decrypts with private key
        └─ Processes FHIR bundle

T10     HIU         NOTIFIES ABDM CM                    6.3.6    202
        │ Status: "RECEIVED"
        ├─ Per care context: "OK"
        └─ CM acknowledges: "Notification accepted"

T11     HIU         DATA AVAILABLE FOR PATIENT
        │ Patient can now access health data
        └─ Audit trail complete
```

---

## Configuration & Dependency Injection

### appsettings.json
```json
{
  "AbdmGatewaySettings": {
    "BaseUrl": "https://abdm-gateway",
    "CmId": "IN2810014366",
    "TimeoutSeconds": 30,
    "Endpoints": {
      "HealthInformationNotify": "https://abdm-gateway/api/hiecm/data-flow/v3/health-information/notify"
    }
  }
}
```

### ServiceCollectionExtensions.cs (Startup)
```csharp
services.AddScoped<IHealthDataPushService, HealthDataPushService>();
services.AddScoped<IHealthInformationNotifyService, HealthInformationNotifyService>();
services.AddScoped<IEncryptionService, EncryptionService>();
services.AddHttpClient();
```

### Usage in ConsentGrantService
```csharp
public class ConsentGrantService
{
    private readonly IHealthDataPushService _healthDataPushService;
    private readonly IHealthInformationNotifyService _notifyService;

    public ConsentGrantService(
        IHealthDataPushService healthDataPushService,
        IHealthInformationNotifyService notifyService)
    {
        _healthDataPushService = healthDataPushService;
        _notifyService = notifyService;
    }

    public async Task ProcessHealthInformationRequestCallbackAsync()
    {
        // ... steps 1-5 ...

        // Step 6: Push data (which triggers 6.3.6 notification)
        var pushResult = await _healthDataPushService.PushHealthDataToHiuAsync(
            transactionId,
            dataPushUrl,
            serializedFhirBundle,
            keyMaterial,
            careContextReference,
            accessToken,
            consentId,      // NEW parameter
            hipId);         // NEW parameter
    }
}
```

---

## Logging Strategy

All operations logged with context:

```csharp
// 6.3.5 Data Push
_logger.LogInformation(
    "Pushing health data to HIU | TransactionId: {TransactionId} | URL: {URL}",
    transactionId, dataPushUrl);

// 6.3.6 Notification
_logger.LogInformation(
    "Sending CM notification | TransactionId: {TransactionId} | Status: {Status}",
    transactionId, "TRANSFERRED");

// Error handling
_logger.LogError(
    ex,
    "Failed to push data | TransactionId: {TransactionId}",
    transactionId);
```

Logs captured in Output window → Build pane during execution.

---

## Testing Checklist

- [ ] 6.3.5 Push succeeds with 202 response
- [ ] Encryption/decryption works correctly
- [ ] Checksum calculation matches ABDM spec
- [ ] 6.3.6 Notification sent immediately after successful push
- [ ] 6.3.6 headers (REQUEST-ID, TIMESTAMP, X-CM-ID) present
- [ ] 6.3.6 body structure matches spec exactly
- [ ] Error cases handled: network timeout, invalid token, missing fields
- [ ] Logging captures all operations with transaction context
- [ ] consentId and hipId optional parameters work
- [ ] HIU receipt notification (6.3.6) also works

---

## Summary

**6.3.6 provides the callback mechanism** for both HIP and HIU to confirm data transfer operations to ABDM CM. It's automatically triggered after successful 6.3.5 data push, creating a complete audit trail of the health data exchange workflow.

Key benefit: **CM can track exactly what happened to patient data** at each step of the transfer process.
