# Consent API Implementation Guide

## Overview
This implementation provides two consent-related APIs for ABDM (Ayushman Bharat Digital Mission) integration in your ASP.NET Core application.

---

## API 1: Callback API to HIP when Consent is APPROVED/REVOKED

### Endpoint Details
- **URL**: `{callbackURL}/api/v3/consent/request/hip/notify`
- **Method**: `POST`
- **Response Status**: `202 Accepted`
- **Controller**: `ConsentCallbackController` (Controllers/Callback/ConsentCallbackController.cs)

### Required Headers
| Header | Example | Description |
|--------|---------|-------------|
| REQUEST-ID | 18235d89-cb13-479d-ad71-7a57d5f669a8 | Unique UUID for tracking end-to-end request transaction |
| TIMESTAMP | 2022-10-06T10:10:00.587Z | Actual time when request was initiated (ISO DateTime format) |
| X-HIP-ID | eyJhbGciOiJSUzUxMiJ9.eyJzdWIiOiIx | Identifier to the health information provider |

### Request Body
```json
{
  "consentId": "3fa85f64-5717-4562b3fc-2c963f66afa6",
  "status": "GRANTED",
  "createdAt": "2024-05-01T05:10:20.123Z",
  "patient": {
    "id": "abc@abdm"
  },
  "hip": "ABDM_HIP",
  "purpose": {
    "text": "Care Management",
    "code": "CAREMGT",
    "refUri": "www.test.com"
  },
  "hiu": "Sub_HIU",
  "requester": {
    "name": "Smith",
    "identifier": {
      "type": "REGN01",
      "value": "MH1001",
      "system": "https://www.mciindia.org"
    }
  },
  "hiTypes": ["OPCONSULTATION", "WELLNESSRECORD"],
  "permission": {
    "accessMode": "VIEW",
    "dateRange": {
      "from": "2023-05-09T08:58:09.738Z",
      "to": "2023-05-10T08:58:09.738Z"
    },
    "dataEraseAt": "2023-05-25T08:58:09.738Z",
    "frequency": {
      "unit": "HOUR",
      "value": 1,
      "repeats": 0
    }
  },
  "signature": "e8nY601CYDsC0FKoDjSp+7GeQ2s2R8o...",
  "grantAcknowledgement": false
}
```

### Response
```
Status: 202 Accepted
```

### Implementation Location
- **Request Model**: `Models/Request/ConsentRequests.cs` - `ConsentHipNotifyRequest` class
- **Response Model**: `Models/Response/ConsentResponses.cs` - `ConsentHipNotifyResponse` class
- **Controller Method**: `NotifyConsentRequest()` in `ConsentCallbackController`

### Key Features
1. ✅ Validates all required headers (REQUEST-ID, TIMESTAMP, X-HIP-ID)
2. ✅ Logs all callback requests for audit trail
3. ✅ Stores callback details in `CallbackLogRepository`
4. ✅ Comprehensive error handling
5. ✅ Structured logging with correlation IDs

### TODO - Business Logic Implementation
Add your implementation in the `ProcessConsentNotification()` method:
- Validate signature of consent artefact
- Update consent status in database (GRANTED or REVOKED)
- Trigger workflows based on consent status
- Handle care context references if applicable

---

## API 2: HIP Response to Consent Notification

### Endpoint Details
- **URL**: `/api/hiecm/consent/v3/request/hip/on-notify`
- **Method**: `POST`
- **Response Status**: `202 Accepted`
- **Controller**: `ConsentCallbackController` (Controllers/Callback/ConsentCallbackController.cs)

### Required Headers
| Header | Example | Description |
|--------|---------|-------------|
| REQUEST-ID | 18235d89-cb13-479d-ad71-7a57d5f669a8 | Unique UUID for tracking end-to-end request transaction |
| TIMESTAMP | 2022-10-06T10:10:00.587Z | Actual time when request was initiated (ISO DateTime format) |
| X-CM-ID | sbx | Suffix of the consent manager to which the request was intended |

### Request Body
```json
{
  "acknowledgement": {
    "status": "OK",
    "consentId": "e3c74829-3f82-4f94-959e-e10f57bcd57b"
  },
  "error": {
    "code": "ABDM-1001",
    "message": "unable to connect database"
  },
  "response": {
    "requestId": "6f0b4665-a915-4c92-aa36-65afb4a2cd71"
  }
}
```

### Response
```
Status: 202 Accepted
```

### Implementation Location
- **Request Model**: `Models/Request/ConsentRequests.cs` - `ConsentHipOnNotifyRequest` class
- **Response Model**: `Models/Response/ConsentResponses.cs` - `ConsentHipOnNotifyResponse` class
- **Controller Method**: `OnNotifyConsentResponse()` in `ConsentCallbackController`

### Key Features
1. ✅ Validates all required headers (REQUEST-ID, TIMESTAMP, X-CM-ID)
2. ✅ Handles both successful acknowledgement and error responses
3. ✅ Logs all responses for audit trail
4. ✅ Stores response details in `CallbackLogRepository`
5. ✅ Comprehensive error handling

### TODO - Business Logic Implementation
Add your implementation in the `ProcessConsentOnNotifyResponse()` method:
- Validate response structure
- Update transaction status based on acknowledgement
- Handle error responses with proper logging
- Trigger next steps in workflow
- Store audit trail

---

## File Structure

### New Files Created
```
Models/
├── Request/
│   └── ConsentRequests.cs          (New)
└── Response/
    └── ConsentResponses.cs          (New)

Controllers/
└── Callback/
    └── ConsentCallbackController.cs (New)
```

