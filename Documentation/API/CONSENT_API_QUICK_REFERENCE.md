# HIU Consent API - Quick Reference

## 🚀 Key Points for Frontend Developers

### ✅ DO:
- Send **only the payload** in request body
- **NO Authorization headers** needed
- POST endpoints return 200/202 async operations
- Include `correlationId` in error logs

### ❌ DON'T:
- Add `Authorization: Bearer <token>` header
- Pass access token in request body
- Send ABDM credentials from frontend
- Assume responses are immediate (many are async)

---

## API Endpoints Summary

| Method | Endpoint | Purpose | Wait for Callback? |
|--------|----------|---------|-------------------|
| **POST** | `/request/init` | Start consent request | ✅ yes (on-init) |
| **POST** | `/request/status` | Check consent status | ✅ yes (on-status) |
| **POST** | `/fetch` | Fetch consent artefact | ✅ yes (on-fetch) |
| **GET** | `/requests/pending/{abha}` | List pending consents | ❌ no (immediate) |
| **GET** | `/requests/approved/{abha}` | List approved consents | ❌ no (immediate) |
| **GET** | `/requests/{abha}` | Get paginated list | ❌ no (immediate) |
| **GET** | `/request-details/{id}` | Get consent details | ❌ no (immediate) |
| **GET** | `/by-consent-id/{id}` | Get by consent ID | ❌ no (immediate) |

---

## Basic Usage

### 1️⃣ Initiate Consent (No Token Needed)

```javascript
const response = await fetch(
  'http://localhost:5000/api/hiecm/consent/v3/request/init',
  {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({
      consent: {
        patient: { id: 'patient.abha@abdm' },
        hiu: { id: 'hiu-id' },
        purpose: { code: 'TREATMENT', text: 'Treatment' },
        hiTypes: ['OPConsultation', 'LabResult'],
        permission: {
          accessMode: 'VIEW',
          dateRange: { 
            from: '2024-01-01T00:00:00Z',
            to: '2024-12-31T23:59:59Z'
          },
          frequency: { unit: 'MONTH', value: 1, repeats: 12 }
        }
      }
    })
  }
);

const result = await response.json();
console.log(result.data.requestId); // Save this for polling
```

### 2️⃣ Check Status

```javascript
const response = await fetch(
  'http://localhost:5000/api/hiecm/consent/v3/request/status',
  {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({
      consentRequestId: 'from-on-init-callback'
    })
  }
);
```

### 3️⃣ Fetch Artefact (After Approval)

```javascript
const response = await fetch(
  'http://localhost:5000/api/hiecm/consent/v3/fetch',
  {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({
      consentId: 'from-notify-callback'
    })
  }
);
```

### 4️⃣ Get Consent Status (Immediate)

```javascript
const response = await fetch(
  'http://localhost:5000/api/hiecm/consent/v3/request-details/consent-req-001'
);
const result = await response.json();
console.log(result.data.status); // Current status from DB
```

---

## Response Format

### Success (200)
```json
{
  "success": true,
  "statusCode": 200,
  "message": "...",
  "data": { /* response data */ },
  "correlationId": "track-this-id"
}
```

### Error (4xx/5xx)
```json
{
  "success": false,
  "statusCode": 400,
  "message": "Descriptive error",
  "correlationId": "track-this-id"
}
```

---

## Consent Workflow Timeline

