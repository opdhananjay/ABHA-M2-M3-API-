# ABDM 6.3.6 - Quick Reference

## What is 6.3.6?

**6.3.6 Health Information Notify API** is the callback mechanism where HIP and HIU send status notifications to the ABDM Consent Manager about health data transfer operations.

---

## Key Points

### Who Calls It?
- **HIP**: After pushing encrypted data to HIU (step 6.3.5)
- **HIU**: After receiving and processing the data from HIP

### What Does It Do?
- **HIP reports**: "I have transferred the health data" with status `TRANSFERRED` or `FAILED`
- **HIU reports**: "I have received the health data" with status `RECEIVED` or `FAILED`
- Per care context, it reports: `OK` (success) or `ERRORED` (failure)

### HTTP Details
```
POST /api/hiecm/data-flow/v3/health-information/notify
Response: 202 Accepted
```

### Required Headers
```
Authorization: Bearer {JWT_TOKEN}
REQUEST-ID: {UUID}
TIMESTAMP: {ISO_8601_DATETIME}
X-CM-ID: {CONSENT_MANAGER_ID}
```

---

## Implementation Summary

### Models (Already in codebase)
- `HealthInformationNotifyRequest` - Main wrapper
- `HealthInfoNotification` - Notification details
- `StatusNotification` - Transfer status info
- `StatusResponse` - Per care context status

### Service Layer
```
IHealthInformationNotifyService
└─ HealthInformationNotifyService
   ├─ NotifyHealthInformationTransferStatusAsync()  [HIP notification]
   └─ NotifyHealthInformationReceiptStatusAsync()   [HIU notification]
```

### Integration Point
**HealthDataPushService** (6.3.5) → **IHealthInformationNotifyService** (6.3.6)

After successful data push to HIU, automatically calls 6.3.6 to notify CM.

---

## Request Body Example (HIP)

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
      "sessionStatus": "TRANSFERRED",
      "hipId": "HIP-HOSPITAL",
      "statusResponses": [
        {
          "careContextReference": "b18d2e56-c5d2-41d0-bbe9-32a8b7579f74",
          "hiStatus": "OK",
          "description": "Data transferred successfully"
        }
      ]
    }
  }
}
```

---

## Request Body Example (HIU)

```json
{
  "notification": {
    "consentId": "97c3668e-49e3-4121-b2d3-1ca6d949cd8a",
    "transactionId": "e3472dad-86c5-42df-9afd-d7c13df2a564",
    "doneAt": "2023-05-24T10:51:08.374Z",
    "notifier": {
      "type": "HIU",
      "id": "HIU-CLINIC"
    },
    "statusNotification": {
      "sessionStatus": "RECEIVED",
      "statusResponses": [
        {
          "careContextReference": "b18d2e56-c5d2-41d0-bbe9-32a8b7579f74",
          "hiStatus": "OK",
          "description": "Data received and decrypted"
        }
      ]
    }
  }
}
```

---

## Response from ABDM CM

```
HTTP 202 Accepted

{
  "status": "Notification is Accepted"
}
```

---

## Session Status Values

### HIP (After Data Push)
- `TRANSFERRED` - Data successfully pushed to HIU dataPushUrl
- `FAILED` - Data push operation failed

### HIU (After Data Receipt)
- `RECEIVED` - Data successfully received and processed
- `FAILED` - Data reception/processing failed

---

## Care Context Status Values

### Both HIP and HIU
- `OK` - Care context processed successfully
- `ERRORED` - Care context processing failed

---

## Code Usage Example

```csharp
// In HealthDataPushService after successful push to HIU
var careContextStatuses = new List<CareContextStatus>
{
    new CareContextStatus
    {
        CareContextReference = "b18d2e56-c5d2-41d0-bbe9-32a8b7579f74",
        HiStatus = "OK",
        Description = "Health information transferred successfully"
    }
};

var notifyResponse = await _notifyService.NotifyHealthInformationTransferStatusAsync(
    consentId,
    transactionId,
    hipId,
    careContextStatuses,
    accessToken,
    sessionStatus: "TRANSFERRED");
```

---

## Error Handling

- **Invalid inputs**: ArgumentException thrown and logged
- **HTTP errors**: Caught as HttpRequestException, logged, returns error response
- **Timeouts**: Caught as TaskCanceledException, returns 504 error
- **Other errors**: Generic exception handler returns 500 error

All errors are logged with transaction context for debugging.

---

## Complete Data Exchange Flow

```
6.3.1 Consent Notification
        ↓
6.3.2 Consent Acknowledgement
        ↓
6.3.3 Health Info Request
        ↓
6.3.4 Health Info Request Acknowledgement
        ↓
6.3.5 Health Data Push (HIP → HIU)
        ↓
6.3.6 Transfer Notification (HIP → CM)
        ↓
6.3.6 Receipt Notification (HIU → CM)
        ↓
[Exchange Complete - Data available to HIU]
```

---

## Key Characteristics

✅ **Asynchronous**: Data transfer is decoupled from notification  
✅ **Reliable**: Both HIP and HIU confirm receipt independently  
✅ **Auditable**: Every step logged with transaction ID  
✅ **Encrypted**: ECDH encryption used in 6.3.5 before any notification  
✅ **Status-driven**: CM can track exact transfer status per care context  

---

## Security

- JWT Bearer token required
- REQUEST-ID prevents replay attacks
- TIMESTAMP enables time-based validation
- X-CM-ID identifies the Consent Manager
- All communication over HTTPS
