# M3 HIU Consent Management Module Documentation

## Overview

The M3 HIU (Health Information User) Consent Management module implements the complete HIU-side consent workflow for the ABDM (Ayushman Bharat Digital Mission) integration. This module allows HIU applications to request, manage, and track patient consent for accessing health information from HIP (Health Information Provider) systems.

## Module Architecture

### Layers

```
Controllers → Services → Repositories → Database
```

- **Controllers**: Handle HTTP requests/responses
  - `HiuConsentController`: API operations (init, status, fetch)
  - `HiuConsentCallbackController`: Callbacks from ABDM

- **Services**: Business logic orchestration
  - `IHiuConsentService` / `HiuConsentService`: Consent workflow management

- **Repositories**: Data persistence
  - `IHiuConsentRepository` / `HiuConsentRepository`: ConsentRequests table operations

- **Database**: SQL Server table
  - `ConsentRequests`: Stores complete consent request lifecycle

### Separation from M2

The M3 module is completely separate from existing M2 (HIP) code:
- New controllers in `Controllers/Consent/` and `Controllers/Callback/`
- New service interfaces in `Services/Interfaces/`
- New service implementations in `Services/Implementations/`
- New repository in `Data/Repositories/`
- New entities in `Models/Entities/`
- New request/response models in `Models/Request/` and `Models/Response/`

No modifications to M2 code were made.

## Consent Request Lifecycle

```
User requests consent (Frontend)
         ↓
POST /api/hiecm/consent/v3/request/init
         ↓
Insert ConsentRequests with Status = REQUESTED
         ↓
Call ABDM API to send consent request
         ↓
ABDM callback: /api/v3/hiu/consent/request/on-init
         ↓
Update ConsentRequestId, Status = INITIATED
         ↓
Patient receives consent notification on ABHA app
         ↓
Patient grants/denies consent
         ↓
ABDM callback: /api/v3/hiu/consent/request/notify
         ↓
Update ConsentId, Status = GRANTED/DENIED
         ↓
If GRANTED, Frontend can fetch records:
    POST /api/hiecm/consent/v3/fetch
         ↓
    Call ABDM API to fetch consent artefact
         ↓
    ABDM callback: /api/v3/hiu/consent/on-fetch
         ↓
    Update Status = ARTEFACT_FETCHED
         ↓
    Store permission details, date range, purpose
         ↓
Frontend can now view health records
```

## API Endpoints

### 1. Initiate Consent Request

```http
POST /api/hiecm/consent/v3/request/init
Authorization: Bearer {accessToken}
Content-Type: application/json

{
  "consent": {
    "purpose": {
      "text": "Treatment",
      "code": "TREATMENT"
    },
    "patient": {
      "id": "patient@sbx"
    },
    "hiu": {
      "id": "hiu-id"
    },
    "requester": {
      "name": "HIU Name",
      "identifier": {
        "type": "HIP-ID",
        "value": "hiu-id",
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
      "frequency": {
        "unit": "DAY",
        "value": 1,
        "repeats": 30
      }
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
    "requestId": "uuid",
    "patientAbhaAddress": "patient@sbx"
  },
  "correlationId": "correlation-id"
}
```

### 2. Check Consent Status

```http
POST /api/hiecm/consent/v3/request/status
Authorization: Bearer {accessToken}
Content-Type: application/json

{
  "requestId": "request-id",
  "consentRequestId": "consent-request-id-from-on-init"
}
```

**Response (200 OK):**
```json
{
  "success": true,
  "statusCode": 200,
  "message": "Status check initiated",
  "data": {
    "requestId": "request-id",
    "consentRequestId": "consent-request-id"
  },
  "correlationId": "correlation-id"
}
```

### 3. Fetch Consent Artefact (After GRANTED)

```http
POST /api/hiecm/consent/v3/fetch
Authorization: Bearer {accessToken}
Content-Type: application/json

{
  "consentId": "consent-id-from-on-notify",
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
    "requestId": "request-id",
    "consentId": "consent-id"
  },
  "correlationId": "correlation-id"
}
```

### 4. Get Pending Requests

```http
GET /api/hiecm/consent/v3/requests/pending/{patientAbhaAddress}
Authorization: Bearer {accessToken}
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
        "requestId": "request-id",
        "consentRequestId": "consent-request-id",
        "consentId": null,
        "patientAbhaAddress": "patient@sbx",
        "hipId": "hip-id",
        "purposeText": "Treatment",
        "status": "PENDING",
        "artefactFetched": false,
        "createdAtUtc": "2024-01-15T10:00:00Z",
        "approvedAtUtc": null,
        "rejectedAtUtc": null,
        "hiTypes": ["DiagnosticReport"]
      }
    ],
    "count": 1
  },
  "correlationId": "correlation-id"
}
```

### 5. Get Approved Requests

```http
GET /api/hiecm/consent/v3/requests/approved/{patientAbhaAddress}
Authorization: Bearer {accessToken}
```

### 6. Get All Requests with Pagination

