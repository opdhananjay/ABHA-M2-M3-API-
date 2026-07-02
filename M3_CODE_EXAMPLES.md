# M3 HIU Consent - Copy & Paste Code Examples

## Frontend Examples (JavaScript/TypeScript)

### Example 1: Initiate Consent Request

```javascript
async function initiateConsentRequest(patientAbhaAddress, hipId, accessToken) {
    const consentPayload = {
        consent: {
            purpose: {
                text: "Treatment",
                code: "TREATMENT"
            },
            patient: { id: patientAbhaAddress },
            hiu: { id: hipId },
            requester: {
                name: "MyHIU",
                identifier: {
                    type: "HIP-ID",
                    value: hipId,
                    system: "ABDM"
                }
            },
            hiTypes: ["DiagnosticReport", "Prescription"],
            permission: {
                accessMode: "VIEW",
                dateRange: {
                    from: new Date(new Date().getFullYear(), 0, 1).toISOString(),
                    to: new Date(new Date().getFullYear(), 11, 31).toISOString()
                },
                frequency: { unit: "DAY", value: 1, repeats: 30 }
            }
        }
    };

    try {
        const response = await fetch(
            '/api/hiecm/consent/v3/request/init',
            {
                method: 'POST',
                headers: {
                    'Authorization': `Bearer ${accessToken}`,
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify(consentPayload)
            }
        );

        const data = await response.json();

        if (data.success) {
            console.log('Consent request initiated:', data.data.requestId);
            return {
                success: true,
                requestId: data.data.requestId,
                patientAbhaAddress: data.data.patientAbhaAddress
            };
        } else {
            console.error('Failed:', data.message);
            return { success: false, error: data.message };
        }
    } catch (error) {
        console.error('Error:', error);
        return { success: false, error: error.message };
    }
}

// Usage
const result = await initiateConsentRequest('patient@sbx', 'hip-001', accessToken);
```

### Example 2: Get Pending Requests

```javascript
async function getPendingRequests(patientAbhaAddress, accessToken) {
    try {
        const response = await fetch(
            `/api/hiecm/consent/v3/requests/pending/${patientAbhaAddress}`,
            {
                method: 'GET',
                headers: {
                    'Authorization': `Bearer ${accessToken}`,
                    'Content-Type': 'application/json'
                }
            }
        );

        const data = await response.json();

        if (data.success) {
            return {
                success: true,
                count: data.data.count,
                requests: data.data.data
            };
        } else {
            return { success: false, error: data.message };
        }
    } catch (error) {
        return { success: false, error: error.message };
    }
}

// Usage
const pending = await getPendingRequests('patient@sbx', accessToken);
if (pending.success) {
    console.log(`Pending requests: ${pending.count}`);
    pending.requests.forEach(req => {
        console.log(`- ${req.purposeText}: ${req.status}`);
    });
}
```

### Example 3: Display Dashboard

```javascript
async function loadConsentDashboard(patientAbhaAddress, accessToken) {
    try {
        const [pendingRes, approvedRes] = await Promise.all([
            fetch(
                `/api/hiecm/consent/v3/requests/pending/${patientAbhaAddress}`,
                { headers: { 'Authorization': `Bearer ${accessToken}` } }
            ),
            fetch(
                `/api/hiecm/consent/v3/requests/approved/${patientAbhaAddress}`,
                { headers: { 'Authorization': `Bearer ${accessToken}` } }
            )
        ]);

        const pending = await pendingRes.json();
        const approved = await approvedRes.json();

        return {
            pending: {
                count: pending.data.count,
                requests: pending.data.data,
                action: 'Waiting for patient approval...'
            },
            approved: {
                count: approved.data.count,
                requests: approved.data.data,
                action: 'Click "Fetch Records" to retrieve health data'
            }
        };
    } catch (error) {
        console.error('Dashboard load failed:', error);
        return null;
    }
}

// Usage
const dashboard = await loadConsentDashboard('patient@sbx', accessToken);
```

### Example 4: Poll for Status Updates

