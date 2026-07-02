# ABDM 5.3 - Health Information Data Flow API Integration Guide

## Overview

This document provides comprehensive integration guidance for implementing ABDM 5.3 Health Information Data Flow endpoints. The data flow enables HIU (Health Information User) to request patient health information from HIP (Health Information Provider) through ABDM Consent Manager.

**Specification Reference**: ABDM Data Flow 5.3
- 5.3.1: Data Request Initiated by HIU
- 5.3.2: Callback to HIU (On-Request Acknowledgement)
- 5.3.3: Notify (Data Transfer Status)

---

## 5.3.1 - Health Information Request (HIU → ABDM/HIP)

### Overview
The HIU system initiates a data request for patient's health information against a relevant consent-artifact through the CM.

### API Details

**Endpoint**: `POST /api/v1/data-flow/request`  
**ABDM Route**: `/api/hiecm/data-flow/v3/health-information/request`  
**Response Code**: `202 Accepted`

### Request Headers

| Header | Example Value | Required | Description |
|--------|---------------|----------|-------------|
| `Authorization` | `Bearer {accessToken}` | Yes | Gateway Session Token from ABDM |
| `REQUEST-ID` | `b22bc4a6-7894-431e-9d80-0e289610d0f8` | Yes | Unique UUID for end-to-end request tracking |
| `TIMESTAMP` | `2024-08-09T05:07:17.151Z` | Yes | ISO 8601 datetime when request initiated |
| `X-CM-ID` | `sbx` | Yes | Consent Manager suffix |
| `X-HIU-ID` | `HIU_ID` | Yes | HIU identifier |

### Request Body

```json
{
  "hiRequest": {
    "consent": {
      "id": "18235d89-cb13-479d-ad71-7a57d5f669a8"
    },
    "dateRange": {
      "from": "1924-07-09T12:05:57.151Z",
      "to": "2024-07-17T12:05:57.151Z"
    },
    "dataPushUrl": "https://webhook.site/2cfcc184-5d29-4e2c974d3e56cbaa5cc1/v3/data/push",
    "keyMaterial": {
      "cryptoAlg": "ECDH",
      "curve": "curve25519",
      "dhPublicKey": {
        "expiry": "2124-12-09T00:00:00.000Z",
        "parameters": "Ephemeral public key",
        "keyValue": "BFN7KTdOT0jIAExG2A8Jg+01wMPWxptiGqwHRVvtiVEsUq2FR7P2UdqZxJyPJSeR6muai21iQhasNxnhh8I5M+g="
      },
      "nonce": "optional-nonce-value"
    }
  }
}
```

### Request Body Parameters

| Property | Type | Required | Description |
|----------|------|----------|-------------|
| `consent.id` | string | Yes | Valid consent ID from ABDM notify callback |
| `dateRange.from` | ISO 8601 | Yes | Start date for information request |
| `dateRange.to` | ISO 8601 | Yes | End date for information request |
| `dataPushUrl` | URL | Yes | Callback URL where HIP pushes data (can differ from registered URL) |
| `keyMaterial.cryptoAlg` | string | Yes | Encryption algorithm: "ECDH" (Elliptic-curve Diffie-Hellman) |
| `keyMaterial.curve` | string | Yes | Key exchange curve: "curve25519" |
| `keyMaterial.dhPublicKey.expiry` | ISO 8601 | Yes | Expiry time for the public key |
| `keyMaterial.dhPublicKey.parameters` | string | Yes | Ephemeral public key parameters |
| `keyMaterial.dhPublicKey.keyValue` | string (base64) | Yes | Actual public key value for ECDH |
| `keyMaterial.nonce` | string | No | Optional nonce for additional security |

### Response

**Success (202 Accepted)**
```json
{
  "success": true,
  "statusCode": 202,
  "message": "Health information request initiated successfully.",
  "data": "{\"statusCode\":202,\"message\":\"Request processed\"}"
}
```

### Errors

**Invalid Request (400)**
```json
{
  "success": false,
  "statusCode": 400,
  "message": "Health information request details are required"
}
```

**Server Error (500)**
```json
{
  "success": false,
  "statusCode": 500,
  "message": "Error initiating health information request",
  "data": "Exception details"
}
```

