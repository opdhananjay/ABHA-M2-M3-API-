# ABDM 5.3 Implementation Guide for Developers

## Quick Start

### What This Implements
Complete ABDM 5.3 Health Information Data Flow API for handling data requests between HIU and HIP through ABDM Consent Manager.

### Endpoints Available

```
POST /api/v1/data-flow/request        → 5.3.1 Initiate data request
POST /api/v1/data-flow/on-request     → 5.3.2 Handle callback
POST /api/v1/data-flow/notify         → 5.3.3 Notify status
```

---

## Architecture

### Controller Layer
**File**: `Controllers/DataFlow/DataFlowController.cs`

```csharp
[ApiController]
[Route("api/v1/data-flow")]
public sealed class DataFlowController : ControllerBase
{
    // 5.3.1 - Initiate request
    [HttpPost("request")]
    public async Task<IActionResult> InitiateHealthInformationRequest(...)

    // 5.3.2 - Handle callback
    [HttpPost("on-request")]
    public async Task<IActionResult> HandleHealthInformationOnRequestCallback(...)

    // 5.3.3 - Notify status
    [HttpPost("notify")]
    public async Task<IActionResult> NotifyDataTransferStatus(...)
}
```

### Service Layer
**File**: `Services/Implementations/DataFlowService.cs`

```csharp
public sealed class DataFlowService : IDataFlowService
{
    // 5.3.1
    public async Task<ApiResponse<object>> InitiateHealthInformationRequestAsync(...)

    // 5.3.2
    public async Task<ApiResponse<object>> HandleHealthInformationOnRequestCallbackAsync(...)

    // 5.3.3
    public async Task<ApiResponse<object>> NotifyHealthInformationAsync(...)
}
```

### Models
**File**: `Models/Request/DataFlowRequests.cs`

- Request models with JSON property mapping
- Validation attributes (Required, etc.)
- camelCase serialization for ABDM compliance

---

## Step-by-Step Usage

### Step 1: Get Access Token

```csharp
var tokenResponse = await _authorizationService.GetSessionTokenAsync();
var token = tokenResponse.Data; // Contains access token
```

### Step 2: Initiate Data Request (5.3.1)

**Controller Call**:
```csharp
[HttpPost("request")]
public async Task<IActionResult> InitiateHealthInformationRequest(
    [FromBody] HealthInformationInitiateRequest request)
{
    var accessToken = await GetAccessTokenAsync();
    var result = await _dataFlowService.InitiateHealthInformationRequestAsync(
        request, accessToken);
    return StatusCode(result.StatusCode, result);
}
```

**Request Body**:
```json
{
  "hiRequest": {
    "consent": {
      "id": "18235d89-cb13-479d-ad71-7a57d5f669a8"
    },
    "dateRange": {
      "from": "2024-01-01T00:00:00Z",
      "to": "2024-12-31T23:59:59Z"
    },
    "dataPushUrl": "https://your-hiu.com/webhook",
    "keyMaterial": {
      "cryptoAlg": "ECDH",
      "curve": "curve25519",
      "dhPublicKey": {
        "expiry": "2125-01-01T00:00:00Z",
        "parameters": "YOUR_PARAMS",
        "keyValue": "YOUR_KEY_VALUE"
      }
    }
  }
}
```

**Response**:
```json
{
  "success": true,
  "statusCode": 202,
  "message": "Health information request initiated successfully.",
  "data": "ABDM response"
}
```

### Step 3: Handle Callback (5.3.2)

**ABDM calls your callback endpoint**:
```
POST /api/v1/data-flow/on-request
```

**ABDM sends**:
```json
{
  "hiRequest": {
    "transactionId": "3332b62a-1cae-454f-a278-aaf80724f2b6",
    "sessionStatus": "REQUESTED"
  },
  "response": {
    "requestId": "b22bc4a6-7894-431e-9d80-0e289610d0f8"
  }
}
```

**Your code handles it**:
```csharp
[HttpPost("on-request")]
public async Task<IActionResult> HandleHealthInformationOnRequestCallback(
    [FromBody] HealthInformationOnRequestCallbackRequest request)
{
    var result = await _dataFlowService
        .HandleHealthInformationOnRequestCallbackAsync(request);

    // IMPORTANT: Save the transaction ID!
    var transactionId = request.HiRequest.TransactionId;
    // Store transactionId in database for later use

    return StatusCode(result.StatusCode, result);
}
```

**You return** (202 Accepted):
```json
{
  "success": true,
  "statusCode": 202,
  "message": "On-request callback acknowledged",
  "data": {
    "transactionId": "3332b62a-1cae-454f-a278-aaf80724f2b6"
  }
}
```

### Step 4: Notify Status (5.3.3)