```javascript
async function pollConsentStatus(consentRequestId, accessToken, maxAttempts = 60) {
    return new Promise((resolve, reject) => {
        let attempts = 0;

        const interval = setInterval(async () => {
            attempts++;

            try {
                const response = await fetch(
                    `/api/hiecm/consent/v3/request-details/${consentRequestId}`,
                    {
                        headers: { 'Authorization': `Bearer ${accessToken}` }
                    }
                );

                const data = await response.json();
                const request = data.data;

                // Check if status has changed
                if (['GRANTED', 'DENIED', 'ARTEFACT_FETCHED'].includes(request.status)) {
                    clearInterval(interval);
                    resolve(request);
                }

                // Max attempts reached
                if (attempts >= maxAttempts) {
                    clearInterval(interval);
                    reject(new Error('Status check timed out'));
                }
            } catch (error) {
                if (attempts >= maxAttempts) {
                    clearInterval(interval);
                    reject(error);
                }
            }
        }, 5000); // Check every 5 seconds
    });
}

// Usage
try {
    const finalStatus = await pollConsentStatus('consent-request-id', accessToken);
    console.log('Final status:', finalStatus.status);
} catch (error) {
    console.error('Polling failed:', error);
}
```

### Example 5: Fetch Consent Artefact

```javascript
async function fetchConsentArtefact(consentId, accessToken) {
    try {
        const response = await fetch(
            '/api/hiecm/consent/v3/fetch',
            {
                method: 'POST',
                headers: {
                    'Authorization': `Bearer ${accessToken}`,
                    'Content-Type': 'application/json'
                },
                body: JSON.stringify({
                    consentId: consentId,
                    pageNumber: 1,
                    pageCount: 1
                })
            }
        );

        const data = await response.json();

        if (data.success) {
            console.log('Artefact fetch initiated:', data.data.requestId);
            return { success: true, requestId: data.data.requestId };
        } else {
            return { success: false, error: data.message };
        }
    } catch (error) {
        return { success: false, error: error.message };
    }
}
```

### Example 6: Complete Workflow

```javascript
async function completeConsentWorkflow(patientAbhaAddress, hipId, accessToken) {
    try {
        // Step 1: Initiate
        console.log('Step 1: Initiating consent request...');
        const initiateResult = await initiateConsentRequest(
            patientAbhaAddress,
            hipId,
            accessToken
        );

        if (!initiateResult.success) {
            throw new Error(`Initiate failed: ${initiateResult.error}`);
        }

        const consentRequestId = initiateResult.requestId;
        console.log(`✓ Request initiated: ${consentRequestId}`);

        // Step 2: Wait for approval
        console.log('Step 2: Waiting for patient approval (polling)...');
        const statusUpdate = await pollConsentStatus(consentRequestId, accessToken);

        if (statusUpdate.status !== 'GRANTED') {
            throw new Error(`Consent was ${statusUpdate.status}`);
        }

        const consentId = statusUpdate.consentId;
        console.log(`✓ Consent granted! ConsentId: ${consentId}`);

        // Step 3: Fetch artefact
        console.log('Step 3: Fetching consent artefact...');
        const fetchResult = await fetchConsentArtefact(consentId, accessToken);

        if (!fetchResult.success) {
            throw new Error(`Fetch failed: ${fetchResult.error}`);
        }

        console.log('✓ Artefact fetch initiated');

        // Wait for artefact callback (another poll)
        console.log('Step 4: Waiting for artefact delivery...');
        await new Promise(resolve => setTimeout(resolve, 2000)); // Wait for callback

        // Step 5: Verify artefact received
        console.log('Step 5: Verifying artefact...');
        const response = await fetch(
            `/api/hiecm/consent/v3/by-consent-id/${consentId}`,
            { headers: { 'Authorization': `Bearer ${accessToken}` } }
        );
        const data = await response.json();

        if (data.data.artefactFetched) {
            console.log('✓ Artefact received and stored!');
            console.log('Workflow completed successfully!');
            return { success: true, consentId, requestId: consentRequestId };
        }
    } catch (error) {
        console.error('Workflow failed:', error.message);
        return { success: false, error: error.message };
    }
}

// Usage
const result = await completeConsentWorkflow('patient@sbx', 'hip-001', accessToken);
```

