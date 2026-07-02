# M3 HIU Consent API - Quick Reference

## Base URL
```
http://localhost:5000 (development)
https://api.yourdomain.com (production)
```

## Authentication
All endpoints require Bearer token:
```
Authorization: Bearer {access_token}
Content-Type: application/json
```

---

## 1️⃣ INITIATE CONSENT REQUEST

**Endpoint:** `POST /api/hiecm/consent/v3/request/init`

**Status:** REQUESTED → INITIATED (after callback)

**Request:**
```json
{
  "consent": {
    "purpose": {
      "text": "Treatment",
      "code": "TREATMENT"
    },
    "patient": { "id": "patient@sbx" },
    "hiu": { "id": "hiu-001" },
    "requester": {
      "name": "MyHIU",
      "identifier": {
        "type": "HIP-ID",
        "value": "hiu-001",
        "system": "ABDM"
      }
    },
    "hiTypes": ["DiagnosticReport", "Prescription"],
    "permission": {
      "accessMode": "VIEW",
      "dateRange": {
        "from": "2024-01-01T00:00:00Z",
        "to": "2024-12-31T23:59:59Z"
      },
      "frequency": { "unit": "DAY", "value": 1, "repeats": 30 }
    }
  }
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Consent request initiated successfully",
  "data": {
    "requestId": "550e8400-e29b-41d4-a716-446655440000",
    "patientAbhaAddress": "patient@sbx"
  },
  "correlationId": "corr-id-123"
}
```

---

## 2️⃣ CHECK CONSENT STATUS

**Endpoint:** `POST /api/hiecm/consent/v3/request/status`

**Status:** PENDING → (GRANTED/DENIED/PENDING)

**Request:**
```json
{
  "requestId": "550e8400-e29b-41d4-a716-446655440000",
  "consentRequestId": "abdm-consent-request-id"
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Status check initiated",
  "data": {
    "requestId": "550e8400-e29b-41d4-a716-446655440000",
    "consentRequestId": "abdm-consent-request-id"
  },
  "correlationId": "corr-id-123"
}
```

---

## 3️⃣ FETCH CONSENT ARTEFACT

**Endpoint:** `POST /api/hiecm/consent/v3/fetch`

**Status:** GRANTED → ARTEFACT_FETCHED (after callback)

**Request:**
```json
{
  "consentId": "abdm-consent-id-from-granted",
  "pageNumber": 1,
  "pageCount": 1
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Artefact fetch initiated",
  "data": {
    "requestId": "550e8400-e29b-41d4-a716-446655440000",
    "consentId": "abdm-consent-id-from-granted"
  },
  "correlationId": "corr-id-123"
}
```

---

## 4️⃣ GET PENDING REQUESTS

**Endpoint:** `GET /api/hiecm/consent/v3/requests/pending/{patientAbhaAddress}`

**Status:** Shows REQUESTED, INITIATED, PENDING

**Request:**
```
GET /api/hiecm/consent/v3/requests/pending/patient@sbx
Authorization: Bearer {token}
```

**Response (200 OK):**
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Pending requests retrieved successfully",
  "data": {
    "data": [
      {
        "id": 1,
        "requestId": "550e8400-e29b-41d4-a716-446655440000",
        "consentRequestId": "abdm-consent-request-id",
        "consentId": null,
        "patientAbhaAddress": "patient@sbx",
        "hipId": "hip-001",
        "purposeText": "Treatment",
        "status": "PENDING",
        "artefactFetched": false,
        "createdAtUtc": "2024-01-15T10:00:00Z",
        "approvedAtUtc": null,
        "rejectedAtUtc": null,
        "hiTypes": ["DiagnosticReport", "Prescription"]
      }
    ],
    "count": 1
  },
  "correlationId": "corr-id-123"
}
```

---

## 5️⃣ GET APPROVED REQUESTS

**Endpoint:** `GET /api/hiecm/consent/v3/requests/approved/{patientAbhaAddress}`

**Status:** Shows GRANTED (approved)

**Request:**
```
GET /api/hiecm/consent/v3/requests/approved/patient@sbx
Authorization: Bearer {token}
```

**Response (200 OK):** Same structure as pending, with `"status": "GRANTED"`

---

## 6️⃣ GET ALL REQUESTS (PAGINATED)

**Endpoint:** `GET /api/hiecm/consent/v3/requests/{patientAbhaAddress}?pageNumber=1&pageSize=10`

**Status:** Shows all statuses

**Request:**
```
GET /api/hiecm/consent/v3/requests/patient@sbx?pageNumber=1&pageSize=10
Authorization: Bearer {token}
```

**Response (200 OK):**
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Consent requests retrieved successfully",
  "data": {
    "data": [...],
    "count": 5,
    "pageNumber": 1,
    "pageSize": 10
  },
  "correlationId": "corr-id-123"
}
```