### Modified Files
```
Helpers/
└── AbdmConstants.cs                (Updated)
    - Added: CallbackConsentOnNotify constant
```

---

## Model Classes

### Request Models

#### ConsentHipNotifyRequest
Main request model for consent notification callback with properties:
- ConsentId: The consent artefact ID
- Status: GRANTED or REVOKED
- CreatedAt: Timestamp of consent creation
- Patient: Patient information (ABHA address)
- Purpose: Purpose details with code and reference
- Hiu: Health information user ID
- Requester: Requester information with identifier
- HiTypes: Types of documents (OPCONSULTATION, WELLNESSRECORD, etc.)
- Permission: Access permissions with date range and frequency
- Signature: Digital signature of consent artefact
- GrantAcknowledgement: Boolean flag for acknowledgement

#### ConsentHipOnNotifyRequest
Response model from HIP containing:
- Acknowledgement: Status and consent ID
- Error: Optional error code and message
- Response: Request ID from original callback

### Response Models

#### ConsentHipNotifyResponse
- Status: "202 Accepted"
- Message: Success message

#### ConsentHipOnNotifyResponse
- Status: "202 Accepted"
- Message: Success message

---

## Testing the APIs

### Using cURL

#### Test Consent Notify Endpoint
```bash
curl -X POST "https://localhost:5001/api/v3/consent/request/hip/notify" \
  -H "REQUEST-ID: 18235d89-cb13-479d-ad71-7a57d5f669a8" \
  -H "TIMESTAMP: 2024-05-06T10:10:00.587Z" \
  -H "X-HIP-ID: eyJhbGciOiJSUzUxMiJ9.eyJzdWIiOiIxODQ0MzgxMDgwNjQ0MEBhYmRt" \
  -H "Content-Type: application/json" \
  -d '{
    "consentId": "3fa85f64-5717-4562b3fc-2c963f66afa6",
    "status": "GRANTED",
    "createdAt": "2024-05-01T05:10:20.123Z",
    "patient": {"id": "abc@abdm"},
    "hip": "ABDM_HIP",
    "purpose": {
      "text": "Care Management",
      "code": "CAREMGT",
      "refUri": "www.test.com"
    },
    "hiu": "Sub_HIU",
    "requester": {
      "name": "Smith",
      "identifier": {
        "type": "REGN01",
        "value": "MH1001",
        "system": "https://www.mciindia.org"
      }
    },
    "hiTypes": ["OPCONSULTATION", "WELLNESSRECORD"],
    "permission": {
      "accessMode": "VIEW",
      "dateRange": {
        "from": "2023-05-09T08:58:09.738Z",
        "to": "2023-05-10T08:58:09.738Z"
      },
      "dataEraseAt": "2023-05-25T08:58:09.738Z",
      "frequency": {
        "unit": "HOUR",
        "value": 1,
        "repeats": 0
      }
    },
    "signature": "e8nY601CYDsC0FKoDjSp+7GeQ2s2R8o...",
    "grantAcknowledgement": false
  }'
```

#### Test Consent On-Notify Endpoint
```bash
curl -X POST "https://localhost:5001/api/hiecm/consent/v3/request/hip/on-notify" \
  -H "REQUEST-ID: 18235d89-cb13-479d-ad71-7a57d5f669a8" \
  -H "TIMESTAMP: 2024-05-06T10:10:00.587Z" \
  -H "X-CM-ID: sbx" \
  -H "Content-Type: application/json" \
  -d '{
    "acknowledgement": {
      "status": "OK",
      "consentId": "e3c74829-3f82-4f94-959e-e10f57bcd57b"
    },
    "response": {
      "requestId": "6f0b4665-a915-4c92-aa36-65afb4a2cd71"
    }
  }'
```

---

## Integration with Existing Code

### Logging
The implementation uses the existing `ILogger<ConsentCallbackController>` pattern:
```csharp
_logger.LogInformation("Received Consent Notify callback | RequestId: {RequestId}", requestId);
```

### Callback Audit Trail
The implementation stores callbacks in the existing database:
```csharp
await _callbackLogRepository.InsertCallbackLogAsync(new CallbackLogEntity
{
    RequestId = requestId,
    CallbackType = AbdmConstants.CallbackConsentNotify,
    RequestBody = JsonSerializer.Serialize(request),
    ReceivedAtUtc = DateTime.UtcNow
});
```

### Error Handling
Follows your existing error handling pattern with 202 Accepted responses per ABDM specifications.

---

## Next Steps

1. **Implement Business Logic**
   - Add signature validation in `ProcessConsentNotification()`
   - Update database with consent status
   - Implement workflow triggers

2. **Database Integration**
   - Create entities for storing consent details
   - Create repository methods for consent operations
   - Add migration scripts

3. **Testing**
   - Write unit tests for the controller endpoints
   - Write integration tests for the business logic
   - Test with actual ABDM test environment

4. **Security**
   - Implement signature validation (already mentioned in TODO)
   - Add request validation attributes
   - Consider adding authorization attributes if needed

5. **Monitoring**
   - Set up alerts for failed consent operations
   - Monitor callback processing latency
   - Track consent acceptance/rejection rates

---

## Constants Added

```csharp
// In Helpers/AbdmConstants.cs
public const string CallbackConsentOnNotify = "CONSENT_HIP_ON_NOTIFY";
```

This constant is used for categorizing callbacks in the audit log.

---

## Notes

- Both endpoints return **202 Accepted** status as per ABDM specifications
- All required headers are validated before processing
- Comprehensive logging is implemented for debugging and auditing
- Error handling ensures callbacks are logged even if processing fails
- JSON serialization uses snake_case property names as per ABDM API specifications
- The implementation is ready for hot reload during development