---

## cURL Examples

### Initiate Consent

```bash
curl -X POST http://localhost:5000/api/hiecm/consent/v3/request/init \
  -H "Authorization: Bearer YOUR_ACCESS_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "consent": {
      "purpose": {
        "text": "Treatment",
        "code": "TREATMENT"
      },
      "patient": { "id": "patient@sbx" },
      "hiu": { "id": "hiu-001" },
      "requester": {
        "name": "MyHIU",
        "identifier": {
          "type": "HIP-ID",
          "value": "hiu-001",
          "system": "ABDM"
        }
      },
      "hiTypes": ["DiagnosticReport"],
      "permission": {
        "accessMode": "VIEW",
        "dateRange": {
          "from": "2024-01-01T00:00:00Z",
          "to": "2024-12-31T23:59:59Z"
        }
      }
    }
  }'
```

### Get Pending Requests

```bash
curl -X GET "http://localhost:5000/api/hiecm/consent/v3/requests/pending/patient@sbx" \
  -H "Authorization: Bearer YOUR_ACCESS_TOKEN" \
  -H "Content-Type: application/json"
```

### Get Approved Requests

```bash
curl -X GET "http://localhost:5000/api/hiecm/consent/v3/requests/approved/patient@sbx" \
  -H "Authorization: Bearer YOUR_ACCESS_TOKEN" \
  -H "Content-Type: application/json"
```

### Get All Requests (Paginated)

```bash
curl -X GET "http://localhost:5000/api/hiecm/consent/v3/requests/patient@sbx?pageNumber=1&pageSize=10" \
  -H "Authorization: Bearer YOUR_ACCESS_TOKEN" \
  -H "Content-Type: application/json"
```

### Get Request Details

```bash
curl -X GET "http://localhost:5000/api/hiecm/consent/v3/request-details/CONSENT_REQUEST_ID" \
  -H "Authorization: Bearer YOUR_ACCESS_TOKEN" \
  -H "Content-Type: application/json"
```

### Fetch Consent Artefact

```bash
curl -X POST http://localhost:5000/api/hiecm/consent/v3/fetch \
  -H "Authorization: Bearer YOUR_ACCESS_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "consentId": "CONSENT_ID",
    "pageNumber": 1,
    "pageCount": 1
  }'
```

---

## SQL Query Examples

### View Recent Consent Requests

```sql
SELECT TOP 20 
    Id, RequestId, ConsentRequestId, ConsentId,
    PatientAbhaAddress, Status, CreatedAtUtc, UpdatedAtUtc
FROM ConsentRequests
ORDER BY CreatedAtUtc DESC;
```

### View Pending Requests

```sql
SELECT * FROM ConsentRequests
WHERE Status IN ('REQUESTED', 'INITIATED', 'PENDING')
ORDER BY CreatedAtUtc DESC;
```

### View Approved Requests

```sql
SELECT * FROM ConsentRequests
WHERE Status = 'GRANTED'
AND PatientAbhaAddress = 'patient@sbx'
ORDER BY ApprovedAtUtc DESC;
```

### View Callback History

```sql
SELECT TOP 50
    RequestId, CallbackType, ReceivedAtUtc, 
    SUBSTRING(RequestBody, 1, 200) AS PayloadPreview
FROM CallbackLogs
WHERE CallbackType LIKE 'Consent%'
ORDER BY ReceivedAtUtc DESC;
```

### View Requests by Patient

```sql
SELECT 
    RequestId, Status, PurposeText, CreatedAtUtc,
    CASE 
        WHEN Status = 'GRANTED' THEN 'Approved'
        WHEN Status = 'DENIED' THEN 'Rejected'
        WHEN Status = 'ARTEFACT_FETCHED' THEN 'Records Available'
        ELSE 'Pending'
    END as DisplayStatus
FROM ConsentRequests
WHERE PatientAbhaAddress = 'patient@sbx'
ORDER BY CreatedAtUtc DESC;
```

