/*
    ABDM Middleware Database Schema - Health Information Requests Table
    Project: WEBABDMM2API

    This script creates the HealthInformationRequests table to store health information
    request callbacks received from ABDM (6.3.3 Data Flow).

    Table Purpose:
    - Store health information request details from HIU via ABDM
    - Track request processing status (RECEIVED -> ACKNOWLEDGED -> DATA_FETCHED -> ENCRYPTED -> PUSHED)
    - Store encryption parameters (cryptoAlg, curve, dhPublicKey, nonce) for secure data push
    - Maintain audit trail of all HI requests for compliance and debugging

    Related Endpoints:
    - 6.3.3: POST /api/v3/hip/health-information/request (receive HI request from ABDM)
    - 6.3.4: POST /api/hiecm/data-flow/v3/health-information/hip/on-request (acknowledge receipt)
    - 6.3.5: POST dataPushUrl (push encrypted health data to HIU)
*/

USE ABDM_Middleware;
GO

-- ============================================================================
-- Sample Data (for testing)
-- ============================================================================
/*
-- To test the table structure, uncomment and run:
INSERT INTO HealthInformationRequests 
(TransactionId, RequestId, ConsentId, DateRangeFrom, DateRangeTo, DataPushUrl, 
 CryptoAlgorithm, Curve, DhPublicKey, Nonce, Status, ReceivedAtUtc, RequestPayload)
VALUES 
(
    'txn-' + CONVERT(NVARCHAR(36), NEWID()),
    'req-' + CONVERT(NVARCHAR(36), NEWID()),
    'con-' + CONVERT(NVARCHAR(36), NEWID()),
    '2024-01-01',
    '2024-12-31',
    'https://webhook.site/your-webhook-url/v3/data/push',
    'ECDH',
    'Curve25519',
    '{"expiry":"2124-12-09T00:00:00.000Z","parameters":"Curve25519/32byte random key","keyValue":"BCpsBW37KgfLyjxJK0zHHG26hDjxzK368DEO4PapzFhQM0cghZziKuvJh5/anTnHitVHKMn0Owr1HvcH1fm0DpA="}',
    '0ka0stPfqmXWhX+ODC/iOFMO0PXFdRjBdcEGbv55qqc=',
    'RECEIVED',
    GETUTCDATE(),
    '{"hiRequest":{"consent":{"id":"test-consent"},"dateRange":{"from":"2024-01-01","to":"2024-12-31"},"dataPushUrl":"https://webhook.site/...","keyMaterial":{"cryptoAlg":"ECDH","curve":"Curve25519","dhPublicKey":{...},"nonce":"..."}}}'
);

-- Verify insertion:
SELECT * FROM HealthInformationRequests;
*/
