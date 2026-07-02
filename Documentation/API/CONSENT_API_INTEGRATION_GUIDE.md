# HIU Consent Management API - Frontend Integration Guide

## Overview

The HIU Consent Management API provides endpoints for healthcare information users (HIUs) to manage patient consent requests through the ABDM (Ayushman Bharat Digital Mission) ecosystem.

**Key Features:**
- ✅ Frontend sends only payload - **NO access token required**
- ✅ API handles token generation internally (cached via IAuthorizationService)
- ✅ Complete consent lifecycle: init → status → notify → fetch
- ✅ Built-in callback handling for asynchronous ABDM responses
- ✅ Database persistence with audit trail

---

## API Base URL

```
http://localhost:5000/api/hiecm/consent/v3
```

All endpoints are relative to this base URL.

---

## Authentication

**Frontend does NOT need to send authorization headers.**

The API automatically:
1. Fetches ABDM access token from `IAuthorizationService`
2. Caches tokens to avoid redundant API calls
3. Refreshes tokens when expired
4. Includes tokens in ABDM API requests

---

## Endpoints

### 1. Initiate Consent Request

Starts a new consent request workflow with ABDM.

**Endpoint:** `POST /request/init`

**Request Payload:**
```json
{
  "consent": {
    "patient": {
      "id": "patient.abha@abdm"
    },
    "hiu": {
      "id": "hiu-id-from-configuration"
    },
    "purpose": {
      "code": "TREATMENT",
      "text": "For treatment purposes"
    },
    "hiTypes": [
      "OPConsultation",
      "LabResult",
      "Prescription"
    ],
    "permission": {
      "accessMode": "VIEW",
      "dateRange": {
        "from": "2024-01-01T00:00:00Z",
        "to": "2024-12-31T23:59:59Z"
      },
      "frequency": {
        "unit": "MONTH",
        "value": 1,
        "repeats": 12
      }
    }
  }
}
```

**Response (Success - 200):**
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Consent request initiated successfully",
  "data": {
    "requestId": "550e8400-e29b-41d4-a716-446655440000",
    "patientAbhaAddress": "patient.abha@abdm"
  },
  "correlationId": "correlation-id-from-header"
}
```

**Response (Error - 400):**
```json
{
  "success": false,
  "statusCode": 400,
  "message": "Invalid request: patient ABHA address is required",
  "correlationId": "correlation-id-from-header"
}
```

**Status Codes:**
- `200 OK` - Consent request initiated successfully
- `400 Bad Request` - Invalid request payload (missing patient, HIU, or consent details)
- `500 Internal Server Error` - Token retrieval or ABDM communication failed

**Frontend Implementation Example (JavaScript/React):**

```javascript
// No Authorization header needed - API handles tokens internally
async function initiateConsent(consentData) {
  try {
    const response = await fetch(
      'http://localhost:5000/api/hiecm/consent/v3/request/init',
      {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          // NO Authorization header needed
        },
        body: JSON.stringify({
          consent: {
            patient: {
              id: consentData.patientAbha
            },
            hiu: {
              id: consentData.hiuId
            },
            purpose: {
              code: 'TREATMENT',
              text: 'For treatment purposes'
            },
            hiTypes: ['OPConsultation', 'LabResult'],
            permission: {
              accessMode: 'VIEW',
              dateRange: {
                from: new Date(Date.now() - 90*24*60*60*1000).toISOString(),
                to: new Date().toISOString()
              },
              frequency: {
                unit: 'MONTH',
                value: 1,
                repeats: 12
              }
            }
          }
        })
      }
    );

    const result = await response.json();
    if (result.success) {
      console.log('Consent initiated:', result.data.requestId);
      // Store requestId for status tracking
      localStorage.setItem('consentRequestId', result.data.requestId);
    } else {
      console.error('Failed to initiate consent:', result.message);
    }
    return result;
  } catch (error) {
    console.error('API error:', error);
    throw error;
  }
}
```

---

### 2. Check Consent Status

Queries the current status of a consent request from ABDM.

**Endpoint:** `POST /request/status`

**Request Payload:**
```json
{
  "consentRequestId": "consent-request-id-from-on-init-callback"
}
```

**Response (Success - 200):**
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Status check initiated",
  "data": {
    "requestId": "550e8400-e29b-41d4-a716-446655440001",
    "consentRequestId": "consent-request-id-from-on-init-callback"
  },
  "correlationId": "correlation-id-from-header"
}
```

