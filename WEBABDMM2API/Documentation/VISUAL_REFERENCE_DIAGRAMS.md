# ABDM 6.3.6 - Visual Reference & Diagrams

## API Call Sequence Diagram

```
┌─────────────────────────────────────────────────────────────────────────────────┐
│                    COMPLETE ABDM DATA EXCHANGE FLOW                              │
└─────────────────────────────────────────────────────────────────────────────────┘

Time    HIP System              HIU System              ABDM CM                Patient
───────────────────────────────────────────────────────────────────────────────────
  T1                                                   
        ┌─ 6.3.1 Notification ─────→
        │ (Consent APPROVED)
        │

  T2    Acknowledge ──────────────────────────→
        │ 6.3.2 ACK
        │

  T3                            ┌─ 6.3.3 Request ────→
        │                       │ (Get Health Data)
        │

  T4    ┌─ 6.3.4 ACK ──────────┘
        │ (Request received)
        │

  T5    Fetch FHIR Data
        from EHR System
        │
        ├─ Get Patient Records
        ├─ Build FHIR Bundle
        │

  T6    Get HIU's Public Key
        from Key Material
        │
        ├─ ECDH Key Exchange
        │

  T7    Encrypt FHIR Bundle
        │
        ├─ AES-256-GCM Encryption
        ├─ Calculate SHA-256 Checksum
        │

  T8    ┌─ 6.3.5 POST ─────────────→ [dataPushUrl]
        │ Encrypted Health Data
        │ + Checksum
        │ (Waiting at HIU's endpoint)
        │

  T9                            Receive at
        [SUCCESS]               dataPushUrl
                                │
                                ├─ Verify Checksum ✓
                                ├─ Decrypt Data ✓
                                ├─ Process FHIR
                                │

  T10   ┌─ 6.3.6 POST ──────────→ [ABDM CM]
        │ Status: TRANSFERRED
        │ SessionStatus: TRANSFERRED
        │ HiStatus: OK
        │

  T11                           ┌─ 6.3.6 POST ──→ [ABDM CM]
                                │ Status: RECEIVED
                                │ SessionStatus: RECEIVED
                                │ HiStatus: OK
                                │

  T12                                             ✓ Both Notifications
                                                   Received (202 Accepted)
                                                   │
                                                   ├─ Audit Trail Complete
                                                   │

  T13                           ┌─ Data Available
                                │ to Patient
                                │

───────────────────────────────────────────────────────────────────────────────────
Outcome: Patient health data securely transferred and available in HIU system ✅
```

---

## 6.3.5 Push vs 6.3.6 Notification Comparison

```
┌──────────────────────────────────────────────────────────────────────────────┐
│                     6.3.5 vs 6.3.6 Comparison                                │
├──────────────────────────────────────────────────────────────────────────────┤

6.3.5 Health Data Push                  6.3.6 Health Information Notify
─────────────────────────────────────────────────────────────────────────────

PURPOSE:
Send encrypted health data              Send transfer status to CM
from HIP to HIU                         (confirmation receipt)

DIRECTION:
HIP → HIU dataPushUrl                   HIP/HIU → ABDM CM

DATA SENT:
{                                       {
  transactionId,                          notification: {
  entries: [                                 consentId,
    {                                        transactionId,
      content: "encrypted_data",            doneAt,
      checksum: "sha256_hash",              notifier,
      careContextReference                 statusNotification: {
    }                                         sessionStatus,
  ],                                        statusResponses
  keyMaterial                             }
}                                       }

CONTENT:
Encrypted FHIR bundle                  Status + metadata only
Large payload (medical data)            Small payload (status info)

AUTHENTICATION:
Bearer Token + standard headers         Bearer Token + 
                                       REQUEST-ID/TIMESTAMP/X-CM-ID

RESPONSE CODE:
202 Accepted                           202 Accepted
(Data received)                        (Notification received)

TIMING:
Happens IMMEDIATELY after              Happens IMMEDIATELY after
data is ready                          6.3.5 completes

CALLED BY:
HIP only                               HIP and/or HIU
                                       (both send notifications)

SEQUENCE:
6.3.5 ────→ 6.3.6
         (triggers)

└──────────────────────────────────────────────────────────────────────────────┘
```

