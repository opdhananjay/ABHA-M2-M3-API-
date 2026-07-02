# Consent API Integration Overview

## Architecture

```
┌─────────────────────────────────────────────────────────────────┐
│                     ABDM (Gateway)                              │
└────────────────────────┬──────────────────────────────────────────┘
                         │
         ┌───────────────┼───────────────┐
         │               │               │
         ▼               ▼               ▼
    ┌─────────┐     ┌─────────┐     ┌──────────┐
    │Consent  │     │Health   │     │Data Flow │
    │Notify   │     │Info Req │     │Callbacks │
    └─────────┘     └─────────┘     └──────────┘
         │               │               │
         └───────────────┼───────────────┘
                         │
         ┌───────────────▼───────────────────────────┐
         │    ConsentCallbackController              │
         │  ✓ NotifyConsentRequest()                 │
         │  ✓ OnNotifyConsentResponse()              │
         └───────────────┬───────────────────────────┘
                         │
         ┌───────────────▼───────────────────────────┐
         │    Request/Response Models                │
         │  ✓ ConsentHipNotifyRequest                │
         │  ✓ ConsentHipOnNotifyRequest              │
         │  ✓ ConsentHipNotifyResponse               │
         │  ✓ ConsentHipOnNotifyResponse             │
         └───────────────┬───────────────────────────┘
                         │
         ┌───────────────▼───────────────────────────┐
         │    Business Logic (TODO)                  │
         │  ✓ ProcessConsentNotification()           │
         │  ✓ ProcessConsentOnNotifyResponse()       │
         └───────────────┬───────────────────────────┘
                         │
         ┌───────────────▼───────────────────────────┐
         │    Database & Logging                     │
         │  ✓ CallbackLogRepository                  │
         │  ✓ ILogger<ConsentCallbackController>     │
         └───────────────────────────────────────────┘
```

---

## Request Flow

### Consent Notification Flow (API 1)

```
1. ABDM Gateway sends consent notification
   ↓
   POST /api/v3/consent/request/hip/notify
   Headers: REQUEST-ID, TIMESTAMP, X-HIP-ID
   Body: {consentId, status, patient, ...}
   ↓
2. ConsentCallbackController.NotifyConsentRequest()
   ↓
3. Validate Headers ✓
   ↓
4. Log Callback → CallbackLogRepository
   ↓
5. ProcessConsentNotification() 
   (YOUR BUSINESS LOGIC HERE)
   ↓
6. Return 202 Accepted
   ↓
7. ABDM receives acknowledgment
```

### Consent On-Notify Response Flow (API 2)

```
1. HIP sends response to consent notification
   ↓
   POST /api/hiecm/consent/v3/request/hip/on-notify
   Headers: REQUEST-ID, TIMESTAMP, X-CM-ID
   Body: {acknowledgement, error, response}
   ↓
2. ConsentCallbackController.OnNotifyConsentResponse()
   ↓
3. Validate Headers ✓
   ↓
4. Log Callback → CallbackLogRepository
   ↓
5. Check for acknowledgement or error
   ↓
6. ProcessConsentOnNotifyResponse()
   (YOUR BUSINESS LOGIC HERE)
   ↓
7. Return 202 Accepted
   ↓
8. HIP receives acknowledgment
```

---

## Class Diagram

```
┌────────────────────────────────────────┐
│     ConsentCallbackController          │
├────────────────────────────────────────┤
│ - _callbackLogRepository               │
│ - _logger                              │
├────────────────────────────────────────┤
│ + NotifyConsentRequest()               │
│ + OnNotifyConsentResponse()            │
│ - ProcessConsentNotification()         │
│ - ProcessConsentOnNotifyResponse()     │
└────────────┬─────────────────────────┬─┘
             │                         │
        Uses │                         │ Uses
             │                         │
    ┌────────▼──────────┐    ┌─────────▼──────────────┐
    │ Request Models    │    │ Response Models        │
    ├───────────────────┤    ├────────────────────────┤
    │ConsentHipNotify   │    │ConsentHipNotify        │
    │Request            │    │Response                │
    │                   │    │                        │
    │ConsentHipOnNotify │    │ConsentHipOnNotify      │
    │Request            │    │Response                │
    └───────────────────┘    └────────────────────────┘
```

---

## API Response Lifecycle

```
Request arrives at API endpoint
        │
        ▼
Validate Headers (REQUEST-ID, TIMESTAMP, X-HIP-ID/X-CM-ID)
        │
        ├─ Invalid → Return 400 Bad Request
        │
        └─ Valid ↓

Deserialize JSON body → Request Model
        │
        ├─ Deserialization error → Log & Return 202
        │
        └─ Success ↓

Store in CallbackLogRepository (Audit Trail)
        │
        ▼
Execute Business Logic (ProcessConsent...())
        │
        ├─ Success → Continue
        ├─ Error  → Log Error (still return 202 per spec)
        │
        ▼
Return 202 Accepted
        │
        ▼
Request complete
```

---

## Data Models

### ConsentHipNotifyRequest
```csharp
{
  ConsentId: "3fa85f64-5717-4562b3fc-2c963f66afa6",
  Status: "GRANTED" or "REVOKED",
  CreatedAt: DateTime,
  Patient: { Id: "abc@abdm" },
  Hip: "ABDM_HIP",
  Purpose: {
    Text: "Care Management",
    Code: "CAREMGT",
    RefUri: "www.test.com"
  },
  Hiu: "Sub_HIU",
  Requester: {
    Name: "Smith",
    Identifier: {
      Type: "REGN01",
      Value: "MH1001",
      System: "https://www.mciindia.org"
    }
  },
  HiTypes: ["OPCONSULTATION", "WELLNESSRECORD"],
  Permission: {
    AccessMode: "VIEW",
    DateRange: { From, To },
    DataEraseAt: DateTime,
    Frequency: { Unit, Value, Repeats }
  },
  Signature: "base64-encoded-signature",
  GrantAcknowledgement: false
}
```