**Response (Error - 404):**
```json
{
  "success": false,
  "statusCode": 404,
  "message": "Consent request not found",
  "correlationId": "correlation-id-from-header"
}
```

**Status Codes:**
- `200 OK` - Status check request sent to ABDM
- `404 Not Found` - ConsentRequestId not found in database
- `500 Internal Server Error` - Token retrieval or ABDM communication failed

**Notes:**
- ABDM will respond asynchronously via the `on-status` callback
- This endpoint initiates the check; actual status comes from callback
- Status can be: REQUESTED, INITIATED, APPROVED, DENIED, PENDING_APPROVAL, EXPIRED

**Frontend Implementation Example:**

```javascript
async function checkConsentStatus(consentRequestId) {
  try {
    const response = await fetch(
      'http://localhost:5000/api/hiecm/consent/v3/request/status',
      {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          // NO Authorization header needed
        },
        body: JSON.stringify({
          consentRequestId: consentRequestId
        })
      }
    );

    const result = await response.json();
    if (result.success) {
      console.log('Status check initiated, waiting for callback...');
      // Poll database or setup WebSocket for real-time updates
      startPollingForStatus(consentRequestId);
    } else {
      console.error('Failed to check status:', result.message);
    }
    return result;
  } catch (error) {
    console.error('API error:', error);
    throw error;
  }
}

// Poll database for updated status
async function startPollingForStatus(consentRequestId) {
  const pollInterval = setInterval(async () => {
    const status = await getConsentRequestStatus(consentRequestId);
    console.log('Current status:', status);

    if (status === 'APPROVED' || status === 'DENIED' || status === 'EXPIRED') {
      clearInterval(pollInterval); // Stop polling
      if (status === 'APPROVED') {
        // Proceed to fetch artefact
        await fetchConsentArtefact(consentRequestId);
      }
    }
  }, 3000); // Poll every 3 seconds
}
```

---

### 3. Fetch Consent Artefact

Retrieves the signed consent details after approval.

**Endpoint:** `POST /fetch`

**Request Payload:**
```json
{
  "consentId": "consent-id-from-notify-callback"
}
```

**Response (Success - 200):**
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Artefact fetch initiated",
  "data": {
    "requestId": "550e8400-e29b-41d4-a716-446655440002",
    "consentId": "consent-id-from-notify-callback"
  },
  "correlationId": "correlation-id-from-header"
}
```

**Response (Error - 404):**
```json
{
  "success": false,
  "statusCode": 404,
  "message": "Consent not found",
  "correlationId": "correlation-id-from-header"
}
```

**Status Codes:**
- `200 OK` - Artefact fetch request sent to ABDM
- `404 Not Found` - ConsentId not found in database
- `500 Internal Server Error` - Token retrieval or ABDM communication failed

**Notes:**
- Only call after receiving `notify` callback with status `GRANTED`
- ABDM responds via `on-fetch` callback
- Contains signed consent XML with patient permissions

**Frontend Implementation Example:**

```javascript
async function fetchConsentArtefact(consentId) {
  try {
    const response = await fetch(
      'http://localhost:5000/api/hiecm/consent/v3/fetch',
      {
        method: 'POST',
        headers: {
          'Content-Type': 'application/json',
          // NO Authorization header needed
        },
        body: JSON.stringify({
          consentId: consentId
        })
      }
    );

    const result = await response.json();
    if (result.success) {
      console.log('Artefact fetch initiated, waiting for callback...');
      // Wait for on-fetch callback
      startPollingForArtefact(consentId);
    } else {
      console.error('Failed to fetch artefact:', result.message);
    }
    return result;
  } catch (error) {
    console.error('API error:', error);
    throw error;
  }
}
```

---

### 4. Get Pending Consent Requests

Retrieves all pending (not yet approved/denied) consent requests for a patient.

**Endpoint:** `GET /requests/pending/{patientAbhaAddress}`

**Path Parameters:**
- `patientAbhaAddress` (required): Patient's ABHA address (e.g., `patient.abha@abdm`)

**Response (Success - 200):**
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Pending requests retrieved successfully",
  "data": {
    "data": [
      {
        "consentRequestId": "consent-req-001",
        "patientAbhaAddress": "patient.abha@abdm",
        "hipId": "hip-id-001",
        "hiuId": "hiu-id",
        "status": "INITIATED",
        "purposeCode": "TREATMENT",
        "createdAtUtc": "2024-01-15T10:30:00Z",
        "expiresAtUtc": "2024-01-20T10:30:00Z"
      }
    ],
    "count": 1
  },
  "correlationId": "correlation-id"
}
```