```
┌─────────────────────────────────────────────────────────────┐
│ 1. Frontend calls /request/init with payload                │
│    ↓                                                          │
│ 2. Backend gets ABDM token (cached, no header needed)       │
│    ↓                                                          │
│ 3. Backend calls ABDM init API                              │
│    ↓                                                          │
│ 4. ABDM returns to backend via on-init CALLBACK             │
│    ↓                                                          │
│ 5. Frontend polls /request-details to get consentRequestId  │
│    ↓                                                          │
│ 6. Frontend calls /request/status                           │
│    ↓                                                          │
│ 7. ABDM processes & calls notify CALLBACK (GRANTED/DENIED)  │
│    ↓                                                          │
│ 8. Frontend polls for status change                         │
│    ↓                                                          │
│ IF GRANTED:                                                 │
│ 9. Frontend calls /fetch with consentId                     │
│    ↓                                                          │
│ 10. ABDM sends artefact via on-fetch CALLBACK               │
│    ↓                                                          │
│ 11. Frontend retrieves artefact from DB                     │
└─────────────────────────────────────────────────────────────┘
```

**Polling Strategy:**
- Poll every 2-3 seconds initially
- Back off to 5-10 seconds after 10 attempts
- Timeout after 5-10 minutes

---

## Status Values

| Status | Meaning | What to do |
|--------|---------|-----------|
| `REQUESTED` | Waiting for ABDM processing | Poll for update |
| `INITIATED` | ABDM received request | Wait for patient action |
| `PENDING_APPROVAL` | Awaiting patient decision | Check status periodically |
| `GRANTED` | Patient approved | Call `/fetch` to get artefact |
| `DENIED` | Patient rejected | Show message, ask to retry |
| `EXPIRED` | Request timed out (7 days) | Create new request |
| `ARTEFACT_FETCHED` | Artefact retrieved | Ready to use |

---

## Error Codes

| Code | Message | Cause |
|------|---------|-------|
| 400 | "Invalid request" | Missing/invalid payload fields |
| 400 | "Patient ABHA address is required" | Empty patient.id |
| 400 | "HIP ID is required" | Empty hiu.id |
| 404 | "Consent request not found" | Invalid consentRequestId |
| 404 | "Consent not found" | Invalid consentId |
| 500 | "Failed to obtain authorization token" | ABDM connectivity/credentials |
| 500 | "Failed to initiate consent" | ABDM API error |

---

## Example: Complete React Hook

```javascript
import { useState, useEffect } from 'react';

export function useConsentWorkflow() {
  const [status, setStatus] = useState('IDLE');
  const [requestId, setRequestId] = useState(null);
  const [error, setError] = useState(null);

  const initiateConsent = async (patientAbha, hiuId) => {
    try {
      setStatus('INITIATING');
      const res = await fetch(
        '/api/hiecm/consent/v3/request/init',
        {
          method: 'POST',
          headers: { 'Content-Type': 'application/json' },
          body: JSON.stringify({
            consent: {
              patient: { id: patientAbha },
              hiu: { id: hiuId },
              purpose: { code: 'TREATMENT', text: 'Treatment' },
              hiTypes: ['OPConsultation'],
              permission: {
                accessMode: 'VIEW',
                dateRange: {
                  from: new Date(Date.now() - 90*24*60*60*1000).toISOString(),
                  to: new Date().toISOString()
                },
                frequency: { unit: 'MONTH', value: 1, repeats: 12 }
              }
            }
          })
        }
      );

      const data = await res.json();
      if (!data.success) throw new Error(data.message);

      setRequestId(data.data.requestId);
      setStatus('INITIATED');
    } catch (err) {
      setError(err.message);
      setStatus('ERROR');
    }
  };

  const pollStatus = async (consentRequestId) => {
    try {
      setStatus('POLLING');

      let currentStatus = 'PENDING_APPROVAL';
      while (currentStatus === 'PENDING_APPROVAL') {
        // Poll every 5 seconds
        await new Promise(r => setTimeout(r, 5000));

        const res = await fetch(
          `/api/hiecm/consent/v3/request-details/${consentRequestId}`
        );
        const data = await res.json();

        currentStatus = data.data.status;
        setStatus(currentStatus);

        if (currentStatus === 'GRANTED') {
          return data.data.consentId;
        } else if (currentStatus === 'DENIED' || currentStatus === 'EXPIRED') {
          throw new Error(`Consent ${currentStatus}`);
        }
      }
    } catch (err) {
      setError(err.message);
      setStatus('ERROR');
    }
  };

  return {
    status,
    requestId,
    error,
    initiateConsent,
    pollStatus
  };
}
```