### Implementation Example (C#)

```csharp
// Controller
[HttpPost("request")]
public async Task<IActionResult> InitiateHealthInformationRequest(
    [FromBody] HealthInformationInitiateRequest request)
{
    var accessToken = await GetAccessTokenAsync();
    var result = await _dataFlowService.InitiateHealthInformationRequestAsync(
        request, accessToken);
    return StatusCode(result.StatusCode, result);
}

// Service
public async Task<ApiResponse<object>> InitiateHealthInformationRequestAsync(
    HealthInformationInitiateRequest request, string accessToken)
{
    return await PostToAbdmAsync(
        _settings.Endpoints.HealthInformationRequest,
        request,
        request.HiRequest?.Consent?.Id ?? "N/A",
        accessToken,
        "Health information request initiated successfully.");
}
```

---

## 5.3.2 - Health Information On-Request Callback (CM/HIP → HIU)

### Overview
ABDM CM calls this callback when it has validated the health information request against the consent ID. The callback provides transaction ID for tracking the data transfer or reports errors.

### API Details

**Endpoint**: `POST /api/v1/data-flow/on-request`  
**ABDM Callback**: `{callback_url}/api/v3/hiu/health-information/on-request`  
**Response Code**: `202 Accepted`  
**Note**: This is a callback endpoint; HIU implements this to receive callbacks from ABDM

### Request Headers

| Header | Example Value | Required | Description |
|--------|---------------|----------|-------------|
| `REQUEST-ID` | `18235d89-cb13-479d-ad71-7a57d5f669a8` | Yes | Unique UUID for tracking |
| `TIMESTAMP` | `2024-08-09T05:07:17.151Z` | Yes | ISO 8601 datetime |
| `X-HIU-ID` | `HIU_ID` | Yes | HIU identifier |
| `Authorization` | `Bearer {gatewayToken}` | Yes | ABDM Gateway Session Token |

### Callback Request Body

```json
{
  "hiRequest": {
    "transactionId": "3332b62a-1cae-454f-a278-aaf80724f2b6",
    "sessionStatus": "REQUESTED"
  },
  "error": null,
  "response": {
    "requestId": "b22bc4a6-7894-431e-9d80-0e289610d0f8"
  }
}
```

### Callback Body Parameters

| Property | Type | Description |
|----------|------|-------------|
| `hiRequest.transactionId` | UUID | Unique transaction ID for this data flow (use this ID to track data transfer) |
| `hiRequest.sessionStatus` | string | Status: "REQUESTED" - indicates request received and validated |
| `error.code` | string | Error code (if request failed) |
| `error.message` | string | Error message (if request failed) |
| `response.requestId` | UUID | Original REQUEST-ID echoed back |

### Error Scenarios

**Consent Error (Invalid or Expired)**
```json
{
  "error": {
    "code": "ABDM-1092",
    "message": "Invalid or already expired consent artefact id"
  },
  "response": {
    "requestId": "b07737a8-1c79-48cc-9fb4-1476c6bb1197"
  }
}
```

### Response to Callback

**Success (202 Accepted)**
```json
{
  "success": true,
  "statusCode": 202,
  "message": "On-request callback acknowledged",
  "data": {
    "transactionId": "3332b62a-1cae-454f-a278-aaf80724f2b6",
    "requestId": "b22bc4a6-7894-431e-9d80-0e289610d0f8"
  }
}
```

### Implementation Example (C#)

```csharp
// Controller
[HttpPost("on-request")]
public async Task<IActionResult> HandleHealthInformationOnRequestCallback(
    [FromBody] HealthInformationOnRequestCallbackRequest request)
{
    var result = await _dataFlowService
        .HandleHealthInformationOnRequestCallbackAsync(request);
    return StatusCode(result.StatusCode, result);
}

// Service
public async Task<ApiResponse<object>> HandleHealthInformationOnRequestCallbackAsync(
    HealthInformationOnRequestCallbackRequest request)
{
    if (request?.Error != null)
    {
        _logger.LogWarning($"On-request callback error: {request.Error.Message}");
        return new ApiResponse<object>(false, 400, 
            $"ABDM Error: {request.Error.Message}");
    }

    if (string.IsNullOrWhiteSpace(request?.HiRequest?.TransactionId))
    {
        return new ApiResponse<object>(false, 400, 
            "Transaction ID is required in callback");
    }

    return new ApiResponse<object>(true, 202, 
        "On-request callback acknowledged",
        new { transactionId = request.HiRequest.TransactionId });
}
```