**Status Codes:**
- `200 OK` - Requests retrieved successfully
- `400 Bad Request` - Patient ABHA address is required
- `500 Internal Server Error` - Database query failed

**Frontend Implementation Example:**

```javascript
async function getPendingRequests(patientAbha) {
  try {
    const response = await fetch(
      `http://localhost:5000/api/hiecm/consent/v3/requests/pending/${patientAbha}`,
      {
        method: 'GET',
        headers: {
          'Content-Type': 'application/json'
        }
      }
    );

    const result = await response.json();
    if (result.success) {
      console.log('Pending requests:', result.data.data);
      return result.data.data;
    } else {
      console.error('Failed to fetch pending requests:', result.message);
    }
    return [];
  } catch (error) {
    console.error('API error:', error);
    return [];
  }
}
```

---

### 5. Get Approved Consent Requests

Retrieves all approved consent requests for a patient.

**Endpoint:** `GET /requests/approved/{patientAbhaAddress}`

**Path Parameters:**
- `patientAbhaAddress` (required): Patient's ABHA address

**Response (Success - 200):**
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Approved requests retrieved successfully",
  "data": {
    "data": [
      {
        "consentRequestId": "consent-req-001",
        "consentId": "consent-001",
        "patientAbhaAddress": "patient.abha@abdm",
        "hipId": "hip-id-001",
        "hiuId": "hiu-id",
        "status": "GRANTED",
        "approvedAtUtc": "2024-01-16T14:00:00Z",
        "artefactFetchedAtUtc": "2024-01-16T14:15:00Z"
      }
    ],
    "count": 1
  },
  "correlationId": "correlation-id"
}
```

**Status Codes:**
- `200 OK` - Requests retrieved successfully
- `400 Bad Request` - Patient ABHA address is required
- `500 Internal Server Error` - Database query failed

---

### 6. Get All Consent Requests (Paginated)

Retrieves all consent requests for a patient with pagination support.

**Endpoint:** `GET /requests/{patientAbhaAddress}?pageNumber=1&pageSize=10`

**Path Parameters:**
- `patientAbhaAddress` (required): Patient's ABHA address

**Query Parameters:**
- `pageNumber` (optional, default: 1): Page number (1-based)
- `pageSize` (optional, default: 10): Number of records per page

