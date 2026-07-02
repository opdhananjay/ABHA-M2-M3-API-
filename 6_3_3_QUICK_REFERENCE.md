# 6.3.3 Implementation - Quick Reference

## What Was Implemented

### Complete 6.3.3 Data Flow Support
✅ Health Information Request callback endpoint
✅ Database entity and repository layer
✅ Service layer with validation and consent verification
✅ Encryption parameters extraction and storage
✅ Error handling and status tracking
✅ Audit logging with full payload storage

## Key Components Created

### 1. Entity Layer
- `HealthInformationRequestEntity.cs` - 18 properties covering all 6.3.3 spec requirements

### 2. Repository Layer
- `IHealthInformationRequestRepository.cs` - 9 repository methods
- `HealthInformationRequestRepository.cs` - Full ADO.NET implementation with SQL queries

### 3. Service Layer
- Updated `IConsentGrantService` with new 11-parameter signature
- Implemented `ProcessHealthInformationRequestCallback()` with:
  - 6-step validation and processing flow
  - Consent verification
  - Date range validation
  - Database storage
  - Automatic 6.3.4 acknowledgement sending
  - Error handling with status update

### 4. Controller
- Enhanced `HealthInformationRequest()` method in `ConsentCallbackController.cs`
- Parses encryption parameters from keyMaterial
- Extracts all ABDM 6.3.3 spec fields

### 5. Dependency Injection
- Registered `IHealthInformationRequestRepository` in ServiceCollectionExtensions

### 6. Database
- Created migration script: `003_CreateHealthInformationRequests.sql`
- Includes 5 indexes for query optimization

## API Endpoint

```
POST /api/v3/hip/health-information/request

Headers:
- Authorization: Bearer {JWT_TOKEN}
- REQUEST-ID: {UUID}
- TIMESTAMP: {ISO_DATETIME}
- X-HIP-ID: {PROVIDER_ID}

Request Body:
{
  "hiRequest": {
    "consent": { "id": "..." },
    "dateRange": { "from": "...", "to": "..." },
    "dataPushUrl": "https://...",
    "keyMaterial": {
      "cryptoAlg": "ECDH",
      "curve": "Curve25519",
      "dhPublicKey": { "expiry": "...", "parameters": "...", "keyValue": "..." },
      "nonce": "..."
    }
  }
}

Response: 202 Accepted
```

## Processing Logic

```
1. Validate Headers ✓
   └─ REQUEST-ID, TIMESTAMP, X-HIP-ID, Authorization

2. Validate Body ✓
   └─ ConsentId required

3. Fetch Consent ✓
   └─ Verify exists in database

4. Verify Status ✓
   └─ Must be GRANTED

5. Validate DateRange ✓
   └─ Must be within consent PermissionFromUtc/PermissionToUtc

6. Store Request ✓
   └─ Insert into HealthInformationRequests table
   └─ Status: RECEIVED

7. Send 6.3.4 Ack ✓
   └─ POST to /api/hiecm/data-flow/v3/health-information/hip/on-request
   └─ sessionStatus: ACKNOWLEDGED

8. Update Status ✓
   └─ Mark as ACKNOWLEDGED in database

9. Return 202 ✓
   └─ Async processing begins
```

## Database Table Structure

```
HealthInformationRequests
├─ Id (PK)
├─ TransactionId (UNIQUE)
├─ RequestId
├─ ConsentId (INDEX)
├─ DateRangeFrom / DateRangeTo
├─ DataPushUrl
├─ CryptoAlgorithm / Curve / DhPublicKey / Nonce
├─ Status (INDEX) - RECEIVED|ACKNOWLEDGED|DATA_FETCHED|ENCRYPTED|PUSHED|ERROR
├─ ReceivedAtUtc (INDEX)
├─ AcknowledgedAtUtc
├─ PushedAtUtc
├─ UpdatedAtUtc
├─ RequestPayload (full JSON for debugging)
└─ ErrorDetails
```

## Status Transitions

```
RECEIVED
   ↓
ACKNOWLEDGED (6.3.4 sent)
   ↓
DATA_FETCHED (HI data retrieved from system)
   ↓
ENCRYPTED (Data encrypted with patient's public key)
   ↓
PUSHED (6.3.5 data push complete)

Any step can → ERROR (with error details)
```

## Required Next Steps

1. **Run Database Migration**
   ```sql
   -- Execute this file in ABDM_Middleware database:
   DB/Schema/003_CreateHealthInformationRequests.sql
   ```

2. **Test Endpoint**
   - Use Postman or similar
   - Send valid 6.3.3 payload
   - Verify 202 response
   - Check HealthInformationRequests table for inserted record

3. **Implement 6.3.5** (Data Push)
   - Create background job/service
   - Fetch data from HIP system
   - Encrypt using dhPublicKey
   - POST to DataPushUrl
   - Update status to PUSHED

## Error Scenarios Handled

- Missing required headers → 400 BadRequest
- Missing ConsentId in body → 400 BadRequest
- Consent not found → 500 InternalServerError (logged as ERROR status)
- Consent not GRANTED → 500 InternalServerError
- DateRange outside consent permission → 500 InternalServerError
- Database errors → 500 InternalServerError (status marked ERROR)
- Network errors → 500 InternalServerError
- All errors logged with full context and traceable by RequestId

## Files Modified Summary

| File | Type | Action |
|------|------|--------|
| ConsentCallbackController.cs | Controller | Added encryption parameter extraction |
| ConsentGrantService.cs | Service | Updated signature + full implementation |
| IConsentGrantService.cs | Interface | Updated signature (11 params) |
| ServiceCollectionExtensions.cs | DI | Registered repository |
| HealthInformationRequestEntity.cs | Entity | Created (18 properties) |
| IHealthInformationRequestRepository.cs | Interface | Created (9 methods) |
| HealthInformationRequestRepository.cs | Implementation | Created (full ADO.NET) |
| 003_CreateHealthInformationRequests.sql | Migration | Created (table + indexes) |

## Build Status
✅ **Successful** - All code compiles with no errors or warnings

## Logging
All operations logged at INFO level for success and WARNING/ERROR for issues:
- Request received
- Consent validation
- Data storage
- Acknowledgement sending
- Status updates
- Error conditions with full exception details
