# 6.3.3 Health Information Request - Implementation Summary

## Overview
This document summarizes the implementation of 6.3.3 (Health Information Request callback) for the ABDM Middleware API. This is the callback triggered by HIE-CM to notify HIP about health information requests from HIU.

## What is 6.3.3?
**Data Flow - Health Information Request (HIP Callback)**

When an HIU requests health information from a HIP via the ABDM gateway:
1. HIE-CM receives the request from HIU
2. Validates the request against patient's consent
3. Calls HIP's 6.3.3 callback endpoint with request details
4. HIP receives request, stores it, and sends 6.3.4 acknowledgement
5. HIP processes request and pushes encrypted data via 6.3.5

## Implementation Details

### 1. Database Entity
**File:** `WEBABDMM2API/Models/Entities/HealthInformationRequestEntity.cs`

Stores health information request details including:
- `TransactionId`: Unique request identifier
- `ConsentId`: Consent being used for this HI request
- `DateRangeFrom/To`: Date range for requested health information
- `DataPushUrl`: Where to send encrypted data (6.3.5)
- `CryptoAlgorithm`, `Curve`, `DhPublicKey`, `Nonce`: Encryption parameters
- `Status`: Request lifecycle (RECEIVED → ACKNOWLEDGED → DATA_FETCHED → ENCRYPTED → PUSHED)
- Timestamps for audit trail

### 2. Repository Layer
**Interface:** `WEBABDMM2API/Data/Repositories/Interfaces/IHealthInformationRequestRepository.cs`
**Implementation:** `WEBABDMM2API/Data/Repositories/Implementations/HealthInformationRequestRepository.cs`

**Methods:**
- `InsertHealthInformationRequestAsync()` - Store new HI request
- `GetByTransactionIdAsync()` - Retrieve request by TransactionId
- `GetByRequestIdAsync()` - Retrieve request by ABDM RequestId
- `GetPendingRequestsAsync()` - Get requests awaiting processing
- `GetByConsentIdAsync()` - Find all HI requests for a consent
- `UpdateHealthInformationRequestAsync()` - Update request details
- `UpdateStatusToAcknowledgedAsync()` - Mark as acknowledged (6.3.4)
- `UpdateStatusToPushedAsync()` - Mark as pushed (6.3.5 complete)
- `UpdateStatusToErrorAsync()` - Mark as failed with error details

### 3. Service Layer
**File:** `WEBABDMM2API/Services/Implementations/ConsentGrantService.cs`

**New Method:** `ProcessHealthInformationRequestCallback()`

**Processing Flow:**
1. **Validate Inputs** - Check all required parameters
2. **Verify Consent** - Fetch consent from database, confirm it's GRANTED
3. **Validate Date Range** - Ensure requested dates are within consent permission
4. **Store Request** - Insert HealthInformationRequest record in database
5. **Send Acknowledgement** - Call 6.3.4 to acknowledge receipt to ABDM
6. **Update Status** - Mark request as ACKNOWLEDGED
7. **Error Handling** - Catch exceptions and mark request as ERROR

### 4. Controller Endpoint
**File:** `WEBABDMM2API/Controllers/Callback/ConsentCallbackController.cs`

**Endpoint:** `[HttpPost("api/v3/hip/health-information/request")]`

**Headers:**
- `Authorization` - JWT access token from ABDM session API
- `REQUEST-ID` - Unique UUID for tracking
- `TIMESTAMP` - ISO DateTime when request was initiated
- `X-HIP-ID` - Health Information Provider identifier

**Request Body Structure:**
```json
{
  "hiRequest": {
    "consent": {
      "id": "d6a83f24-6c96-421e-b8b8-844e5344ef69"
    },
    "dateRange": {
      "from": "1924-07-09T12:05:57.151Z",
      "to": "2024-07-17T12:05:57.151Z"
    },
    "dataPushUrl": "https://webhook.site/2cfcc184-5d29-4e2c-974d3e56cbaa5cc1/v3/data/push",
    "keyMaterial": {
      "cryptoAlg": "ECDH",
      "curve": "Curve25519",
      "dhPublicKey": {
        "expiry": "2124-12-09T00:00:00.000Z",
        "parameters": "Curve25519/32byte random key",
        "keyValue": "BCpsBW37KgfLyjxJK0zHHG26hDjxzK368DEO4PapzFhQM0cghZziKuvJh5/anTnHitVHKMn0Owr1HvcH1fm0DpA="
      },
      "nonce": "0ka0stPfqmXWhX+ODC/iOFMO0PXFdRjBdcEGbv55qqc="
    }
  }
}
```

**Response:** 202 Accepted (acknowledgement sent in 6.3.4)

### 5. Database Migration
**File:** `DB/Schema/003_CreateHealthInformationRequests.sql`

Creates `HealthInformationRequests` table with:
- Primary key on `TransactionId` (unique identifier for request)
- Indexes for performance on: ConsentId, RequestId, Status, ReceivedAtUtc
- Storage for full request payload and error details (for debugging)

### 6. Dependency Injection
**File:** `WEBABDMM2API/Extensions/ServiceCollectionExtensions.cs`

Registered:
```csharp
services.AddScoped<IHealthInformationRequestRepository, HealthInformationRequestRepository>();
```