**Response (Success - 200):**
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Consent requests retrieved successfully",
  "data": {
    "data": [
      {
        "consentRequestId": "consent-req-001",
        "patientAbhaAddress": "patient.abha@abdm",
        "hipId": "hip-id-001",
        "status": "GRANTED",
        "createdAtUtc": "2024-01-15T10:30:00Z"
      },
      {
        "consentRequestId": "consent-req-002",
        "patientAbhaAddress": "patient.abha@abdm",
        "hipId": "hip-id-002",
        "status": "PENDING_APPROVAL",
        "createdAtUtc": "2024-01-14T09:00:00Z"
      }
    ],
    "count": 2,
    "pageNumber": 1,
    "pageSize": 10
  },
  "correlationId": "correlation-id"
}
```

**Status Codes:**
- `200 OK` - Requests retrieved successfully
- `400 Bad Request` - Invalid patient ABHA address or pagination parameters
- `500 Internal Server Error` - Database query failed

**Frontend Implementation Example:**

```javascript
async function getAllConsentRequests(patientAbha, pageNumber = 1, pageSize = 10) {
  try {
    const url = new URL(
      `http://localhost:5000/api/hiecm/consent/v3/requests/${patientAbha}`
    );
    url.searchParams.append('pageNumber', pageNumber);
    url.searchParams.append('pageSize', pageSize);

    const response = await fetch(url.toString(), {
      method: 'GET',
      headers: {
        'Content-Type': 'application/json'
      }
    });

    const result = await response.json();
    if (result.success) {
      console.log('Total requests:', result.data.count);
      console.log('Requests page:', result.data.data);
      return result.data;
    } else {
      console.error('Failed to fetch requests:', result.message);
    }
    return null;
  } catch (error) {
    console.error('API error:', error);
    return null;
  }
}
```

---

### 7. Get Consent Request Details

Retrieves detailed information about a specific consent request.

**Endpoint:** `GET /request-details/{consentRequestId}`

**Path Parameters:**
- `consentRequestId` (required): The consent request ID

**Response (Success - 200):**
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Consent request details retrieved successfully",
  "data": {
    "requestId": "550e8400-e29b-41d4-a716-446655440000",
    "consentRequestId": "consent-req-001",
    "patientAbhaAddress": "patient.abha@abdm",
    "hipId": "hip-id-001",
    "hiuId": "hiu-id",
    "purposeCode": "TREATMENT",
    "purposeText": "For treatment purposes",
    "hiTypes": ["OPConsultation", "LabResult"],
    "permissionFromUtc": "2024-01-01T00:00:00Z",
    "permissionToUtc": "2024-12-31T23:59:59Z",
    "accessMode": "VIEW",
    "status": "GRANTED",
    "createdAtUtc": "2024-01-15T10:30:00Z",
    "approvedAtUtc": "2024-01-16T14:00:00Z"
  },
  "correlationId": "correlation-id"
}
```

**Status Codes:**
- `200 OK` - Request details retrieved
- `404 Not Found` - ConsentRequestId not found
- `500 Internal Server Error` - Database query failed

---

### 8. Get Consent Request by Consent ID

Retrieves consent request details using the Consent ID (from notify callback).

**Endpoint:** `GET /by-consent-id/{consentId}`

**Path Parameters:**
- `consentId` (required): The consent ID (from ABDM notify callback)

