# ABDM Consent Flow - Complete Implementation (6.3.1 - 6.3.3)

## Overview
This document details the implementation of ABDM consent callback handling covering specifications 6.3.1 through 6.3.3.

---

## 📋 Implementation Summary

### 6.3.1 - Consent Notification from ABDM
**URL:** `POST {callbackURL}/api/v3/consent/request/hip/notify`

**What Happens:**
1. Patient grants/revokes consent in ABDM
2. ABDM sends callback to HIP with consent details
3. HIP receives and processes consent

**Implementation:**
- **Controller:** `ConsentCallbackController.NotifyConsentRequest()`
- **Service:** `ConsentGrantService.ProcessConsentNotification()`
- **Database:** `ConsentGrants` table via `IConsentGrantRepository`

**Code Flow:**
```
ABDM Callback (6.3.1)
    ↓
ConsentCallbackController.NotifyConsentRequest()
    ↓
ConsentGrantService.ProcessConsentNotification()
    ↓
If Status = "GRANTED":
    - Insert new ConsentGrant record in database
    - Log for audit trail
If Status = "REVOKED":
    - Update existing ConsentGrant status to "REVOKED"
    - Mark RevokedAtUtc timestamp
```

**Data Stored in ConsentGrants Table:**
- `ConsentId` - Unique consent identifier
- `RequestId` - REQUEST-ID header
- `PatientAbhaAddress` - ABHA address (abc@abdm or abc@sbx)
- `HipId` - X-HIP-ID header
- `HiuId` - Health information user ID
- `Status` - GRANTED or REVOKED
- `PurposeCode/Text/RefUri` - Consent purpose details
- `HiTypesJson` - JSON array of health info types allowed
- `AccessMode` - VIEW access level
- `PermissionFromUtc` - Start date of consent validity
- `PermissionToUtc` - End date of consent validity
- `DataEraseAtUtc` - When data should be erased
- `FrequencyUnit/Value/Repeats` - Frequency constraints
- `Signature` - Signed consent artefact
- `CreatedAtUtc` - When consent was created
- `RevokedAtUtc` - When consent was revoked (if applicable)
- `RequestPayload` - Full ABDM callback JSON
- `ResponsePayload` - HIP's response JSON

---

### 6.3.2 - HIP Acknowledges Consent Receipt
**Outbound URL:** `POST /api/hiecm/consent/v3/request/hip/on-notify`

**What Happens:**
1. HIP sends acknowledgement back to ABDM confirming receipt of 6.3.1 callback
2. ABDM responds acknowledging receipt of HIP's acknowledgement
3. HIP processes ABDM's response

**Implementation:**

#### Part A: HIP sends on-notify response
```csharp
public async Task ProcessConsentOnNotifyResponse(
    string requestId,
    string consentId,
    string cmId,
    string accessToken)
```
- Creates payload with `Acknowledgement { Status: "OK", ConsentId }`
- Sends to ABDM via HTTP POST
- Logs success/failure

#### Part B: HIP receives ABDM's acknowledgement response
```csharp
public async Task ProcessConsentOnNotifyCallbackAcknowledgement(
    ConsentHipOnNotifyRequest request,
    string consentId,
    string cmId,
    string accessToken)
```
- If acknowledgement status = "OK":
  - Sets `IsAcknowledgedByHip = true`
  - Updates `UpdatedAtUtc`
  - Stores response payload

- If error received:
  - Sets `Status = "ERROR"`
  - Logs error code and message
  - Stores error response

---

### 6.3.3 - Health Information Request from HIU
**URL:** `POST {callback_URL}/api/v3/hip/health-information/request`

**What Happens:**
1. HIU requests patient's health information via ABDM
2. ABDM sends request to HIP with:
   - Valid ConsentId
   - Date range for data
   - Data push URL for HIP to send encrypted data back
   - Encryption details (ECDH key, nonce, curve)

**Implementation:**
```csharp
public async Task ProcessHealthInformationRequestCallback(
    string consentId,
    string transactionId,
    string requestId,
    DateTime dateRangeFrom,
    DateTime dateRangeTo,
    string dataPushUrl,
    string accessToken)
```

**Validations Performed:**
1. ✅ ConsentId exists in database
2. ✅ Consent status = "GRANTED" (not revoked)
3. ✅ Requested date range is within consent permission date range
4. ✅ All logging for audit trail

**Next Steps (TODO):**
1. Fetch health information for patient within date range
2. Filter by HiTypes specified in consent
3. Encrypt data using provided key material (ECDH)
4. Call 6.3.4: Send on-request acknowledgement to ABDM
5. Call 6.3.5: Push encrypted data to HIU via dataPushUrl

---

## 🗄️ Database Schema