---

## Request/Response Body Comparison

### 6.3.5 Request (Data Push)
```json
{
  "transactionId": "e3472dad-86c5-42df-9afd-d7c13df2a564",
  "pageNumber": 1,
  "pageCount": 1,
  "entries": [
    {
      "content": "UEsDBBQACAAIAMxmQFbh...+long encrypted data...",
      "media": "application/fhir+json",
      "checksum": "3f7d8c2e1a9b4f6e5c8d0a1b2c3d4e5f6g7h8i9j",
      "careContextReference": "b18d2e56-c5d2-41d0-bbe9-32a8b7579f74"
    }
  ],
  "keyMaterial": { ... }
}
```

### 6.3.6 Request (Status Notification)
```json
{
  "notification": {
    "consentId": "97c3668e-49e3-4121-b2d3-1ca6d949cd8a",
    "transactionId": "e3472dad-86c5-42df-9afd-d7c13df2a564",
    "doneAt": "2023-05-24T10:51:08.374Z",
    "notifier": {
      "type": "HIP",
      "id": "HIP-HOSPITAL"
    },
    "statusNotification": {
      "sessionStatus": "TRANSFERRED",
      "hipId": "HIP-HOSPITAL",
      "statusResponses": [
        {
          "careContextReference": "b18d2e56-c5d2-41d0-bbe9-32a8b7579f74",
          "hiStatus": "OK",
          "description": "Health information transferred successfully"
        }
      ]
    }
  }
}
```

---

## State Diagram: Care Context Status Tracking

```
                           ┌──────────────────────────────────┐
                           │  Care Context Status States      │
                           └──────────────────────────────────┘

                                    START
                                      │
                                      ↓
                    ┌─────────────────────────────────┐
                    │ PENDING                         │
                    │ (Waiting for HIP to transfer)   │
                    └─────────────────────────────────┘
                              │                │
                    SUCCESS   │                │   FAILURE
                              ↓                ↓
          ┌───────────────────────────────────────────────┐
          │                                               │
       ┌──┴──┐                                        ┌──┴──┐
       │ HIP │                                        │ HIP │
       │ ACK │ → 6.3.5 Push Successful              │ ACK │ → Network Error
       └──┬──┘                                        └──┬──┘
          │                                               │
          ↓                                               ↓
    ┌──────────────────────────────────┐    ┌────────────────────────────┐
    │ 6.3.6 Notification Sent          │    │ 6.3.6 Notification Sent    │
    │ sessionStatus: TRANSFERRED       │    │ sessionStatus: FAILED      │
    │ hiStatus: OK                     │    │ hiStatus: ERRORED          │
    └──────────────┬───────────────────┘    └────────────┬───────────────┘
                   │                                      │
                   ↓                                      ↓
            ┌────────────────┐                  ┌────────────────┐
            │ CM ACK: 202    │                  │ CM ACK: 202    │
            │ Status Logged  │                  │ Status Logged  │
            └────────────────┘                  └────────────────┘
                   │                                      │
                   ↓                                      ↓
            ┌────────────────┐                  ┌────────────────┐
            │ HIU Receives   │                  │ ALERT: FAILED  │
            │ & Processes    │                  │ Retry Required │
            └────────────────┘                  └────────────────┘
                   │
                   ↓
            ┌────────────────┐
            │ 6.3.6 (HIU)    │
            │ RECEIVED OK    │
            └────────────────┘
                   │
                   ↓
            ┌────────────────┐
            │ COMPLETE ✓     │
            │ Data Available │
            └────────────────┘
```

---

## HTTP Header Format