**Response (Success - 200):**
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Consent request retrieved successfully",
  "data": {
    "consentId": "consent-001",
    "consentRequestId": "consent-req-001",
    "patientAbhaAddress": "patient.abha@abdm",
    "hipId": "hip-id-001",
    "status": "GRANTED",
    "consentArtefactXml": "<consent>...</consent>"
  },
  "correlationId": "correlation-id"
}
```

**Status Codes:**
- `200 OK` - Consent request retrieved
- `404 Not Found` - ConsentId not found
- `500 Internal Server Error` - Database query failed

---

## Callback Endpoints (For ABDM)

These endpoints are called by ABDM in response to consent operations. Configure these as callback URLs in ABDM gateway settings.

### Callback 1: On-Init (`POST /on-init`)
**Called by ABDM** when consent request is received and validated.

```json
{
  "requestId": "request-id-from-init",
  "resp": {
    "consentRequestId": "cm-req-123abc",
    "status": "RECEIVED"
  }
}
```

### Callback 2: On-Status (`POST /on-status`)
**Called by ABDM** when status check is processed.

```json
{
  "requestId": "request-id",
  "resp": {
    "consentRequestId": "cm-req-123abc",
    "consentRequestStatus": "GRANTED"
  }
}
```

### Callback 3: Notify (`POST /notify`)
**Called by ABDM** when patient grants or denies consent.

```json
{
  "requestId": "request-id",
  "notification": {
    "consentRequestId": "cm-req-123abc",
    "consentId": "cm-con-456def",
    "status": "GRANTED"
  }
}
```

### Callback 4: On-Fetch (`POST /on-fetch`)
**Called by ABDM** with the signed consent artefact.

```json
{
  "requestId": "request-id",
  "resp": {
    "consentId": "cm-con-456def",
    "artefact": {
      "keycloakId": "...",
      "encryptedContent": "..."
    }
  }
}
```

---

## Error Handling

### Standard Error Response Format

```json
{
  "success": false,
  "statusCode": 400,
  "message": "Descriptive error message",
  "correlationId": "correlation-id-for-tracking"
}
```

### Common HTTP Status Codes

| Code | Meaning | Cause |
|------|---------|-------|
| 200 | OK | Request successful |
| 400 | Bad Request | Invalid payload, missing required fields |
| 404 | Not Found | Resource doesn't exist |
| 500 | Server Error | Token retrieval failed, ABDM API error |

### Frontend Error Handling Example

```javascript
async function handleApiError(response, result) {
  switch (response.status) {
    case 400:
      console.error('Validation Error:', result.message);
      // Show validation error to user
      break;
    case 404:
      console.error('Not Found:', result.message);
      // Show resource not found message
      break;
    case 500:
      console.error('Server Error:', result.message);
      // Show retry option or contact support
      break;
    default:
      console.error('Unknown Error:', result.message);
  }

  // Log with correlationId for support tracking
  console.log('Correlation ID:', result.correlationId);
}
```

---

## Request/Response Models

### HiuConsentInitiateRequest

```typescript
interface HiuConsentInitiateRequest {
  consent: {
    patient: {
      id: string; // Patient ABHA address
    };
    hiu: {
      id: string; // HIU ID from configuration
    };
    purpose: {
      code: string; // TREATMENT, WELLNESS, RESEARCH, etc.
      text: string;
    };
    hiTypes: string[]; // OPConsultation, LabResult, Prescription, etc.
    permission: {
      accessMode: string; // VIEW, STORE, QUERY, etc.
      dateRange: {
        from: string; // ISO 8601 datetime
        to: string;   // ISO 8601 datetime
      };
      frequency: {
        unit: string; // MONTH, YEAR, DAY
        value: number;
        repeats: number;
      };
    };
  };
}
```

### HiuConsentStatusCheckRequest

```typescript
interface HiuConsentStatusCheckRequest {
  consentRequestId: string; // From on-init callback
}
```

### HiuConsentFetchRequest

```typescript
interface HiuConsentFetchRequest {
  consentId: string; // From notify callback
}
```

---

## Complete Frontend Workflow Example

```javascript
// Step 1: Initiate Consent Request
async function consentWorkflow(patientAbha, hiuId) {
  try {
    // 1. Initiate
    console.log('1. Initiating consent...');
    const initiateResponse = await initiateConsent({
      patientAbha,
      hiuId
    });

    if (!initiateResponse.success) {
      throw new Error(initiateResponse.message);
    }

    const requestId = initiateResponse.data.requestId;
    console.log('Consent initiated:', requestId);

    // 2. Wait for on-init callback from ABDM (via backend database)
    console.log('2. Waiting for ABDM on-init callback...');
    const consentRequestId = await waitForInitCallback(requestId);

    // 3. Check status periodically
    console.log('3. Checking consent status...');
    const status = await pollForStatus(consentRequestId);

    if (status !== 'GRANTED') {
      throw new Error(`Consent request ${status}`);
    }

    // 4. Wait for notify callback to get consentId
    console.log('4. Waiting for notify callback...');
    const { consentId } = await waitForNotifyCallback(consentRequestId);

    // 5. Fetch consent artefact
    console.log('5. Fetching consent artefact...');
    await fetchConsentArtefact(consentId);

    // 6. Wait for on-fetch callback with actual artefact
    console.log('6. Waiting for artefact...');
    const artefact = await waitForArtefactCallback(consentId);

    console.log('✅ Consent workflow complete!');
    return artefact;

  } catch (error) {
    console.error('❌ Consent workflow failed:', error.message);
    throw error;
  }
}