---

## 7️⃣ GET REQUEST DETAILS

**Endpoint:** `GET /api/hiecm/consent/v3/request-details/{consentRequestId}`

**Request:**
```
GET /api/hiecm/consent/v3/request-details/abdm-consent-request-id
Authorization: Bearer {token}
```

**Response (200 OK):**
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Consent request details retrieved successfully",
  "data": {
    "id": 1,
    "requestId": "550e8400-e29b-41d4-a716-446655440000",
    "consentRequestId": "abdm-consent-request-id",
    "consentId": "abdm-consent-id",
    "patientAbhaAddress": "patient@sbx",
    "hipId": "hip-001",
    "purposeText": "Treatment",
    "status": "ARTEFACT_FETCHED",
    "artefactFetched": true,
    "createdAtUtc": "2024-01-15T10:00:00Z",
    "approvedAtUtc": "2024-01-15T10:15:00Z",
    "rejectedAtUtc": null,
    "hiTypes": ["DiagnosticReport"]
  },
  "correlationId": "corr-id-123"
}
```

---

## 8️⃣ GET REQUEST BY CONSENTID

**Endpoint:** `GET /api/hiecm/consent/v3/by-consent-id/{consentId}`

**Request:**
```
GET /api/hiecm/consent/v3/by-consent-id/abdm-consent-id
Authorization: Bearer {token}
```

**Response (200 OK):** Same as request details

---

## 🔔 CALLBACKS FROM ABDM

All callbacks return `202 Accepted` and process asynchronously.

### CALLBACK 1: On-Init

**Endpoint:** `POST /api/v3/hiu/consent/request/on-init`

**Updates:** ConsentRequestId, Status → INITIATED

**Payload:**
```json
{
  "requestId": "request-id",
  "timestamp": "2024-01-15T10:05:00Z",
  "acknowledgement": {
    "status": "OK",
    "consentRequestId": "new-consent-request-id"
  }
}
```

---

### CALLBACK 2: On-Status

**Endpoint:** `POST /api/v3/hiu/consent/request/on-status`

**Updates:** Status → (PENDING/GRANTED/DENIED)

**Payload:**
```json
{
  "requestId": "request-id",
  "timestamp": "2024-01-15T10:10:00Z",
  "consentRequest": {
    "id": "consent-request-id",
    "status": "PENDING"
  }
}
```

---

### CALLBACK 3: Notify

**Endpoint:** `POST /api/v3/hiu/consent/request/notify`

**Updates:** ConsentId, Status → (GRANTED/DENIED), ApprovedAtUtc/RejectedAtUtc

**Payload (GRANTED):**
```json
{
  "notification": {
    "consentRequestId": "consent-request-id",
    "consentId": "new-consent-id",
    "status": "GRANTED",
    "signature": "digital-signature"
  }
}
```

**Payload (DENIED):**
```json
{
  "notification": {
    "consentRequestId": "consent-request-id",
    "consentId": null,
    "status": "DENIED",
    "signature": "digital-signature"
  }
}
```

---

### CALLBACK 4: On-Fetch

**Endpoint:** `POST /api/v3/hiu/consent/on-fetch`

**Updates:** Status → ARTEFACT_FETCHED, Permission Details

**Payload:**
```json
{
  "requestId": "request-id",
  "timestamp": "2024-01-15T10:20:00Z",
  "consentArtefacts": [
    {
      "consentId": "consent-id",
      "createdAt": "2024-01-15T10:15:00Z",
      "expiresAt": "2024-12-31T23:59:59Z",
      "patient": { "id": "patient@sbx" },
      "careContexts": [
        {
          "patientReference": "patient-ref",
          "careContextReference": "context-ref"
        }
      ],
      "purpose": { "text": "Treatment", "code": "TREATMENT" },
      "hip": { "id": "hip-001" },
      "hiTypes": ["DiagnosticReport", "Prescription"],
      "permission": {
        "accessMode": "VIEW",
        "dateRange": {
          "from": "2024-01-01T00:00:00Z",
          "to": "2024-12-31T23:59:59Z"
        },
        "frequency": { "unit": "DAY", "value": 1, "repeats": 30 }
      },
      "signature": "digital-signature"
    }
  ]
}
```

---

## 📊 STATUS PROGRESSION

```
CREATED
  ↓ (after insert)