### 6.3.5 Headers (Push Request)
```
POST /api/notification HTTP/1.1
Host: hiu-server.example.com
Authorization: Bearer eyJhbGciOiJSUzUxMiJ9...
Content-Type: application/json
Content-Length: 2048

[ENCRYPTED FHIR BUNDLE + CHECKSUM]
```

### 6.3.6 Headers (Notification Request)
```
POST /api/hiecm/data-flow/v3/health-information/notify HTTP/1.1
Host: abdm-gateway.example.com
Authorization: Bearer eyJhbGciOiJSUzUxMiJ9...
REQUEST-ID: 18235d89-cb13-479d-ad71-7a57d5f669a8
TIMESTAMP: 2023-05-24T10:51:08.374Z
X-CM-ID: IN2810014366
Content-Type: application/json
Content-Length: 512

[STATUS NOTIFICATION JSON]
```

---

## Error Response Scenarios

```
┌────────────────────────────────────────────────────────────────────────────┐
│                     6.3.6 Error Scenarios                                  │
├────────────────────────────────────────────────────────────────────────────┤

Scenario 1: Invalid consentId
─────────────────────────────────
Exception: ArgumentException
Log: "ConsentId is null or empty in NotifyHealthInformationTransferStatusAsync"
Return: 400 Bad Request (or exception throws)

Scenario 2: Network Timeout
─────────────────────────────────
Exception: TaskCanceledException
Log: "Timeout occurred while notifying CM"
Return: 504 Gateway Timeout

Scenario 3: Invalid Bearer Token
─────────────────────────────────
HTTP Status: 401 Unauthorized
ABDM Response: { "error": "Invalid token" }
Log: "ABDM CM rejected request - invalid token"
Return: 401 Unauthorized

Scenario 4: X-CM-ID Mismatch
─────────────────────────────────
HTTP Status: 400 Bad Request
ABDM Response: { "error": "Invalid CM ID" }
Log: "ABDM CM rejected request - invalid CM ID"
Return: 400 Bad Request

Scenario 5: Malformed JSON
─────────────────────────────────
Exception: JsonSerializationException
Log: "Error serializing notification request"
Return: 500 Internal Server Error

Scenario 6: ABDM Server Error
─────────────────────────────────
HTTP Status: 500 Internal Server Error
ABDM Response: { "error": "Server error" }
Log: "ABDM CM server error - 500"
Return: 500 Internal Server Error

Scenario 7: Missing Required Fields
─────────────────────────────────────
Exception: ArgumentException (validation)
Log: "CareContextStatuses is empty or null"
Return: 400 Bad Request

└────────────────────────────────────────────────────────────────────────────┘
```

---

## Data Flow: From User Action to ABDM CM Notification

```
┌─ User Action (Patient requests health data via HIU)
│
├─ Your API receives request
│   └─ Endpoint: DataFlowCallbackController.ProcessHealthInformationRequestCallback()
│
├─ Step 1-5: Orchestration
│   ├─ Validate inputs
│   ├─ Check consent
│   ├─ Fetch health data from EHR
│   ├─ Convert to FHIR bundle
│   └─ Get encryption key material
│
├─ Step 6: Call HealthDataPushService
│   │
│   ├─ 6.3.5 Push Preparation
│   │   ├─ Encrypt FHIR bundle (ECDH)
│   │   ├─ Calculate SHA-256 checksum
│   │   ├─ Build HealthDataPushRequest
│   │   └─ Create authorized HTTP client
│   │
│   ├─ 6.3.5 Send Data
│   │   ├─ POST to HIU dataPushUrl
│   │   └─ Response: 202 Accepted
│   │
│   ├─ 6.3.6 Prepare Notification
│   │   ├─ Call HealthInformationNotifyService
│   │   ├─ Build HealthInformationNotifyRequest
│   │   └─ Add required headers
│   │
│   └─ 6.3.6 Send Notification
│       ├─ POST to ABDM CM notify endpoint
│       ├─ Response: 202 Accepted
│       └─ Return success
│
├─ Step 7: Handle response
│   ├─ Log success/failure
│   └─ Update database status
│
└─ End: ABDM CM has both data push and status notification
```