```http
GET /api/hiecm/consent/v3/requests/{patientAbhaAddress}?pageNumber=1&pageSize=10
Authorization: Bearer {accessToken}
```

### 7. Get Request Details

```http
GET /api/hiecm/consent/v3/request-details/{consentRequestId}
Authorization: Bearer {accessToken}
```

### 8. Get Request by ConsentId

```http
GET /api/hiecm/consent/v3/by-consent-id/{consentId}
Authorization: Bearer {accessToken}
```

## Callback Endpoints

All callbacks return **202 Accepted** and process asynchronously.

### 1. On-Init Callback

Called when ABDM receives and validates the consent request.

```http
POST /api/v3/hiu/consent/request/on-init
Content-Type: application/json

{
  "requestId": "request-id",
  "timestamp": "2024-01-15T10:05:00Z",
  "acknowledgement": {
    "status": "OK",
    "consentRequestId": "new-consent-request-id-assigned-by-abdm"
  }
}
```

**Updates Database:**
- ConsentRequestId ← new-consent-request-id-assigned-by-abdm
- Status ← INITIATED
- ResponsePayload ← complete response

### 2. On-Status Callback

Called in response to status check request.

```http
POST /api/v3/hiu/consent/request/on-status
Content-Type: application/json

{
  "requestId": "request-id",
  "timestamp": "2024-01-15T10:10:00Z",
  "consentRequest": {
    "id": "consent-request-id",
    "status": "PENDING"
  }
}
```

**Updates Database:**
- Status ← PENDING (or GRANTED, DENIED, etc.)
- ResponsePayload ← complete response

### 3. Notify Callback

Called when patient grants or denies consent.

```http
POST /api/v3/hiu/consent/request/notify
Content-Type: application/json

{
  "notification": {
    "consentRequestId": "consent-request-id",
    "consentId": "new-consent-id-if-granted",
    "status": "GRANTED",
    "signature": "digital-signature"
  }
}
```

**Updates Database:**
- ConsentId ← new-consent-id-if-granted
- Status ← GRANTED or DENIED
- ApprovedAtUtc ← if GRANTED
- RejectedAtUtc ← if DENIED
- ResponsePayload ← complete response

### 4. On-Fetch Callback

Called when artefact is fetched.

```http
POST /api/v3/hiu/consent/on-fetch
Content-Type: application/json

{
  "requestId": "request-id",
  "timestamp": "2024-01-15T10:20:00Z",
  "consentArtefacts": [
    {
      "consentId": "consent-id",
      "createdAt": "2024-01-15T10:15:00Z",
      "expiresAt": "2024-12-31T23:59:59Z",
      "patient": {
        "id": "patient@sbx"
      },
      "careContexts": [
        {
          "patientReference": "patient-ref",
          "careContextReference": "context-ref"
        }
      ],
      "purpose": {
        "text": "Treatment",
        "code": "TREATMENT"
      },
      "hip": {
        "id": "hip-id"
      },
      "hiTypes": ["DiagnosticReport", "Prescription"],
      "permission": {
        "accessMode": "VIEW",
        "dateRange": {
          "from": "2024-01-01T00:00:00Z",
          "to": "2024-12-31T23:59:59Z"
        },
        "frequency": {
          "unit": "DAY",
          "value": 1,
          "repeats": 30
        }
      },
      "signature": "digital-signature"
    }
  ]
}
```

**Updates Database:**
- ArtefactFetched ← true
- Status ← ARTEFACT_FETCHED
- PermissionFromUtc ← from dateRange
- PermissionToUtc ← to dateRange
- PurposeCode ← from artefact
- PurposeText ← from artefact
- AccessMode ← from artefact
- HiTypesJson ← serialized array
- FrequencyUnit, FrequencyValue, FrequencyRepeats ← from frequency
- ResponsePayload ← complete response

## Database Schema

### ConsentRequests Table

```sql
CREATE TABLE ConsentRequests (
    Id BIGINT IDENTITY(1,1) PRIMARY KEY,
    RequestId NVARCHAR(100) NOT NULL,
    ConsentRequestId NVARCHAR(100) NULL,
    ConsentId NVARCHAR(100) NULL,
    PatientAbhaAddress NVARCHAR(150) NOT NULL,
    PatientAbhaNumber NVARCHAR(50) NULL,
    HipId NVARCHAR(100) NOT NULL,
    HiuId NVARCHAR(100) NULL,
    PurposeCode NVARCHAR(50) NULL,
    PurposeText NVARCHAR(200) NULL,
    HiTypesJson NVARCHAR(MAX) NULL,
    PermissionFromUtc DATETIME2 NULL,
    PermissionToUtc DATETIME2 NULL,
    AccessMode NVARCHAR(50) NULL,
    FrequencyUnit NVARCHAR(50) NULL,
    FrequencyValue INT NULL,
    FrequencyRepeats INT NULL,
    Status NVARCHAR(50) NOT NULL DEFAULT 'CREATED',
    ArtefactFetched BIT NOT NULL DEFAULT 0,
    CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAtUtc DATETIME2 NULL,
    ApprovedAtUtc DATETIME2 NULL,
    RejectedAtUtc DATETIME2 NULL,
    RequestPayload NVARCHAR(MAX) NULL,
    ResponsePayload NVARCHAR(MAX) NULL,

    INDEX IX_ConsentRequests_ConsentId NONCLUSTERED (ConsentId),
    INDEX IX_ConsentRequests_RequestId NONCLUSTERED (RequestId),
    INDEX IX_ConsentRequests_Status NONCLUSTERED (Status),
    INDEX IX_ConsentRequests_AbhaAddress NONCLUSTERED (PatientAbhaAddress)
);
```

