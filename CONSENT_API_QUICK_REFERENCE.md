# Consent API - Quick Reference

## What Was Implemented

✅ **Two new consent APIs** for ABDM compliance:
1. **Consent Notify** - Callback when consent is APPROVED/REVOKED
2. **Consent On-Notify** - HIP response to consent notification

---

## API Endpoints

| API | URL | Method | Status |
|-----|-----|--------|--------|
| Consent Notify | `/api/v3/consent/request/hip/notify` | POST | 202 |
| Consent On-Notify | `/api/hiecm/consent/v3/request/hip/on-notify` | POST | 202 |

---

## Files Created

### 1. Models/Request/ConsentRequests.cs
Contains request models:
- `ConsentHipNotifyRequest` - Main consent notification
- `ConsentHipOnNotifyRequest` - HIP's response
- Supporting classes: `PatientInfo`, `Purpose`, `Permission`, etc.

### 2. Models/Response/ConsentResponses.cs
Contains response models:
- `ConsentHipNotifyResponse`
- `ConsentHipOnNotifyResponse`

### 3. Controllers/Callback/ConsentCallbackController.cs
Contains both API endpoints:
- `NotifyConsentRequest()` - Receives consent notifications
- `OnNotifyConsentResponse()` - Receives HIP responses

Both methods:
- Validate required headers
- Log requests for audit trail
- Store callbacks in database
- Return 202 Accepted per ABDM spec

---

## Files Modified

### Helpers/AbdmConstants.cs
Added new callback type constant:
```csharp
public const string CallbackConsentOnNotify = "CONSENT_HIP_ON_NOTIFY";
```

---

## Key Features

✅ **Header Validation**
- REQUEST-ID
- TIMESTAMP
- X-HIP-ID / X-CM-ID

✅ **Database Audit Trail**
- All callbacks logged to `CallbackLogRepository`
- Stored for compliance and debugging

✅ **Error Handling**
- Comprehensive try-catch blocks
- Always returns 202 as per spec
- Detailed logging for troubleshooting

✅ **Structured Logging**
- Request correlation IDs
- Consent status tracking
- Error details captured

---

## How to Use

### 1. The APIs are ready to receive callbacks
ABDM will call:
```
POST /api/v3/consent/request/hip/notify
Headers: REQUEST-ID, TIMESTAMP, X-HIP-ID
Body: ConsentHipNotifyRequest
```

### 2. Your system responds to consent callback
Call:
```
POST /api/hiecm/consent/v3/request/hip/on-notify
Headers: REQUEST-ID, TIMESTAMP, X-CM-ID
Body: ConsentHipOnNotifyRequest
```

---

## TODO - Business Logic

Add your implementation in `ConsentCallbackController`:

1. **In `ProcessConsentNotification()`**
   ```csharp
   // TODO: Implement
   // - Validate signature
   // - Update consent status in database
   // - Trigger workflows
   // - Handle GRANTED/REVOKED status
   ```

2. **In `ProcessConsentOnNotifyResponse()`**
   ```csharp
   // TODO: Implement
   // - Validate response
   // - Update transaction status
   // - Handle errors
   // - Trigger next workflow step
   ```

---

## Example Requests

### Consent Notify
```bash
curl -X POST "https://localhost:5001/api/v3/consent/request/hip/notify" \
  -H "REQUEST-ID: 18235d89-cb13-479d-ad71-7a57d5f669a8" \
  -H "TIMESTAMP: 2024-05-06T10:10:00.587Z" \
  -H "X-HIP-ID: eyJhbGciOiJSUzUxMiJ9" \
  -H "Content-Type: application/json" \
  -d '{"consentId":"123","status":"GRANTED",...}'
```

### Consent On-Notify
```bash
curl -X POST "https://localhost:5001/api/hiecm/consent/v3/request/hip/on-notify" \
  -H "REQUEST-ID: 18235d89-cb13-479d-ad71-7a57d5f669a8" \
  -H "TIMESTAMP: 2024-05-06T10:10:00.587Z" \
  -H "X-CM-ID: sbx" \
  -H "Content-Type: application/json" \
  -d '{"acknowledgement":{"status":"OK",...}}'
```

---

## Documentation

See `CONSENT_API_IMPLEMENTATION.md` for:
- Detailed API specifications
- Full request/response schemas
- Header requirements
- Integration notes
- Testing instructions

---

## Status

✅ **Build**: Successful
✅ **Ready**: For deployment
⏳ **Next**: Implement business logic in TODO sections
