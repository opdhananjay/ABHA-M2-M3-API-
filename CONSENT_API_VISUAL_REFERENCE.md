# 📊 Consent API - Visual Reference Guide

## Quick URL Reference

```
Your Application Base URL
│
├─ /api/v3/consent/request/hip/notify
│  └─ POST - Consent notification from ABDM (when approved/revoked)
│     Headers: REQUEST-ID, TIMESTAMP, X-HIP-ID
│     Response: 202 Accepted
│
└─ /api/hiecm/consent/v3/request/hip/on-notify
   └─ POST - HIP response to consent notification
      Headers: REQUEST-ID, TIMESTAMP, X-CM-ID
      Response: 202 Accepted
```

---

## Flow Diagram

```
┌──────────────────────────────────────────────────────────────────────┐
│                          ABDM Gateway                                │
└──────────────────────────┬───────────────────────────────────────────┘
                           │
                     Consent Status
                    (GRANTED/REVOKED)
                           │
         ┌─────────────────▼──────────────────┐
         │ POST /api/v3/consent/request/     │
         │     hip/notify                    │
         │                                   │
         │ Headers:                          │
         │ - REQUEST-ID: UUID                │
         │ - TIMESTAMP: ISO8601              │
         │ - X-HIP-ID: HIP identifier        │
         │                                   │
         │ Body:                             │
         │ {                                 │
         │   consentId,                      │
         │   status,                         │
         │   patient,                        │
         │   purpose,                        │
         │   permission,                     │
         │   signature                       │
         │ }                                 │
         └─────────────────┬──────────────────┘
                           │
              ┌────────────▼─────────────┐
              │ ConsentCallbackController│
              │  NotifyConsentRequest()  │
              └────────────┬─────────────┘
                           │
         ┌─────────────────▼──────────────────┐
         │ 1. Validate Headers                │
         │ 2. Log Callback                    │
         │ 3. Process Notification            │
         │ 4. Return 202 Accepted             │
         └─────────────────┬──────────────────┘
                           │
              ┌────────────▼──────────────┐
              │ HIP System                │
              │ (Your System)             │
              │                           │
              │ Now need to respond with: │
              │ POST /api/hiecm/consent/  │
              │     v3/request/hip/       │
              │     on-notify             │
              └────────────┬──────────────┘
                           │
         ┌─────────────────▼──────────────────┐
         │ Send Response with Headers:        │
         │ - REQUEST-ID: UUID                 │
         │ - TIMESTAMP: ISO8601               │
         │ - X-CM-ID: Consent Manager ID      │
         │                                   │
         │ Body:                             │
         │ {                                 │
         │   acknowledgement: {              │
         │     status: "OK",                 │
         │     consentId                     │
         │   }                               │
         │ }                                 │
         └─────────────────┬──────────────────┘
                           │
              ┌────────────▼─────────────┐
              │ ConsentCallbackController│
              │ OnNotifyConsentResponse()│
              └────────────┬─────────────┘
                           │
         ┌─────────────────▼──────────────────┐
         │ 1. Validate Headers                │
         │ 2. Log Response                    │
         │ 3. Process Response                │
         │ 4. Return 202 Accepted             │
         └─────────────────┬──────────────────┘
                           │
         ┌─────────────────▼──────────────────┐
         │ ABDM Gateway receives ack          │
         │ Process complete ✓                 │
         └────────────────────────────────────┘
```

---

## Request/Response Summary

### API 1: Consent Notify (Inbound from ABDM)

```
REQUEST
├─ URL: POST /api/v3/consent/request/hip/notify
├─ Headers:
│  ├─ REQUEST-ID: 18235d89-cb13-479d-ad71-7a57d5f669a8
│  ├─ TIMESTAMP: 2022-10-06T10:10:00.587Z
│  └─ X-HIP-ID: eyJhbGciOiJSUzUxMiJ9...
└─ Body: ConsentHipNotifyRequest
   ├─ consentId
   ├─ status (GRANTED or REVOKED)
   ├─ patient
   ├─ purpose
   ├─ permission
   └─ signature

RESPONSE
├─ Status: 202 Accepted
└─ Body: ConsentHipNotifyResponse
   ├─ status: "202 Accepted"
   └─ message: "Consent notification received successfully"
```