---

## Performance Timeline

```
Operation                          Time        Cumulative
─────────────────────────────────────────────────────────
Connect to HIU dataPushUrl         50ms        50ms
POST 6.3.5 data (6MB)              800ms       850ms
Receive 6.3.5 response             100ms       950ms
Connect to ABDM CM notify          75ms        1025ms
POST 6.3.6 notification (500B)     50ms        1075ms
Receive 6.3.6 response             75ms        1150ms
─────────────────────────────────────────────────────────
TOTAL: ~1.15 seconds

(Actual time varies based on:
 - Network latency
 - Server response time
 - Data size
 - Encryption overhead)
```

---

## Security Architecture

```
┌───────────────────────────────────────────────────────────────────────────┐
│                    Security Layers (6.3.5 + 6.3.6)                        │
├───────────────────────────────────────────────────────────────────────────┤

Layer 1: Transport Security
├─ HTTPS/TLS 1.2+
├─ Certificate validation
└─ All communication encrypted in transit

Layer 2: Authentication
├─ JWT Bearer token required
├─ Token validated by ABDM
└─ Token must include required claims

Layer 3: Data Encryption (6.3.5)
├─ ECDH Key Exchange
│  └─ Each data transfer uses unique ephemeral key
├─ AES-256-GCM Encryption
│  └─ Military-grade encryption
└─ Checksum Verification
   └─ SHA-256 integrity check

Layer 4: Request Validation (6.3.6)
├─ REQUEST-ID uniqueness (replay prevention)
├─ TIMESTAMP validation (time-based replay prevention)
├─ X-CM-ID verification (identity verification)
└─ Content validation (schema check)

Layer 5: Authorization
├─ Verify consentId ownership
├─ Verify transactionId validity
└─ Verify careContextReference access

Layer 6: Audit Trail
├─ All operations logged with transaction ID
├─ Timestamps preserved
└─ Error details captured

└───────────────────────────────────────────────────────────────────────────┘
```

---

## Summary of 6.3.6 Workflow

```
Your System                    ABDM CM
──────────────────────────────────────────
     │
     ├─ After 6.3.5 success
     │
     ├─ Build notification
     │   • consentId
     │   • transactionId
     │   • sessionStatus: TRANSFERRED
     │   • hiStatus: OK
     │
     ├─ Add headers
     │   • Authorization: Bearer token
     │   • REQUEST-ID: UUID
     │   • TIMESTAMP: ISO datetime
     │   • X-CM-ID: CM identifier
     │
     └─ POST notification ───────→ Receive
                                   │
                                   ├─ Validate headers
                                   ├─ Verify JWT token
                                   ├─ Store notification
                                   └─ Return 202 Accepted
                                        │
                            Response 202 ←────
                                   │
     ├─ Log success
     └─ Complete transaction
```

---

## Data Exchange State Machine

```
              INITIAL
                │
                ↓
        ┌───────────────┐
        │ 6.3.1-6.3.4   │
        │ Handshake     │
        └───────┬───────┘
                │
                ↓
        ┌───────────────┐
        │ 6.3.5 Ready   │
        │ Encrypt Data  │
        └───────┬───────┘
                │
                ├─→ SUCCESS ─→ 6.3.5 Push ──→ HIP Notifies (6.3.6)
                │
                ├─→ FAILURE ─→ 6.3.6 FAILED
                │
                ↓
        ┌───────────────┐
        │ Data at HIU   │
        │ Processing   │
        └───────┬───────┘
                │
                ├─→ SUCCESS ─→ HIU Notifies (6.3.6) ──→ COMPLETE ✓
                │
                └─→ FAILURE ─→ 6.3.6 FAILED
```

---

This completes the visual reference for ABDM 6.3.6 implementation!