Service automatically receives injected `IDbConnectionFactory` and `ILogger`.

## Data Flow Diagram

```
┌─────────────────────────────────────────────────────────────────┐
│ HIU requests health information via ABDM Gateway                │
└─────────────────────────────────────────────────────────────────┘
                            ↓
┌─────────────────────────────────────────────────────────────────┐
│ 6.3.3 - ABDM calls HIP callback endpoint                        │
│ POST /api/v3/hip/health-information/request                     │
│ With: ConsentId, DateRange, DataPushUrl, Encryption params      │
└─────────────────────────────────────────────────────────────────┘
                            ↓
        ┌───────────────────┬───────────────────┐
        │                   │                   │
    VALIDATE           STORE IN DB        SEND ACK (6.3.4)
    - Consent          - TransactionId    - POST /api/hiecm/...
    - DateRange        - All parameters   - Status: ACKNOWLEDGED
    - DataPushUrl      - Status: RECEIVED
        │                   │                   │
        └───────────────────┴───────────────────┘
                            ↓
            RESPONSE: 202 Accepted
                (async processing begins)
                            ↓
        ┌───────────────────┬───────────────────┐
        │                   │                   │
    FETCH HI DATA       ENCRYPT DATA        PUSH DATA (6.3.5)
    - Query database    - Using dhPublicKey - POST to DataPushUrl
    - Filter by HiTypes - Using Curve      - Status: PUSHED
    - Apply DateRange   - Using Nonce
        │                   │                   │
        └───────────────────┴───────────────────┘
```

## Key Design Decisions

### 1. Separate Entity for HI Requests
**Why:** ConsentGrant table stores consent artifacts (6.3.1-6.3.2), but health information requests need their own tracking:
- Multiple HI requests can be made against one consent
- Each HI request has independent status tracking
- Encryption parameters are request-specific, not consent-specific
- Separate table allows for independent data retention policies

### 2. Status-Based Processing
**Why:** Different stages of processing need to be tracked:
- `RECEIVED` - Initial callback received
- `ACKNOWLEDGED` - HIP acknowledged to ABDM (6.3.4 sent)
- `DATA_FETCHED` - HI data retrieved from HIP system
- `ENCRYPTED` - Data encrypted using patient's public key
- `PUSHED` - Data successfully pushed to HIU (6.3.5 complete)
- `ERROR` - Processing failed with details

### 3. Full Payload Storage
**Why:** Store entire request JSON for:
- Debugging issues if something goes wrong
- Audit trail compliance
- Re-processing if needed
- Request replay for testing

### 4. Encryption Parameters as JSON
**Why:** Keep dhPublicKey as JSON string rather than decomposing:
- Preserves exact structure needed for decryption on HIU side
- Simplifies future changes to encryption format
- Allows auditing of exact parameters received

## Testing Checklist

- [ ] Database migration script runs successfully
- [ ] HealthInformationRequests table created with proper schema
- [ ] POST /api/v3/hip/health-information/request endpoint accepts valid payload
- [ ] Validates missing headers (returns 400)
- [ ] Validates missing ConsentId in body (returns 400)
- [ ] Fetches consent and validates GRANTED status
- [ ] Validates DateRange against consent PermissionFromUtc/PermissionToUtc
- [ ] Stores request in database with all parameters
- [ ] Calls 6.3.4 acknowledgement endpoint
- [ ] Updates status to ACKNOWLEDGED after 6.3.4 response
- [ ] Returns 202 Accepted to ABDM
- [ ] Error cases properly logged and marked as ERROR status
- [ ] Encryption parameters correctly extracted and stored from keyMaterial

## Future Implementation (TODO)

### 6.3.5 Data Push
- Background job to fetch HI data for pending requests
- Filter by HiTypes specified in consent
- Encrypt data using dhPublicKey and curve
- POST encrypted data to dataPushUrl
- Update status to PUSHED on success

### Monitoring & Alerts
- Track requests in ERROR status
- Alert on requests stuck in intermediate states
- Monitor data push latencies
- Validate encryption parameters format

## Related Files Modified

1. ✅ `Controllers/Callback/ConsentCallbackController.cs` - Added/updated 6.3.3 handler
2. ✅ `Services/Implementations/ConsentGrantService.cs` - Updated service signature + implementation
3. ✅ `Services/Interfaces/IConsentGrantService.cs` - Updated interface
4. ✅ `Extensions/ServiceCollectionExtensions.cs` - Registered new repository
5. ✅ Created `Models/Entities/HealthInformationRequestEntity.cs`
6. ✅ Created `Data/Repositories/Interfaces/IHealthInformationRequestRepository.cs`
7. ✅ Created `Data/Repositories/Implementations/HealthInformationRequestRepository.cs`
8. ✅ Created `DB/Schema/003_CreateHealthInformationRequests.sql`

## Build Status
✅ All code compiles successfully with no errors or warnings.

## Next Steps
1. Run `DB/Schema/003_CreateHealthInformationRequests.sql` in your ABDM_Middleware database
2. Test 6.3.3 endpoint with sample payload
3. Verify data is stored correctly in HealthInformationRequests table
4. Implement 6.3.4 HealthInformationOnRequest acknowledgement response handling
5. Begin work on 6.3.5 data push implementation