### API 2: Consent On-Notify (Outbound from HIP)

```
REQUEST
├─ URL: POST /api/hiecm/consent/v3/request/hip/on-notify
├─ Headers:
│  ├─ REQUEST-ID: 18235d89-cb13-479d-ad71-7a57d5f669a8
│  ├─ TIMESTAMP: 2022-10-06T10:10:00.587Z
│  └─ X-CM-ID: sbx
└─ Body: ConsentHipOnNotifyRequest
   ├─ acknowledgement (success response)
   │  ├─ status: "OK"
   │  └─ consentId
   ├─ error (optional error response)
   │  ├─ code
   │  └─ message
   └─ response
      └─ requestId

RESPONSE
├─ Status: 202 Accepted
└─ Body: ConsentHipOnNotifyResponse
   ├─ status: "202 Accepted"
   └─ message: "Consent response acknowledged successfully"
```

---

## Model Hierarchy

```
ConsentHipNotifyRequest
├─ consentId: string
├─ status: string
├─ createdAt: DateTime
├─ patient: PatientInfo
│  └─ id: string (ABHA address)
├─ hip: string
├─ purpose: Purpose
│  ├─ text: string
│  ├─ code: string
│  └─ refUri: string
├─ hiu: string
├─ requester: Requester
│  ├─ name: string
│  └─ identifier: RequesterIdentifier
│     ├─ type: string
│     ├─ value: string
│     └─ system: string
├─ hiTypes: List<string>
├─ permission: Permission
│  ├─ accessMode: string
│  ├─ dateRange: ConsentDateRange
│  │  ├─ from: DateTime
│  │  └─ to: DateTime
│  ├─ dataEraseAt: DateTime
│  └─ frequency: ConsentFrequency
│     ├─ unit: string
│     ├─ value: int
│     └─ repeats: int
├─ signature: string
└─ grantAcknowledgement: bool
```

---

## Database Audit Trail

```
CallbackLogEntity (Auto-stored)
├─ RequestId: {REQUEST-ID from header}
├─ CallbackType: "DATA_CONSENT_NOTIFY" or "CONSENT_HIP_ON_NOTIFY"
├─ RequestBody: {entire JSON request serialized}
├─ ReceivedAtUtc: {current UTC time}
└─ (Other fields from CallbackLogEntity)

Example Query:
SELECT * FROM CallbackLog 
WHERE CallbackType IN ('DATA_CONSENT_NOTIFY', 'CONSENT_HIP_ON_NOTIFY')
  AND ReceivedAtUtc > DATEADD(DAY, -7, GETUTCDATE())
ORDER BY ReceivedAtUtc DESC
```

---

## Error Handling Strategy

```
Request arrives
│
├─ Missing Header
│  └─ Return 400 Bad Request
│     Log: WARN - Missing required headers
│
├─ Deserialization Error
│  └─ Log error
│     Return 202 (per ABDM spec)
│     Store what we can in audit log
│
├─ Database Error
│  └─ Log error
│     Return 202 (per ABDM spec)
│     Don't lose the callback
│
└─ Business Logic Error
   └─ Log error
      Return 202 (per ABDM spec)
      Add to TODO for implementation
```

---

## Logging Level Reference

```
INFORMATION Level
├─ "Received Consent Notify callback | RequestId: {RequestId}"
├─ "Processing consent notification: ConsentId={ConsentId}, Status={Status}"
└─ "Consent notify callback processed successfully | RequestId: {RequestId}"

WARNING Level
├─ "Missing required headers for consent notify callback"
└─ [Add your business logic warnings]

ERROR Level
├─ Exception stack trace
├─ Database connectivity errors
└─ Validation/signature errors
```

---

## File Map Reference