REQUESTED
  ↓ (after POST /request/init)
INITIATED (on-init callback)
  ↓ (patient receives notification)
PENDING (on-status callback)
  ↓ (patient approves/denies)
GRANTED or DENIED (notify callback)
  ↓ (if GRANTED, can fetch)
ARTEFACT_FETCHED (on-fetch callback)
```

---

## ⚠️ ERROR RESPONSES

### 400 Bad Request
```json
{
  "success": false,
  "statusCode": 400,
  "message": "Invalid request parameters",
  "data": null,
  "correlationId": "corr-id-123"
}
```

### 401 Unauthorized
```json
{
  "success": false,
  "statusCode": 401,
  "message": "Authorization header is required",
  "data": null,
  "correlationId": "corr-id-123"
}
```

### 404 Not Found
```json
{
  "success": false,
  "statusCode": 404,
  "message": "Consent request not found",
  "data": null,
  "correlationId": "corr-id-123"
}
```

### 500 Internal Server Error
```json
{
  "success": false,
  "statusCode": 500,
  "message": "Error initiating consent request: {error details}",
  "data": null,
  "correlationId": "corr-id-123"
}
```

---

## 🎯 Frontend Workflow

```
1. User selects "Request Consent"
   ↓
2. POST /request/init
   ↓
3. Store RequestId, show "Awaiting patient approval..."
   ↓
4. Poll GET /request-details/{consentRequestId}
   ↓
5. When status = GRANTED, show "Approved" section
   ↓
6. User clicks "Fetch Records"
   ↓
7. POST /fetch
   ↓
8. Wait for on-fetch callback
   ↓
9. Status = ARTEFACT_FETCHED, show "Records available"
```

---

## 🔍 Debugging Tips

1. **Check Correlation ID** in all responses
2. **Query ConsentRequests table** for current state
3. **Query CallbackLogs table** for callback history
4. **Check application logs** for detailed error messages
5. **Verify timestamps** for audit trail

```sql
-- Check current state
SELECT * FROM ConsentRequests 
WHERE ConsentRequestId = 'abdm-consent-request-id';

-- Check callbacks
SELECT * FROM CallbackLogs 
WHERE CallbackType LIKE 'Consent%'
ORDER BY ReceivedAtUtc DESC;
```

---

## 📱 Required Headers

```
Authorization: Bearer {access_token}
Content-Type: application/json
Correlation-ID: {optional, auto-generated if missing}
X-HIP-ID: {required in some calls, auto-handled}
```

---

## ⏱️ Timeouts & Limits

- Request Timeout: 30 seconds
- Token Cache: 60 seconds buffer before expiry
- Pagination: Max 100 records per page
- Date Format: ISO 8601 (YYYY-MM-DDTHH:mm:ssZ)

---

## 🔐 Security Notes

✅ Use HTTPS in production
✅ Store tokens securely
✅ Validate all inputs
✅ Log correlation IDs
✅ Never expose full payloads to frontend
✅ Implement rate limiting

---

Last Updated: 2024-01-15