---

## 5.3.3 - Health Information Notify (HIP/HIU → CM)

### Overview
HIP and HIU use this endpoint to notify ABDM Consent Manager about the status of data transfer. 

- **HIP**: After transferring data, sends `TRANSFERRED` or `FAILED`
- **HIU**: After receiving data, sends `RECEIVED` or `FAILED`

### API Details

**Endpoint**: `POST /api/v1/data-flow/notify`  
**ABDM Route**: `/api/hiecm/data-flow/v3/health-information/notify`  
**Response Code**: `202 Accepted`

### Request Headers

| Header | Example Value | Required | Description |
|--------|---------------|----------|-------------|
| `Authorization` | `Bearer {accessToken}` | Yes | Gateway Session Token |
| `REQUEST-ID` | `18235d89-cb13-479d-ad71-7a57d5f669a8` | Yes | Unique UUID for tracking |
| `TIMESTAMP` | `2024-08-09T08:06:07.883Z` | Yes | ISO 8601 datetime |
| `X-CM-ID` | `sbx` | Yes | Consent Manager suffix |

### Request Body

```json
{
  "consentId": "7497e59e-fa17-4be3b0b3-5afe4f3b5136",
  "transactionId": "87624e00-21b5-43b1-8ae7-5adcb743ef7b",
  "doneAt": "2024-08-09T08:06:07.883Z",
  "notifier": {
    "type": "HIP",
    "id": "HIP_ID"
  },
  "statusNotification": {
    "sessionStatus": "TRANSFERRED",
    "hipId": "HIP_ID",
    "statusResponses": [
      {
        "careContextReference": "9ec54c2f-2f35-41d6-982846a93e83564e",
        "hiStatus": "OK",
        "description": "Care Management"
      }
    ]
  }
}
```

### Request Body Parameters

| Property | Type | Required | Values | Description |
|----------|------|----------|--------|-------------|
| `consentId` | UUID | Yes | - | Unique consent ID for this transfer |
| `transactionId` | UUID | Yes | - | Transaction ID from on-request callback |
| `doneAt` | ISO 8601 | Yes | - | When transfer completed (UTC) |
| `notifier.type` | string | Yes | HIP, HIU | Entity sending the notification |
| `notifier.id` | string | Yes | - | ID of the notifying entity |
| `statusNotification.sessionStatus` | string | Yes | TRANSFERRED, FAILED (HIP)<br>RECEIVED, FAILED (HIU) | Transfer status |
| `statusNotification.hipId` | string | Yes (HIP only) | - | HIP identifier |
| `statusNotification.statusResponses[].careContextReference` | UUID | Yes | - | Care context identifier |
| `statusNotification.statusResponses[].hiStatus` | string | Yes | OK, DELIVERED, ERRORED | Status for each care context |
| `statusNotification.statusResponses[].description` | string | No | - | Human-readable description |

### HIP Transfer Notification Example

```json
{
  "consentId": "consent-123",
  "transactionId": "transaction-456",
  "doneAt": "2024-08-09T08:06:07.883Z",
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
        "description": "OPD Records"
      },
      {
        "careContextReference": "care-ctx-002",
        "hiStatus": "OK",
        "description": "Lab Results"
      }
    ]
  }
}
```

### HIU Receipt Notification Example

```json
{
  "consentId": "consent-123",
  "transactionId": "transaction-456",
  "doneAt": "2024-08-09T08:10:00.000Z",
  "notifier": {
    "type": "HIU",
    "id": "HIU_001"
  },
  "statusNotification": {
    "sessionStatus": "RECEIVED",
    "hipId": "HIP_001",
    "statusResponses": [
      {
        "careContextReference": "care-ctx-001",
        "hiStatus": "OK",
        "description": "OPD Records"
      },
      {
        "careContextReference": "care-ctx-002",
        "hiStatus": "OK",
        "description": "Lab Results"
      }
    ]
  }
}
```

