# M3 HIU Consent Module - Integration Guide

## Quick Start

### 1. Database Setup

Execute the SQL migration in `DB/Schema/001_InitialSchema.sql` to create the `ConsentRequests` table.

```sql
-- The table is already defined in the schema file, just ensure it's executed
USE ABDM_Middleware;
-- Run the ConsentRequests table creation script
```

### 2. Configuration

Add these sections to `appsettings.json` (already configured):

```json
{
  "AbdmGateway": {
    "BaseUrl": "https://dev.abdm.gov.in",
    "ClientId": "your-client-id",
    "ClientSecret": "your-client-secret",
    "TimeoutSeconds": 30
  }
}
```

### 3. Dependency Injection

The services are already registered in `Extensions/ServiceCollectionExtensions.cs`:

```csharp
services.AddScoped<IHiuConsentRepository, HiuConsentRepository>();
services.AddScoped<IHiuConsentService, HiuConsentService>();
```

### 4. API Routes

The controllers are automatically discovered. Routes are available at:

```
POST   /api/hiecm/consent/v3/request/init
POST   /api/hiecm/consent/v3/request/status
POST   /api/hiecm/consent/v3/fetch
GET    /api/hiecm/consent/v3/requests/pending/{patientAbhaAddress}
GET    /api/hiecm/consent/v3/requests/approved/{patientAbhaAddress}
GET    /api/hiecm/consent/v3/requests/{patientAbhaAddress}
GET    /api/hiecm/consent/v3/request-details/{consentRequestId}
GET    /api/hiecm/consent/v3/by-consent-id/{consentId}
```

### 5. Callback Configuration

Register these callback endpoints with ABDM Gateway:

```
POST   /api/v3/hiu/consent/request/on-init
POST   /api/v3/hiu/consent/request/on-status
POST   /api/v3/hiu/consent/request/notify
POST   /api/v3/hiu/consent/on-fetch
```

## Frontend Integration

### Display Pending Requests

```javascript
// Get pending consent requests for a patient
async function getPendingRequests(patientAbhaAddress) {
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
    return await response.json();
}
```

### Initiate Consent Request

```javascript
async function initiateConsentRequest(consentDetails, accessToken) {
    const response = await fetch(
        '/api/hiecm/consent/v3/request/init',
        {
            method: 'POST',
            headers: {
                'Authorization': `Bearer ${accessToken}`,
                'Content-Type': 'application/json'
            },
            body: JSON.stringify({
                consent: {
                    patient: { id: consentDetails.patientAbhaAddress },
                    hiu: { id: consentDetails.hiuId },
                    purpose: {
                        code: 'TREATMENT',
                        text: 'Treatment'
                    },
                    hiTypes: consentDetails.hiTypes,
                    permission: {
                        accessMode: 'VIEW',
                        dateRange: {
                            from: consentDetails.dateFrom,
                            to: consentDetails.dateTo
                        },
                        frequency: {
                            unit: 'DAY',
                            value: 1,
                            repeats: 30
                        }
                    }
                }
            })
        }
    );
    return await response.json();
}
```

### Display Approved Requests with Fetch Button

```javascript
async function getApprovedRequests(patientAbhaAddress) {
    const response = await fetch(
        `/api/hiecm/consent/v3/requests/approved/${patientAbhaAddress}`,
        {
            method: 'GET',
            headers: {
                'Authorization': `Bearer ${accessToken}`,
                'Content-Type': 'application/json'
            }
        }
    );
    return await response.json();
}

// When user clicks "Fetch Records" button
async function fetchConsentArtefact(consentId, accessToken) {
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
    return await response.json();
}
```

### Poll for Status Updates (Optional)

```javascript
async function pollConsentStatus(consentRequestId, accessToken) {
    return new Promise((resolve, reject) => {
        const maxAttempts = 60; // 5 minutes with 5-second intervals
        let attempts = 0;

        const interval = setInterval(async () => {
            attempts++;

            try {
                const response = await fetch(
                    `/api/hiecm/consent/v3/request-details/${consentRequestId}`,
                    {
                        method: 'GET',
                        headers: {
                            'Authorization': `Bearer ${accessToken}`,
                            'Content-Type': 'application/json'
                        }
                    }
                );
                const data = await response.json();

                // If status changed or max attempts reached
                if (data.data.status === 'GRANTED' || 
                    data.data.status === 'DENIED' || 
                    attempts >= maxAttempts) {
                    clearInterval(interval);
                    resolve(data.data);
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
```

## Workflow Examples

### Example 1: Complete Consent Flow

```javascript
async function completeConsentFlow(patientAbhaAddress, hiuId, accessToken) {
    try {
        // Step 1: Initiate consent request
        console.log('Step 1: Initiating consent request...');
        const initiateResponse = await initiateConsentRequest({
            patientAbhaAddress,
            hiuId,
            hiTypes: ['DiagnosticReport', 'Prescription'],
            dateFrom: '2024-01-01T00:00:00Z',
            dateTo: '2024-12-31T23:59:59Z'
        }, accessToken);

        if (!initiateResponse.success) {
            throw new Error(initiateResponse.message);
        }

        const requestId = initiateResponse.data.requestId;
        console.log(`Consent request initiated: ${requestId}`);

        // Step 2: Wait for patient approval (poll status)
        console.log('Step 2: Waiting for patient approval...');
        const statusUpdate = await pollConsentStatus(requestId, accessToken);

        if (statusUpdate.status !== 'GRANTED') {
            throw new Error('Consent was not granted by patient');
        }

        console.log(`Consent granted! ConsentId: ${statusUpdate.consentId}`);

        // Step 3: Fetch consent artefact
        console.log('Step 3: Fetching consent artefact...');
        const fetchResponse = await fetchConsentArtefact(
            statusUpdate.consentId,
            accessToken
        );

        if (!fetchResponse.success) {
            throw new Error(fetchResponse.message);
        }

        console.log('Consent artefact fetched successfully!');
        console.log('Consent workflow completed successfully');

        return {
            success: true,
            consentId: statusUpdate.consentId,
            requestId,
            message: 'Consent workflow completed'
        };
    } catch (error) {
        console.error('Consent workflow failed:', error);
        return {
            success: false,
            error: error.message
        };
    }
}
```