// Helper: Wait for callback by polling database
async function waitForInitCallback(requestId, maxWaitMs = 60000) {
  const startTime = Date.now();

  while (Date.now() - startTime < maxWaitMs) {
    const request = await getConsentRequestDetails(requestId);

    if (request && request.consentRequestId) {
      return request.consentRequestId;
    }

    // Wait 2 seconds before polling again
    await new Promise(resolve => setTimeout(resolve, 2000));
  }

  throw new Error('Timeout waiting for on-init callback');
}

// Helper: Poll status until approved/denied
async function pollForStatus(consentRequestId, maxWaitMs = 300000) {
  const startTime = Date.now();

  while (Date.now() - startTime < maxWaitMs) {
    const request = await getConsentRequestDetails(consentRequestId);

    if (request.status === 'GRANTED' || 
        request.status === 'DENIED' || 
        request.status === 'EXPIRED') {
      return request.status;
    }

    console.log('Status:', request.status, '- waiting...');
    await new Promise(resolve => setTimeout(resolve, 5000));
  }

  throw new Error('Timeout waiting for consent approval');
}
```

---

## Configuration

### Required Settings

Update `appsettings.json` to configure:

```json
{
  "AbdmGateway": {
    "BaseUrl": "https://sandbox.abdm.gov.in",
    "ClientId": "your-hiu-client-id",
    "ClientSecret": "your-hiu-client-secret",
    "HiuId": "your-hiu-id"
  }
}
```

### Callback URL Registration

Register these callback URLs in ABDM Gateway Console:

```
POST /api/v3/hiu/consent/request/on-init
POST /api/v3/hiu/consent/request/on-status
POST /api/v3/hiu/consent/request/notify
POST /api/v3/hiu/consent/on-fetch
```

Full callback base URL:
```
https://your-domain.com/api/v3/hiu/consent
```

---

## Testing

### Using Postman

1. **Initiate Consent:**
   - URL: `POST http://localhost:5000/api/hiecm/consent/v3/request/init`
   - Body: (use JSON from above)
   - No Authorization header needed

2. **Check Status:**
   - URL: `POST http://localhost:5000/api/hiecm/consent/v3/request/status`
   - Body: `{ "consentRequestId": "from-on-init-callback" }`

3. **List Pending:**
   - URL: `GET http://localhost:5000/api/hiecm/consent/v3/requests/pending/patient.abha@abdm`

### Using cURL

```bash
# Initiate consent
curl -X POST http://localhost:5000/api/hiecm/consent/v3/request/init \
  -H "Content-Type: application/json" \
  -d @payload.json

# Check status
curl -X POST http://localhost:5000/api/hiecm/consent/v3/request/status \
  -H "Content-Type: application/json" \
  -d '{"consentRequestId":"consent-req-001"}'

# Get pending requests
curl http://localhost:5000/api/hiecm/consent/v3/requests/pending/patient.abha@abdm
```

---

## Support & Debugging

### Enable Debug Logging

In `appsettings.Development.json`:

```json
{
  "Logging": {
    "LogLevel": {
      "WEBABDMM2API.Controllers.Consent": "Debug",
      "WEBABDMM2API.Services.Implementations.HiuConsentService": "Debug"
    }
  }
}
```

### Track Requests

Every response includes a `correlationId` for end-to-end tracing:

```javascript
// Include correlationId in logs/error reports
console.error('Error:', error, 'CorrelationId:', response.correlationId);
```

### Common Issues

| Issue | Cause | Solution |
|-------|-------|----------|
| 500 "Failed to obtain authorization token" | ABDM credentials invalid | Check `appsettings.json` gateway config |
| 404 "Consent request not found" | ConsentRequestId doesn't exist | Verify ID from on-init callback |
| Callbacks not received | Callback URL not registered | Register URLs in ABDM Gateway Console |

---

## Version

**API Version:** v3
**Last Updated:** 2024-01-20
**Status:** Production Ready

---

**For questions or issues, contact ABDM support or your HIU administrator.**
