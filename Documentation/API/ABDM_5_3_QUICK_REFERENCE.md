# ABDM 5.3 - Health Information Data Flow Quick Reference

## Quick Summary

| Endpoint | Method | Path | Response | Purpose |
|----------|--------|------|----------|---------|
| **5.3.1** | POST | `/api/v1/data-flow/request` | 202 | HIU initiates data request |
| **5.3.2** | POST | `/api/v1/data-flow/on-request` | 202 | Receive CM callback with transaction ID |
| **5.3.3** | POST | `/api/v1/data-flow/notify` | 202 | Notify CM of transfer status |

---

## 5.3.1 - Minimal Request

```json
{
  "hiRequest": {
    "consent": {
      "id": "CONSENT_ID"
    },
    "dateRange": {
      "from": "2024-01-01T00:00:00Z",
      "to": "2024-12-31T23:59:59Z"
    },
    "dataPushUrl": "https://your-hiu.com/callback",
    "keyMaterial": {
      "cryptoAlg": "ECDH",
      "curve": "curve25519",
      "dhPublicKey": {
        "expiry": "2125-12-31T00:00:00Z",
        "parameters": "YOUR_PARAMETERS",
        "keyValue": "YOUR_KEY_VALUE"
      }
    }
  }
}
```

**Headers Required**:
```
Authorization: Bearer {ACCESS_TOKEN}
REQUEST-ID: {UUID}
TIMESTAMP: {ISO8601}
X-CM-ID: sbx
X-HIU-ID: {HIU_ID}
```

---

## 5.3.2 - Callback Receipt

**You receive this from ABDM CM**:
```json
{
  "hiRequest": {
    "transactionId": "TRANSACTION_ID",
    "sessionStatus": "REQUESTED"
  },
  "response": {
    "requestId": "REQUEST_ID"
  }
}
```

**Return 202 Accepted**:
```json
{
  "success": true,
  "statusCode": 202,
  "message": "On-request callback acknowledged",
  "data": {
    "transactionId": "TRANSACTION_ID",
    "requestId": "REQUEST_ID"
  }
}
```

---

## 5.3.3 - Notify Status

### HIP Transferring Data

```json
{
  "consentId": "CONSENT_ID",
  "transactionId": "TRANSACTION_ID",
  "doneAt": "2024-08-09T10:00:00Z",
  "notifier": {
    "type": "HIP",
    "id": "HIP_001"
  },
  "statusNotification": {
    "sessionStatus": "TRANSFERRED",
    "hipId": "HIP_001",
    "statusResponses": [
      {
        "careContextReference": "CARE_CONTEXT_ID",
        "hiStatus": "OK",
        "description": "Data transferred"
      }
    ]
  }
}
```

### HIU Receiving Data

```json
{
  "consentId": "CONSENT_ID",
  "transactionId": "TRANSACTION_ID",
  "doneAt": "2024-08-09T10:05:00Z",
  "notifier": {
    "type": "HIU",
    "id": "HIU_001"
  },
  "statusNotification": {
    "sessionStatus": "RECEIVED",
    "hipId": "HIP_001",
    "statusResponses": [
      {
        "careContextReference": "CARE_CONTEXT_ID",
        "hiStatus": "OK",
        "description": "Data received successfully"
      }
    ]
  }
}
```

### Failure Notification

```json
{
  "consentId": "CONSENT_ID",
  "transactionId": "TRANSACTION_ID",
  "doneAt": "2024-08-09T10:00:00Z",
  "notifier": {
    "type": "HIP",
    "id": "HIP_001"
  },
  "statusNotification": {
    "sessionStatus": "FAILED",
    "hipId": "HIP_001",
    "statusResponses": [
      {
        "careContextReference": "CARE_CONTEXT_ID",
        "hiStatus": "ERRORED",
        "description": "Records not available"
      }
    ]
  }
}
```

---

## Implementation Checklist

- [ ] Endpoint 5.3.1: POST `/api/v1/data-flow/request` implemented
- [ ] Endpoint 5.3.2: POST `/api/v1/data-flow/on-request` implemented (callback receiver)
- [ ] Endpoint 5.3.3: POST `/api/v1/data-flow/notify` implemented
- [ ] Request validation for all endpoints
- [ ] Authorization header handling
- [ ] Error handling and logging
- [ ] Transaction ID tracking (from 5.3.2 → 5.3.3)
- [ ] Encryption parameters validation (ECDH curve25519)
- [ ] Date range validation
- [ ] Care context status tracking
- [ ] Metrics/monitoring for data transfers

---

## Status Values

### Session Status (5.3.1 Response)
- `REQUESTED` - Request received and validated

### Session Status (5.3.3 Notify)
**HIP Notifier**:
- `TRANSFERRED` - Data successfully pushed to HIU
- `FAILED` - Data transfer failed

**HIU Notifier**:
- `RECEIVED` - Data successfully received
- `FAILED` - Data reception failed

### Care Context Status (5.3.3 StatusResponses)
- `OK` - Successful
- `DELIVERED` - Successfully delivered
- `ERRORED` - Error occurred

---

## Key Implementation Notes

1. **Transaction ID Flow**:
   - HIU: Send 5.3.1 request (no transaction ID yet)
   - ABDM: Return 5.3.2 callback with transaction ID
   - HIP: Send 5.3.3 notify with transaction ID
   - HIU: Send 5.3.3 notify with transaction ID

2. **Access Token**:
   - Call `_authorizationService.GetSessionTokenAsync()` to get ABDM token
   - Include in Authorization header for ABDM endpoints

3. **Callback URL (dataPushUrl)**:
   - Must be HTTPS
   - HIU specifies where HIP will push encrypted data
   - Can be different from registered URL
   - Used for 6.3.5 data push (separate flow)

4. **Encryption**:
   - Algorithm: ECDH (Elliptic Curve Diffie-Hellman)
   - Curve: curve25519
   - Used by HIP to encrypt data before pushing

5. **Error Handling**:
   - Always check for `error` object in callbacks
   - Log error codes for debugging
   - Return appropriate HTTP status codes

---

## Code Locations

| Component | File |
|-----------|------|
| Controller | `Controllers/DataFlow/DataFlowController.cs` |
| Service Interface | `Services/Interfaces/IDataFlowService.cs` |
| Service Implementation | `Services/Implementations/DataFlowService.cs` |
| Request Models | `Models/Request/DataFlowRequests.cs` |
| Response Model | `Models/Response/ApiResponse.cs` |

---

## Troubleshooting

| Issue | Cause | Solution |
|-------|-------|----------|
| 401 Unauthorized | Invalid access token | Refresh token via IAuthorizationService |
| 400 Bad Request | Invalid request format | Verify JSON matches schema |
| Callback not received | Wrong dataPushUrl | Ensure URL is correct and accessible |
| Transaction ID mismatch | Using wrong ID in notify | Match ID from 5.3.2 callback |
| Consent expired | Consent revoked/expired | Request new consent |

---

## References

- **Full Guide**: `Documentation/API/ABDM_5_3_DATA_FLOW_API.md`
- **ABDM Developer Portal**: https://dev.abdm.gov.in/docs/
- **Specification**: ABDM 5.3 Health Information Data Flow