### Example 2: Display Dashboard

```javascript
async function loadConsentDashboard(patientAbhaAddress, accessToken) {
    try {
        // Get all request states
        const [pendingRes, approvedRes] = await Promise.all([
            fetch(`/api/hiecm/consent/v3/requests/pending/${patientAbhaAddress}`, {
                headers: { 'Authorization': `Bearer ${accessToken}` }
            }),
            fetch(`/api/hiecm/consent/v3/requests/approved/${patientAbhaAddress}`, {
                headers: { 'Authorization': `Bearer ${accessToken}` }
            })
        ]);

        const pending = await pendingRes.json();
        const approved = await approvedRes.json();

        // Build UI
        const dashboard = {
            pending: {
                count: pending.data.data.length,
                requests: pending.data.data,
                action: 'Awaiting patient approval...'
            },
            approved: {
                count: approved.data.data.length,
                requests: approved.data.data,
                action: 'Click "Fetch Records" to retrieve health data'
            }
        };

        return dashboard;
    } catch (error) {
        console.error('Failed to load dashboard:', error);
        return null;
    }
}
```

## Error Handling

All API responses follow this structure:

```json
{
  "success": true/false,
  "statusCode": 200/400/404/500,
  "message": "Human readable message",
  "data": {},
  "correlationId": "unique-id-for-tracking"
}
```

### Handle Errors

```javascript
async function apiCall(url, options) {
    try {
        const response = await fetch(url, options);
        const data = await response.json();

        if (!data.success) {
            console.error(`API Error: ${data.message}`, {
                statusCode: data.statusCode,
                correlationId: data.correlationId
            });
            throw new Error(data.message);
        }

        return data.data;
    } catch (error) {
        console.error('Request failed:', error);
        // Show user-friendly error message
        alert(`Error: ${error.message}`);
        throw error;
    }
}
```

## Monitoring & Debugging

### Check Callback Logs

All ABDM callbacks are logged in the `CallbackLogs` table. Query them:

```sql
SELECT TOP 100
    RequestId,
    CallbackType,
    TransactionId,
    ReceivedAtUtc,
    RequestBody
FROM CallbackLogs
ORDER BY ReceivedAtUtc DESC;
```

### Track Consent Request

```sql
SELECT
    Id,
    RequestId,
    ConsentRequestId,
    ConsentId,
    PatientAbhaAddress,
    Status,
    CreatedAtUtc,
    UpdatedAtUtc,
    ApprovedAtUtc,
    RejectedAtUtc,
    ArtefactFetched
FROM ConsentRequests
WHERE PatientAbhaAddress = 'patient@sbx'
ORDER BY CreatedAtUtc DESC;
```

### View Audit Trail

```sql
SELECT
    RequestPayload,
    ResponsePayload
FROM ConsentRequests
WHERE ConsentRequestId = 'your-consent-request-id';
```

## Testing Checklist

- [ ] API endpoint POST /api/hiecm/consent/v3/request/init works
- [ ] ConsentRequests table is created and insert works
- [ ] On-init callback updates ConsentRequestId correctly
- [ ] Frontend can retrieve pending requests
- [ ] On-notify callback handles GRANTED/DENIED status
- [ ] Frontend can retrieve approved requests
- [ ] Fetch artefact endpoint works
- [ ] On-fetch callback stores permission details
- [ ] Correlation ID is propagated in all logs
- [ ] Error handling returns correct status codes
- [ ] Callbacks return 202 Accepted

## Common Issues & Solutions

### Issue: "ConsentRequestId not found in on-init callback"
- **Cause**: ABDM response format mismatch
- **Solution**: Check ABDM API documentation for correct field names

### Issue: "Null reference for ConsentId when status is GRANTED"
- **Cause**: Frontend not handling null ConsentId in DENIED status
- **Solution**: Check status first before accessing ConsentId

### Issue: "Permission dates not stored after fetch"
- **Cause**: Callback parser not extracting nested permission details
- **Solution**: Verify JSON structure in on-fetch callback

### Issue: "Status not updating after on-status callback"
- **Cause**: ConsentRequestId mismatch between request and callback
- **Solution**: Log both values and ensure they match exactly

## Performance Considerations

1. **Pagination**: Use pageNumber and pageSize for large datasets
2. **Indexes**: Queries use ConsentId, RequestId, Status, AbhaAddress indexes
3. **Caching**: Consider caching pending/approved counts on frontend
4. **Batch Operations**: For bulk requests, consider async background jobs

## Security Best Practices

1. Always validate access tokens before processing
2. Log correlation IDs for audit trail
3. Never expose full payloads to frontend (only summary data)
4. Validate ABDM callback signatures (when implemented)
5. Use HTTPS in production
6. Implement rate limiting on API endpoints
7. Add request logging middleware

## Support

For issues or questions:
1. Check correlation ID in error response
2. Query CallbackLogs table for callback details
3. Check ConsentRequests table for workflow state
4. Review application logs for detailed error messages
5. Contact ABDM support with correlation ID for gateway issues