---

## Testing with cURL

```bash
# Initiate consent (NO auth header!)
curl -X POST http://localhost:5000/api/hiecm/consent/v3/request/init \
  -H "Content-Type: application/json" \
  -d '{
    "consent": {
      "patient": {"id": "patient.abha@abdm"},
      "hiu": {"id": "hiu-id"},
      "purpose": {"code": "TREATMENT", "text": "Treatment"},
      "hiTypes": ["OPConsultation"],
      "permission": {
        "accessMode": "VIEW",
        "dateRange": {"from": "2024-01-01T00:00:00Z", "to": "2024-12-31T23:59:59Z"},
        "frequency": {"unit": "MONTH", "value": 1, "repeats": 12}
      }
    }
  }'

# Check status (NO auth header!)
curl -X POST http://localhost:5000/api/hiecm/consent/v3/request/status \
  -H "Content-Type: application/json" \
  -d '{"consentRequestId": "consent-req-001"}'

# List pending (no auth, immediate response)
curl http://localhost:5000/api/hiecm/consent/v3/requests/pending/patient.abha@abdm
```

---

## Key Differences from Previous API

| Old Way (M2) | New Way (M3) |
|-------------|------------|
| Frontend sends Bearer token | API generates token internally |
| Headers: `Authorization: Bearer <token>` | No Authorization header needed |
| Service methods take token parameter | Service methods don't take token |
| Token validation in controller | Token handling in service |
| Frontend handles auth errors | Backend handles auth errors |

---

## Debugging Tips

1. **Save correlationId:** `console.log('CorrelationId:', response.correlationId)`
2. **Check backend logs:** Look for logs with matching correlationId
3. **Verify callback URLs:** Registered in ABDM Gateway Console
4. **Check database:** Consent requests stored in ConsentRequests table
5. **Monitor polling:** Should see status updates within 5-10 seconds

---

## Common Frontend Patterns

### Pattern 1: Simple Sequential Flow
```javascript
1. Call /request/init → get requestId
2. Poll /request-details/requestId → wait for consentRequestId
3. Call /request/status → trigger ABDM check
4. Poll /request-details → wait for status change
5. If GRANTED → call /fetch
```

### Pattern 2: WebSocket Updates (Better UX)
```javascript
// Backend: Send WebSocket notification when callback received
// Frontend: Connect to WebSocket instead of polling
socket.on('consentStatusChanged', (data) => {
  updateUI(data.status);
});
```

### Pattern 3: Hybrid (Polling + Events)
```javascript
// Poll every 5s but also subscribe to server events
// First update wins, cancels polling
```

---

## Best Practices

✅ **Always include error handling** for network timeouts  
✅ **Show loading states** during API calls  
✅ **Display correlationId** on error pages for support  
✅ **Timeout after 10 minutes** - user consent probably expired  
✅ **Store requestId/consentId** in localStorage for resuming  
✅ **Log all important API calls** with timestamps  
✅ **Implement exponential backoff** for retries  
✅ **Cache consent status** to reduce API calls  

❌ **Don't ignore errors** - always handle and display  
❌ **Don't hardcode timeouts** - make configurable  
❌ **Don't spam API** - implement proper polling intervals  
❌ **Don't expose tokens** - API handles auth  
❌ **Don't log sensitive data** - use correlationId instead  

---

## Support Contact

- **API Issues:** Check `correlationId` in response
- **ABDM Integration:** Contact ABDM Support
- **Database Issues:** Check backend logs
- **Callback Problems:** Verify URL registration in ABDM Console

---

**Version:** M3 HIU Consent API v3  
**Last Updated:** 2024-01-20  
**Status:** Ready for Frontend Integration