```
WEBABDMM2API/
│
├─ Controllers/
│  └─ Callback/
│     ├─ ConsentCallbackController.cs ← MAIN FILE
│     ├─ DataFlowCallbackController.cs
│     └─ (others)
│
├─ Models/
│  ├─ Request/
│  │  ├─ ConsentRequests.cs ← NEW
│  │  └─ (others)
│  └─ Response/
│     ├─ ConsentResponses.cs ← NEW
│     └─ (others)
│
├─ Helpers/
│  └─ AbdmConstants.cs ← MODIFIED
│
└─ Documentation/ (at project root)
   ├─ IMPLEMENTATION_SUMMARY.md
   ├─ CONSENT_API_IMPLEMENTATION.md
   ├─ CONSENT_API_QUICK_REFERENCE.md
   ├─ CONSENT_API_INTEGRATION_GUIDE.md
   └─ CONSENT_API_VISUAL_REFERENCE.md ← THIS FILE
```

---

## Status Codes Quick Reference

```
202 Accepted
├─ What: Server accepted the request
├─ When: Always returned for consent APIs
├─ Why: ABDM spec requires async processing
└─ Next: Server processes async, logs results

400 Bad Request
├─ What: Required headers missing/invalid
├─ When: REQUEST-ID, TIMESTAMP, X-HIP-ID/X-CM-ID missing
├─ Why: Validation failed
└─ Next: Client checks headers and resends

500 Internal Server Error
├─ What: Unexpected server error
├─ When: Should not happen (all errors return 202)
├─ Why: Unhandled exception
└─ Next: Check logs for details
```

---

## Implementation Priority

```
Phase 1: DONE ✓
├─ Create request/response models
├─ Create controller endpoints
├─ Add header validation
├─ Add callback logging
└─ Verify build

Phase 2: IN PROGRESS (YOUR TURN)
├─ [ ] Implement ProcessConsentNotification()
├─ [ ] Implement ProcessConsentOnNotifyResponse()
├─ [ ] Add business logic
└─ [ ] Test endpoints

Phase 3: NEXT WEEK
├─ [ ] Implement signature validation
├─ [ ] Create unit tests
├─ [ ] Create integration tests
└─ [ ] Load testing

Phase 4: PRODUCTION
├─ [ ] Security audit
├─ [ ] Performance testing
├─ [ ] ABDM sandbox testing
└─ [ ] Production deployment
```

---

## Common Tasks Checklist

### Testing
- [ ] Start application
- [ ] Call /api/v3/consent/request/hip/notify with curl
- [ ] Verify 202 response
- [ ] Check CallbackLog table
- [ ] Verify logs contain request details

### Debugging
- [ ] Check Application Insights/logging
- [ ] Query CallbackLog table
- [ ] Verify headers in logs
- [ ] Check request body in audit trail
- [ ] Look for exceptions in error logs

### Deployment
- [ ] Run build (verify no errors)
- [ ] Test in staging environment
- [ ] Verify database migration
- [ ] Check callback logging works
- [ ] Monitor logs after deployment
- [ ] Have rollback plan ready

---

## Quick Copy-Paste Reference

### Test with curl - Consent Notify
```bash
curl -X POST "http://localhost:5001/api/v3/consent/request/hip/notify" \
  -H "REQUEST-ID: 18235d89-cb13-479d-ad71-7a57d5f669a8" \
  -H "TIMESTAMP: 2024-05-06T10:10:00.587Z" \
  -H "X-HIP-ID: test-hip-id" \
  -H "Content-Type: application/json" \
  -d '{"consentId":"test-123","status":"GRANTED","patient":{"id":"test@abdm"},"hiu":"test-hiu","permission":{},"signature":"test"}'
```

### Test with curl - Consent On-Notify
```bash
curl -X POST "http://localhost:5001/api/hiecm/consent/v3/request/hip/on-notify" \
  -H "REQUEST-ID: 18235d89-cb13-479d-ad71-7a57d5f669a8" \
  -H "TIMESTAMP: 2024-05-06T10:10:00.587Z" \
  -H "X-CM-ID: sbx" \
  -H "Content-Type: application/json" \
  -d '{"acknowledgement":{"status":"OK","consentId":"test-123"},"response":{"requestId":"req-123"}}'
```

### Query audit logs
```sql
SELECT TOP 100 * FROM CallbackLog 
WHERE CallbackType IN ('DATA_CONSENT_NOTIFY', 'CONSENT_HIP_ON_NOTIFY')
ORDER BY ReceivedAtUtc DESC
```

---

**Now you have a complete visual reference! Use this when you need quick lookups. 🎯**