### ConsentHipOnNotifyRequest
```csharp
{
  Acknowledgement: {
    Status: "OK",
    ConsentId: "e3c74829-3f82-4f94-959e-e10f57bcd57b"
  },
  Error: {
    Code: "ABDM-1001",
    Message: "unable to connect database"
  },
  Response: {
    RequestId: "6f0b4665-a915-4c92-aa36-65afb4a2cd71"
  }
}
```

---

## Header Requirements

### Consent Notify Headers
| Header | Required | Format | Example |
|--------|----------|--------|---------|
| REQUEST-ID | Yes | UUID | 18235d89-cb13-479d-ad71-7a57d5f669a8 |
| TIMESTAMP | Yes | ISO 8601 | 2022-10-06T10:10:00.587Z |
| X-HIP-ID | Yes | JWT/Identifier | eyJhbGciOiJSUzUxMiJ9... |

### Consent On-Notify Headers
| Header | Required | Format | Example |
|--------|----------|--------|---------|
| REQUEST-ID | Yes | UUID | 18235d89-cb13-479d-ad71-7a57d5f669a8 |
| TIMESTAMP | Yes | ISO 8601 | 2022-10-06T10:10:00.587Z |
| X-CM-ID | Yes | String | sbx |

---

## Implementation Checklist

### ✅ Completed
- [x] Create request models (ConsentHipNotifyRequest, ConsentHipOnNotifyRequest)
- [x] Create response models (ConsentHipNotifyResponse, ConsentHipOnNotifyResponse)
- [x] Create ConsentCallbackController with both endpoints
- [x] Add header validation
- [x] Add callback logging
- [x] Add error handling
- [x] Add comprehensive logging
- [x] Add AbdmConstants for callback types
- [x] Build verification

### ⏳ TODO - Implementation Required
- [ ] Implement signature validation in ProcessConsentNotification()
- [ ] Implement consent status update logic
- [ ] Create ConsentEntity and repository
- [ ] Implement workflow triggers
- [ ] Add error handling for database operations
- [ ] Implement consent revocation logic
- [ ] Create unit tests
- [ ] Create integration tests
- [ ] Test with ABDM sandbox environment
- [ ] Set up monitoring and alerting

---

## Key Design Decisions

1. **202 Accepted Response**
   - Per ABDM specifications, both endpoints return 202
   - Indicates async processing pattern
   - Errors are logged, not thrown in response

2. **Callback Logging**
   - All callbacks stored in database for audit trail
   - Enables debugging and compliance verification
   - Uses existing CallbackLogRepository

3. **Header Validation**
   - Strict validation of required headers
   - Returns 400 if headers missing
   - Logs validation failures

4. **Separation of Concerns**
   - Request/Response models for API contracts
   - Controller handles HTTP concerns
   - ProcessConsent* methods for business logic
   - Clear TODO sections for implementation

5. **Logging Pattern**
   - Structured logging with correlation IDs
   - Different log levels for different scenarios
   - Detailed context in all log messages

---

## Integration with Existing Code

### Uses Existing Components
1. **ICallbackLogRepository** - For audit trail
2. **ILogger<T>** - For logging
3. **ApiResponse<T>** - Response pattern
4. **AbdmConstants** - Shared constants
5. **ExceptionHandlingMiddleware** - Error handling

### Follows Existing Patterns
1. Controller routing structure
2. Dependency injection
3. Error handling approach
4. Logging conventions
5. Callback processing pattern

---

## Security Considerations

### Currently Implemented
- [x] Header validation
- [x] Input model validation
- [x] Serialization with JSON converters
- [x] Error handling without exposure

### TODO - Security Enhancements
- [ ] Implement signature validation
- [ ] Add authorization attributes
- [ ] Implement request size limits
- [ ] Add rate limiting
- [ ] Validate JSON structure before deserialization
- [ ] Add audit logging for security events

---

## Deployment Checklist

Before deploying to production:

- [ ] Implement all TODO business logic
- [ ] Add unit tests with >80% coverage
- [ ] Test with ABDM sandbox
- [ ] Test with production-like data
- [ ] Implement signature validation
- [ ] Set up monitoring dashboards
- [ ] Configure alerting
- [ ] Document deployment procedure
- [ ] Create rollback procedure
- [ ] Perform load testing
- [ ] Review security controls
- [ ] Get stakeholder approval

---

## Troubleshooting

### Issue: 400 Bad Request - Missing Headers
**Solution**: Verify all required headers are sent with correct names (case-sensitive)

### Issue: Callback not processed
**Solution**: Check logs in CallbackLogRepository and Application logs

### Issue: Database errors during callback
**Solution**: Check database connectivity and permissions

### Issue: Signature validation failing
**Solution**: Implement signature validation logic with proper error messages

---

## Support & Resources

- **ABDM Documentation**: [Your ABDM docs link]
- **Controller Location**: `Controllers/Callback/ConsentCallbackController.cs`
- **Request Models**: `Models/Request/ConsentRequests.cs`
- **Response Models**: `Models/Response/ConsentResponses.cs`
- **Logs**: Check ILogger output in your logging system
- **Audit Trail**: Check CallbackLogEntity in database