**After HIP transfers data (HIP calls this)**:
```csharp
var request = new HealthInformationNotifyRequest
{
    ConsentId = "consent-123",
    TransactionId = "3332b62a-1cae-454f-a278-aaf80724f2b6", // From Step 3
    DoneAt = DateTime.UtcNow,
    Notifier = new NotifierInfo 
    { 
        Type = "HIP",
        Id = "HIP_001" 
    },
    StatusNotification = new StatusNotification
    {
        SessionStatus = "TRANSFERRED",
        HipId = "HIP_001",
        StatusResponses = new List<StatusResponse>
        {
            new StatusResponse
            {
                CareContextReference = "care-ctx-001",
                HiStatus = "OK",
                Description = "Data transferred"
            }
        }
    }
};

var accessToken = await GetAccessTokenAsync();
var result = await _dataFlowService.NotifyHealthInformationAsync(
    request, accessToken);
```

**After HIU receives data (HIU calls this)**:
```csharp
var request = new HealthInformationNotifyRequest
{
    ConsentId = "consent-123",
    TransactionId = "3332b62a-1cae-454f-a278-aaf80724f2b6",
    DoneAt = DateTime.UtcNow,
    Notifier = new NotifierInfo 
    { 
        Type = "HIU",
        Id = "HIU_001" 
    },
    StatusNotification = new StatusNotification
    {
        SessionStatus = "RECEIVED", // HIU receives → "RECEIVED"
        StatusResponses = new List<StatusResponse>
        {
            new StatusResponse
            {
                CareContextReference = "care-ctx-001",
                HiStatus = "OK",
                Description = "Data received successfully"
            }
        }
    }
};

var result = await _dataFlowService.NotifyHealthInformationAsync(
    request, accessToken);
```

---

## Key Concepts

### Transaction ID Flow

```
REQUEST (5.3.1)
    ↓
CALLBACK (5.3.2) ← Transaction ID generated here
    ↓
NOTIFY (5.3.3) ← Must use same Transaction ID
```

**Important**: Save the transaction ID from 5.3.2 callback and use it in 5.3.3 notify.

### Session Status Values

| Stage | Notifier | Status | Meaning |
|-------|----------|--------|---------|
| 5.3.2 | CM | REQUESTED | Request validated, ready to send to HIP |
| 5.3.3 | HIP | TRANSFERRED | Data successfully pushed to HIU |
| 5.3.3 | HIP | FAILED | Data transfer failed |
| 5.3.3 | HIU | RECEIVED | Data successfully received |
| 5.3.3 | HIU | FAILED | Data reception failed |

### Care Context Status

For each care context (medical record set):

| Status | Meaning |
|--------|---------|
| OK | Successfully processed |
| DELIVERED | Successfully delivered to recipient |
| ERRORED | Error processing this care context |

---

## Common Tasks

### Task 1: Store Transaction ID from Callback

```csharp
public async Task<IActionResult> HandleHealthInformationOnRequestCallback(
    [FromBody] HealthInformationOnRequestCallbackRequest request)
{
    if (request?.HiRequest != null)
    {
        // Store for later use in 5.3.3 notify
        var transaction = new DataFlowTransaction
        {
            ConsentId = request.Response?.RequestId,
            TransactionId = request.HiRequest.TransactionId,
            CreatedAt = DateTime.UtcNow,
            Status = "REQUESTED"
        };

        await _dataFlowRepository.SaveTransactionAsync(transaction);
    }

    var result = await _dataFlowService
        .HandleHealthInformationOnRequestCallbackAsync(request);
    return StatusCode(result.StatusCode, result);
}
```

### Task 2: Notify on Transfer Complete

```csharp
public async Task<ApiResponse<object>> NotifyTransferCompleteAsync(
    string consentId, string transactionId, List<string> careContexts)
{
    var request = new HealthInformationNotifyRequest
    {
        ConsentId = consentId,
        TransactionId = transactionId,
        DoneAt = DateTime.UtcNow,
        Notifier = new NotifierInfo 
        { 
            Type = "HIP",
            Id = _config.HipId 
        },
        StatusNotification = new StatusNotification
        {
            SessionStatus = "TRANSFERRED",
            HipId = _config.HipId,
            StatusResponses = careContexts.Select(cc => 
                new StatusResponse
                {
                    CareContextReference = cc,
                    HiStatus = "OK",
                    Description = "Data transferred successfully"
                }).ToList()
        }
    };

    var token = await _authorizationService.GetSessionTokenAsync();
    return await _dataFlowService.NotifyHealthInformationAsync(
        request, token.Data?.AccessToken ?? "");
}
```

### Task 3: Handle Errors