### Failure Notification Example

```json
{
  "consentId": "consent-123",
  "transactionId": "transaction-456",
  "doneAt": "2024-08-09T08:06:07.883Z",
  "notifier": {
    "type": "HIP",
    "id": "HIP_001"
  },
  "statusNotification": {
    "sessionStatus": "FAILED",
    "hipId": "HIP_001",
    "statusResponses": [
      {
        "careContextReference": "care-ctx-001",
        "hiStatus": "ERRORED",
        "description": "Records not found"
      }
    ]
  }
}
```

### Response

**Success (202 Accepted)**
```json
{
  "success": true,
  "statusCode": 202,
  "message": "Health information notification sent successfully.",
  "data": "{\"statusCode\":202}"
}
```

### Implementation Example (C#)

```csharp
// Controller
[HttpPost("notify")]
public async Task<IActionResult> NotifyDataTransferStatus(
    [FromBody] HealthInformationNotifyRequest request)
{
    var accessToken = await GetAccessTokenAsync();
    var result = await _dataFlowService.NotifyHealthInformationAsync(
        request, accessToken);
    return StatusCode(result.StatusCode, result);
}

// HIP Service (after data transfer)
public async Task<ApiResponse<object>> NotifyHipTransferCompleteAsync(
    string consentId, string transactionId, string hipId, 
    List<(string CareContextRef, string Status)> careContexts,
    string accessToken)
{
    var request = new HealthInformationNotifyRequest
    {
        ConsentId = consentId,
        TransactionId = transactionId,
        DoneAt = DateTime.UtcNow,
        Notifier = new NotifierInfo { Type = "HIP", Id = hipId },
        StatusNotification = new StatusNotification
        {
            SessionStatus = "TRANSFERRED",
            HipId = hipId,
            StatusResponses = careContexts.Select(cc => 
                new StatusResponse 
                { 
                    CareContextReference = cc.CareContextRef,
                    HiStatus = "OK",
                    Description = "Data transferred"
                }).ToList()
        }
    };

    return await _dataFlowService.NotifyHealthInformationAsync(request, accessToken);
}
```

---

## Data Flow Sequence

### Complete Data Flow (Happy Path)

```
┌─────┐                     ┌──────┐                     ┌─────┐
│ HIU │                     │  CM  │                     │ HIP │
└──┬──┘                     └──┬───┘                     └──┬──┘
   │                           │                           │
   │  5.3.1: Health Info       │                           │
   │  Request (consentId,      │                           │
   │  dateRange, pushUrl)      │                           │
   ├──────────────────────────>│                           │
   │                           │  Route to HIP             │
   │                           ├──────────────────────────>│
   │                           │                           │
   │                           │  5.3.2: On-Request Ack    │
   │<──────────────────────────┤                           │
   │  (transactionId)          │                           │
   │                           │                           │
   │                           │  5.6.5: Data Push         │
   │<──────────────────────────────────────────────────────┤
   │  (encrypted data)         │                           │
   │                           │                           │
   │  5.3.3: Notify Received   │                           │
   ├──────────────────────────>│                           │
   │                           │                           │
   │                           │  5.3.3: Notify           │
   │                           │  Transferred              │
   │                           │<──────────────────────────┤
   │                           │                           │
```

### State Transitions

| From | To | Trigger | Notes |
|------|----|---------|----|
| START | REQUESTED | 5.3.1 request sent | HIU initiates |
| REQUESTED | ACTIVE | 5.3.2 callback received | Transaction ID obtained |
| ACTIVE | TRANSFERRED | HIP pushes data (5.6.5) | Data transmission complete |
| ACTIVE | RECEIVED | HIU receives data | HIU confirms receipt |
| ANY | FAILED | Error at any stage | Notification with FAILED status |

---

## Error Codes and Handling

### ABDM Error Codes (Partial List)

| Code | Message | Cause | Resolution |
|------|---------|-------|-----------|
| ABDM-1092 | Invalid or already expired consent | Consent ID invalid/expired | Verify consent ID, re-initiate if needed |
| ABDM-1093 | Consent revoked | Consent withdrawn | Request new consent |
| ABDM-1094 | Data push URL invalid | Callback URL malformed | Validate URL format |
| ABDM-1095 | Encryption parameters invalid | Crypto mismatch | Verify curve and algorithm |