## Status Values

The consent request progresses through these statuses:

1. **CREATED** - Initial state when inserted
2. **REQUESTED** - After initiating request with ABDM
3. **INITIATED** - After receiving on-init callback (ConsentRequestId assigned)
4. **PENDING** - After status check, awaiting patient action
5. **GRANTED** - Patient approved the consent (ConsentId assigned)
6. **DENIED** - Patient rejected the consent
7. **ARTEFACT_FETCHED** - Consent artefact successfully retrieved
8. **FAILED** - Error occurred

## Frontend Display Logic

### Pending Section (User Actions Required)
- Show requests with Status in (REQUESTED, INITIATED, PENDING)
- Display: Patient ABHA, Purpose, Date Range, "Waiting for patient approval"
- Buttons: Refresh Status

### Approved Section (Ready to Fetch Records)
- Show requests with Status = GRANTED
- Display: Patient ABHA, Purpose, Approved Date, "Approval received"
- Buttons: Fetch Records

### Fetched Section (Records Available)
- Show requests with Status = ARTEFACT_FETCHED and ArtefactFetched = true
- Display: Patient ABHA, Purpose, HI Types, Permission Details
- Buttons: View Records

### All Requests
- Paginated view with filters by status, patient, date range
- Show all request lifecycle details

## Error Handling

All endpoints:
- Validate input parameters
- Return appropriate HTTP status codes (200, 202, 400, 404, 500)
- Log correlation ID for tracking
- Include error messages in response
- Handle exceptions gracefully

## Security Considerations

1. **Authorization**: All endpoints require Bearer token (access token from ABDM)
2. **Headers**: Requests include X-HIP-ID, REQUEST-ID, TIMESTAMP headers
3. **Callbacks**: Validate ABDM callback signatures (when implemented)
4. **Data**: Store request/response payloads for audit trail
5. **Sensitive Data**: Do not log patient PII beyond ABHA address

## Integration Points

### With ABDM Gateway
- POST /api/hiecm/consent/v3/request/init
- POST /api/hiecm/consent/v3/request/status
- POST /api/hiecm/consent/v3/fetch
- POST /api/hiecm/consent/v3/request/hiu/on-notify

### With Frontend
- GET endpoints for displaying request lists
- POST endpoints for initiating actions
- Polling for status updates (optional websocket in future)

### With CallbackLogs
- Every callback is logged for audit and debugging
- Includes RequestId, CallbackType, Payload, Timestamp

## Testing

### Manual Testing Endpoints

1. **Initiate Consent:**
   ```powershell
   $token = "your-access-token"
   $body = @{
       consent = @{
           patient = @{ id = "patient@sbx" }
           hiu = @{ id = "your-hiu-id" }
           purpose = @{ code = "TREATMENT"; text = "Treatment" }
           hiTypes = @("DiagnosticReport")
           permission = @{
               accessMode = "VIEW"
               dateRange = @{
                   from = "2024-01-01T00:00:00Z"
                   to = "2024-12-31T23:59:59Z"
               }
           }
       }
   } | ConvertTo-Json

   Invoke-RestMethod -Uri "http://localhost:5000/api/hiecm/consent/v3/request/init" `
       -Method POST -Headers @{Authorization="Bearer $token"} -Body $body -ContentType "application/json"
   ```

2. **Get Pending Requests:**
   ```powershell
   Invoke-RestMethod -Uri "http://localhost:5000/api/hiecm/consent/v3/requests/pending/patient@sbx" `
       -Method GET -Headers @{Authorization="Bearer $token"}
   ```

## Deployment Checklist

- [ ] Database table created with correct schema
- [ ] Connection string configured in appsettings.json
- [ ] Services registered in ServiceCollectionExtensions
- [ ] Controllers routing configured
- [ ] ABDM Gateway URL configured in AbdmGatewaySettings
- [ ] Access token generation working
- [ ] Callback URLs configured in ABDM gateway
- [ ] HTTPS enabled for production
- [ ] Logging configured
- [ ] Error handling tested
- [ ] Performance testing completed

## Future Enhancements

1. **WebSocket Support**: Real-time status updates instead of polling
2. **Signature Validation**: Verify ABDM callback signatures
3. **Consent Revocation**: Allow patients to revoke granted consent
4. **Audit Dashboard**: Visual representation of consent lifecycle
5. **Batch Operations**: Initiate multiple consent requests
6. **Advanced Filtering**: Filter by status, date range, HI type
7. **Export**: Export consent history for compliance