```csharp
public async Task<IActionResult> InitiateHealthInformationRequest(
    [FromBody] HealthInformationInitiateRequest request)
{
    try
    {
        // Validate request
        if (request?.HiRequest?.Consent?.Id == null)
        {
            return BadRequest(new ApiResponse<object>(
                false, 400, "Consent ID is required"));
        }

        var accessToken = await GetAccessTokenAsync();
        var result = await _dataFlowService
            .InitiateHealthInformationRequestAsync(request, accessToken);

        return StatusCode(result.StatusCode, result);
    }
    catch (Exception ex)
    {
        _logger.LogError(ex, "Error initiating health information request");
        return StatusCode(500, new ApiResponse<object>(
            false, 500, "Server error", ex.Message));
    }
}
```

---

## Testing with cURL

### 5.3.1 - Initiate Request
```bash
curl -X POST http://localhost:5000/api/v1/data-flow/request \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -d '{
    "hiRequest": {
      "consent": {
        "id": "18235d89-cb13-479d-ad71-7a57d5f669a8"
      },
      "dateRange": {
        "from": "2024-01-01T00:00:00Z",
        "to": "2024-12-31T23:59:59Z"
      },
      "dataPushUrl": "https://webhook.site/test",
      "keyMaterial": {
        "cryptoAlg": "ECDH",
        "curve": "curve25519",
        "dhPublicKey": {
          "expiry": "2125-01-01T00:00:00Z",
          "parameters": "test",
          "keyValue": "test-key"
        }
      }
    }
  }'
```

### 5.3.2 - Simulate Callback
```bash
curl -X POST http://localhost:5000/api/v1/data-flow/on-request \
  -H "Content-Type: application/json" \
  -d '{
    "hiRequest": {
      "transactionId": "3332b62a-1cae-454f-a278-aaf80724f2b6",
      "sessionStatus": "REQUESTED"
    },
    "response": {
      "requestId": "b22bc4a6-7894-431e-9d80-0e289610d0f8"
    }
  }'
```

### 5.3.3 - Notify
```bash
curl -X POST http://localhost:5000/api/v1/data-flow/notify \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_TOKEN" \
  -d '{
    "consentId": "consent-123",
    "transactionId": "3332b62a-1cae-454f-a278-aaf80724f2b6",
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
          "careContextReference": "care-ctx-001",
          "hiStatus": "OK",
          "description": "Data transferred"
        }
      ]
    }
  }'
```

---

## File Locations

| Purpose | File |
|---------|------|
| Controller endpoints | `Controllers/DataFlow/DataFlowController.cs` |
| Service interface | `Services/Interfaces/IDataFlowService.cs` |
| Service implementation | `Services/Implementations/DataFlowService.cs` |
| Request models | `Models/Request/DataFlowRequests.cs` |
| Full documentation | `Documentation/API/ABDM_5_3_DATA_FLOW_API.md` |
| Quick reference | `Documentation/API/ABDM_5_3_QUICK_REFERENCE.md` |

---

## Important Notes

1. **Transaction ID is Critical**
   - Received in 5.3.2 callback
   - Must be saved immediately
   - Must be included in 5.3.3 notify

2. **Status Values are Case-Sensitive**
   - Use exact values: `REQUESTED`, `TRANSFERRED`, `RECEIVED`, `FAILED`
   - JSON uses camelCase property names

3. **Authorization Required**
   - All ABDM endpoints need Bearer token
   - Call `GetSessionTokenAsync()` to get token
   - Token must be added to Authorization header

4. **Encryption Parameters Required**
   - ECDH algorithm
   - curve25519 curve
   - Public key must be included

5. **Data Push URL Important**
   - This is where HIP will push encrypted data
   - Must be HTTPS
   - Can be different from HIU's registered URL
   - Must be accessible from ABDM gateway

---

## Debugging

### Enable Detailed Logging
```csharp
// In appsettings.json
{
  "Logging": {
    "LogLevel": {
      "WEBABDMM2API.Services.Implementations.DataFlowService": "Debug"
    }
  }
}
```

### Common Issues

| Issue | Solution |
|-------|----------|
| 401 Unauthorized | Refresh access token |
| 400 Bad Request | Validate JSON structure matches schema |
| Transaction ID mismatch | Use exact ID from callback |
| Callback not received | Verify dataPushUrl is correct |
| ECDH error | Ensure curve is "curve25519" |

---

## References

- **Full API Guide**: See `Documentation/API/ABDM_5_3_DATA_FLOW_API.md`
- **Quick Reference**: See `Documentation/API/ABDM_5_3_QUICK_REFERENCE.md`
- **ABDM Developer Portal**: https://dev.abdm.gov.in/docs/
- **ABDM Specification**: ABDM 5.3 Health Information Data Flow

---

## Support

For implementation questions:
1. Check `Documentation/API/ABDM_5_3_DATA_FLOW_API.md` for comprehensive examples
2. Review the model definitions in `Models/Request/DataFlowRequests.cs`
3. Check controller implementation in `Controllers/DataFlow/DataFlowController.cs`
4. Review error logs for detailed information

---

**Implementation Status**: ✅ Complete  
**Build Status**: ✅ Successful  
**Last Updated**: August 2024