---

## PowerShell Examples

### Initiate Consent (PowerShell)

```powershell
$token = "YOUR_ACCESS_TOKEN"
$body = @{
    consent = @{
        purpose = @{
            text = "Treatment"
            code = "TREATMENT"
        }
        patient = @{ id = "patient@sbx" }
        hiu = @{ id = "hiu-001" }
        requester = @{
            name = "MyHIU"
            identifier = @{
                type = "HIP-ID"
                value = "hiu-001"
                system = "ABDM"
            }
        }
        hiTypes = @("DiagnosticReport")
        permission = @{
            accessMode = "VIEW"
            dateRange = @{
                from = "2024-01-01T00:00:00Z"
                to = "2024-12-31T23:59:59Z"
            }
        }
    }
} | ConvertTo-Json -Depth 10

Invoke-RestMethod -Uri "http://localhost:5000/api/hiecm/consent/v3/request/init" `
    -Method POST `
    -Headers @{Authorization="Bearer $token"} `
    -ContentType "application/json" `
    -Body $body | ConvertTo-Json
```

### Get Requests (PowerShell)

```powershell
$token = "YOUR_ACCESS_TOKEN"

$response = Invoke-RestMethod -Uri "http://localhost:5000/api/hiecm/consent/v3/requests/pending/patient@sbx" `
    -Method GET `
    -Headers @{Authorization="Bearer $token"}

$response.data.data | Format-Table Id, Status, PurposeText, CreatedAtUtc
```

---

## Postman Collection (JSON)

```json
{
  "info": {
    "name": "M3 HIU Consent API",
    "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json"
  },
  "item": [
    {
      "name": "Initiate Consent",
      "request": {
        "method": "POST",
        "url": "{{base_url}}/api/hiecm/consent/v3/request/init",
        "header": [
          {"key": "Authorization", "value": "Bearer {{access_token}}"},
          {"key": "Content-Type", "value": "application/json"}
        ],
        "body": {
          "mode": "raw",
          "raw": "{\"consent\": {\"purpose\": {\"text\": \"Treatment\", \"code\": \"TREATMENT\"}, \"patient\": {\"id\": \"patient@sbx\"}, \"hiu\": {\"id\": \"hiu-001\"}, \"hiTypes\": [\"DiagnosticReport\"]}}"
        }
      }
    },
    {
      "name": "Get Pending Requests",
      "request": {
        "method": "GET",
        "url": "{{base_url}}/api/hiecm/consent/v3/requests/pending/{{patient_abha}}",
        "header": [
          {"key": "Authorization", "value": "Bearer {{access_token}}"}
        ]
      }
    }
  ],
  "variable": [
    {"key": "base_url", "value": "http://localhost:5000"},
    {"key": "access_token", "value": "your_token_here"},
    {"key": "patient_abha", "value": "patient@sbx"}
  ]
}
```

---

## Debugging Helpers

### Check Database State

```javascript
// In browser console, after API call
async function checkDatabaseState(requestId) {
    const response = await fetch(
        `/api/hiecm/consent/v3/request-details/${requestId}`,
        { headers: { 'Authorization': `Bearer ${accessToken}` } }
    );
    const data = await response.json();
    console.table(data.data);
}
```

### Simulate Callback (for testing)

```javascript
// Simulate on-init callback
async function simulateOnInitCallback(requestId, consentRequestId) {
    const response = await fetch(
        '/api/v3/hiu/consent/request/on-init',
        {
            method: 'POST',
            headers: { 'Content-Type': 'application/json' },
            body: JSON.stringify({
                requestId: requestId,
                timestamp: new Date().toISOString(),
                acknowledgement: {
                    status: "OK",
                    consentRequestId: consentRequestId
                }
            })
        }
    );
    console.log('Callback response:', await response.json());
}
```

---

**Note**: Replace placeholders (YOUR_ACCESS_TOKEN, patient@sbx, etc.) with actual values before using these examples.