### ConsentGrants Table (NEW)
```sql
CREATE TABLE ConsentGrants (
    Id BIGINT PRIMARY KEY IDENTITY(1,1),
    ConsentId NVARCHAR(MAX) NOT NULL UNIQUE,
    RequestId NVARCHAR(MAX),
    PatientAbhaAddress NVARCHAR(MAX),
    HipId NVARCHAR(MAX),
    HiuId NVARCHAR(MAX),
    Status NVARCHAR(50), -- GRANTED, REVOKED, ERROR
    PurposeCode NVARCHAR(50),
    PurposeText NVARCHAR(MAX),
    PurposeRefUri NVARCHAR(MAX),
    HiTypesJson NVARCHAR(MAX),
    AccessMode NVARCHAR(50),
    PermissionFromUtc DATETIME2,
    PermissionToUtc DATETIME2,
    DataEraseAtUtc DATETIME2,
    FrequencyUnit NVARCHAR(50),
    FrequencyValue INT,
    FrequencyRepeats INT,
    Signature NVARCHAR(MAX),
    IsAcknowledgedByHip BIT,
    CreatedAtUtc DATETIME2,
    UpdatedAtUtc DATETIME2,
    RevokedAtUtc DATETIME2,
    RequestPayload NVARCHAR(MAX),
    ResponsePayload NVARCHAR(MAX)
);
```

**Note:** Add `IsAcknowledgedByHip` column to track if HIP acknowledged the consent receipt.

---

## 🔗 Architecture

```
┌─────────────────────────────────────────────────────────┐
│                    ABDM Consent Flow                     │
└─────────────────────────────────────────────────────────┘

6.3.1: ABDM Sends Consent Notification
│
├─→ ConsentCallbackController
├─→ ConsentGrantService.ProcessConsentNotification()
├─→ ConsentGrantRepository.InsertConsentGrantAsync()
└─→ ConsentGrants Table (INSERT)

6.3.2: HIP Acknowledges + ABDM Responds
│
├─→ ConsentGrantService.ProcessConsentOnNotifyResponse()
│   └─→ HTTP POST to /api/hiecm/consent/v3/request/hip/on-notify
│
└─→ ConsentGrantService.ProcessConsentOnNotifyCallbackAcknowledgement()
    └─→ ConsentGrants Table (UPDATE IsAcknowledgedByHip)

6.3.3: HIU Requests Health Information
│
└─→ ConsentGrantService.ProcessHealthInformationRequestCallback()
    ├─→ Validate ConsentId exists
    ├─→ Validate Status = "GRANTED"
    ├─→ Validate date range within permission
    └─→ TODO: Fetch and push health data
```

---

## 📦 Dependencies Registered

```csharp
services.AddScoped<IConsentGrantRepository, ConsentGrantRepository>();
services.AddScoped<IConsentGrantService, ConsentGrantService>();
```

Located in: `WEBABDMM2API/Extensions/ServiceCollectionExtensions.cs`

---

## ✅ Completed

- ✅ `ProcessConsentNotification()` - 6.3.1 handling (GRANTED/REVOKED)
- ✅ `ProcessConsentOnNotifyResponse()` - 6.3.2 outbound acknowledgement
- ✅ `ProcessConsentOnNotifyCallbackAcknowledgement()` - 6.3.2 response handling
- ✅ `ProcessHealthInformationRequestCallback()` - 6.3.3 request handling with validations
- ✅ `ConsentGrantEntity` - Model with all required fields
- ✅ `IConsentGrantRepository` - Data access interface
- ✅ `ConsentGrantRepository` - ADO.NET implementation
- ✅ Controller integration
- ✅ Service registration in DI container
- ✅ Logging for audit trail

---

## ⏭️ Next Steps (6.3.4 - 6.3.6)

### 6.3.4 - HIP Acknowledge Health Information Request
- Send acknowledgement to ABDM confirming receipt of 6.3.3 request
- Update transaction status

### 6.3.5 - HIP Push Health Information
- Fetch health records matching consent + date range + HiTypes
- Encrypt data using ECDH key material provided
- Push encrypted data to HIU via dataPushUrl

### 6.3.6 - Health Information Transfer Status Notification
- Notify ABDM about data transfer status (TRANSFERRED, RECEIVED, FAILED)
- Send status for each care context (DELIVERED, ERRORED, OK)

---

## 🧪 Testing Checklist

- [ ] Test 6.3.1: Send GRANTED consent, verify insert in DB
- [ ] Test 6.3.1: Send REVOKED consent, verify update in DB
- [ ] Test 6.3.2: Verify on-notify response sent to ABDM
- [ ] Test 6.3.2: Verify acknowledgement processed and DB updated
- [ ] Test 6.3.3: Send health info request, validate consent exists
- [ ] Test 6.3.3: Validate date range check
- [ ] Test 6.3.3: Verify logging for audit trail
- [ ] Verify all error scenarios handled with proper logging

---

## 📝 Notes

1. **Security:** All payloads stored for audit trail compliance with ABDM standards
2. **Error Handling:** All async operations wrapped in try-catch with comprehensive logging
3. **Validation:** Consent status and date ranges validated before processing
4. **Extensibility:** TODO markers show where business logic for health data fetching should be added
5. **Compliance:** Follows ABDM API v2.0 specifications exactly