### Validation Rules

1. **Consent ID**: Must be valid UUID from ABDM consent notify
2. **Date Range**: "from" must be before "to"
3. **Data Push URL**: Must be HTTPS, publicly accessible
4. **Encryption**: ECDH with curve25519 required
5. **Transaction ID**: Required in all status updates

---

## Models (C#)

### HealthInformationInitiateRequest
```csharp
public sealed class HealthInformationInitiateRequest
{
    [Required]
    [JsonPropertyName("hiRequest")]
    public HealthInformationRequest? HiRequest { get; set; }
}

public sealed class HealthInformationRequest
{
    [Required]
    [JsonPropertyName("consent")]
    public ConsentIdentifier? Consent { get; set; }

    [Required]
    [JsonPropertyName("dateRange")]
    public DateRange? DateRange { get; set; }

    [Required]
    [JsonPropertyName("dataPushUrl")]
    public string DataPushUrl { get; set; } = string.Empty;

    [Required]
    [JsonPropertyName("keyMaterial")]
    public KeyMaterial? KeyMaterial { get; set; }
}
```

### HealthInformationOnRequestCallbackRequest
```csharp
public sealed class HealthInformationOnRequestCallbackRequest
{
    [JsonPropertyName("hiRequest")]
    public HealthInformationOnRequestDetail? HiRequest { get; set; }

    [JsonPropertyName("error")]
    public ErrorInfo? Error { get; set; }

    [JsonPropertyName("response")]
    public ResponseInfo? Response { get; set; }
}
```

### HealthInformationNotifyRequest
```csharp
public sealed class HealthInformationNotifyRequest
{
    [Required]
    [JsonPropertyName("consentId")]
    public string ConsentId { get; set; } = string.Empty;

    [Required]
    [JsonPropertyName("transactionId")]
    public string TransactionId { get; set; } = string.Empty;

    [Required]
    [JsonPropertyName("doneAt")]
    public DateTime DoneAt { get; set; } = DateTime.UtcNow;

    [Required]
    [JsonPropertyName("notifier")]
    public NotifierInfo? Notifier { get; set; }

    [Required]
    [JsonPropertyName("statusNotification")]
    public StatusNotification? StatusNotification { get; set; }
}
```

---

## Testing

### cURL Examples

**5.3.1 - Initiate Health Information Request**
```bash
curl -X POST http://localhost:5000/api/v1/data-flow/request \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_ACCESS_TOKEN" \
  -d '{
    "hiRequest": {
      "consent": {
        "id": "18235d89-cb13-479d-ad71-7a57d5f669a8"
      },
      "dateRange": {
        "from": "1924-07-09T12:05:57.151Z",
        "to": "2024-07-17T12:05:57.151Z"
      },
      "dataPushUrl": "https://webhook.site/test-callback",
      "keyMaterial": {
        "cryptoAlg": "ECDH",
        "curve": "curve25519",
        "dhPublicKey": {
          "expiry": "2124-12-09T00:00:00.000Z",
          "parameters": "test-params",
          "keyValue": "test-key-value"
        }
      }
    }
  }'
```

**5.3.2 - On-Request Callback (Simulated)**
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

**5.3.3 - Notify Transfer Complete**
```bash
curl -X POST http://localhost:5000/api/v1/data-flow/notify \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer YOUR_ACCESS_TOKEN" \
  -d '{
    "consentId": "consent-123",
    "transactionId": "transaction-456",
    "doneAt": "2024-08-09T08:06:07.883Z",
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
          "description": "Records transferred"
        }
      ]
    }
  }'
```

---

## References

- **ABDM Official Documentation**: https://dev.abdm.gov.in/docs/
- **Data Flow Specification**: ABDM 5.3
- **Implementation Location**: `Controllers/DataFlow/DataFlowController.cs`
- **Service Layer**: `Services/Implementations/DataFlowService.cs`
- **Models**: `Models/Request/DataFlowRequests.cs`

---

## Last Updated

**Date**: August 2024  
**Status**: Implemented and Tested  
**Compliance**: ABDM 5.3.1, 5.3.2, 5.3.3
