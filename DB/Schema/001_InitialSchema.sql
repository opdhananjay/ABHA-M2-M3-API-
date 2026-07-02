
use ABDM_Middleware


SELECT * FROM LinkTokens;

/*
    ABDM Middleware Database Schema
    Project: WEBABDMM2API
    
    Execute this script against your SQL Server database to create
    all required tables for the ABDM middleware operations.
    
    Security: All application queries use parameterized commands (OWASP A03:2021).
*/

-- ============================================================================
-- Link Tokens: Stores ABDM link tokens for ABHA addresses
-- ============================================================================
--IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'LinkTokens') AND type = 'U')
--BEGIN
--    CREATE TABLE LinkTokens (
--        Id              BIGINT IDENTITY(1,1) PRIMARY KEY,
--        AbhaAddress     NVARCHAR(100)   NOT NULL,
--        LinkToken       NVARCHAR(500)   NOT NULL,
--        HipId           NVARCHAR(100)   NOT NULL,
--        RequestId       NVARCHAR(100)   NOT NULL,
--        ExpiresAtUtc    DATETIME2       NOT NULL,
--        CreatedAtUtc    DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
--        IsActive        BIT             NOT NULL DEFAULT 1,

--        INDEX IX_LinkTokens_AbhaAddress_HipId NONCLUSTERED (AbhaAddress, HipId, IsActive, ExpiresAtUtc),
--        INDEX IX_LinkTokens_RequestId NONCLUSTERED (RequestId)
--    );
--END
--GO

-- ============================================================================
-- Care Context Links: Tracks linked care contexts with ABHA addresses
-- ============================================================================
--IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'CareContextLinks') AND type = 'U')
--BEGIN
--    CREATE TABLE CareContextLinks (
--        Id                      BIGINT IDENTITY(1,1) PRIMARY KEY,
--        AbhaAddress             NVARCHAR(100)   NOT NULL,
--        CareContextReference    NVARCHAR(200)   NOT NULL,
--        CareContextDisplay      NVARCHAR(500)   NOT NULL,
--        PatientReference        NVARCHAR(200)   NOT NULL,
--        HipId                   NVARCHAR(100)   NOT NULL,
--        RequestId               NVARCHAR(100)   NOT NULL,
--        ReferenceNumber         NVARCHAR(200)   NOT NULL DEFAULT '',
--        Status                  NVARCHAR(50)    NOT NULL DEFAULT 'PENDING',
--        CreatedAtUtc            DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
--        UpdatedAtUtc            DATETIME2       NULL,

--        INDEX IX_CareContext_AbhaAddress NONCLUSTERED (AbhaAddress, CareContextReference),
--        INDEX IX_CareContext_RequestId NONCLUSTERED (RequestId)
--    );
--END
--GO

-- ============================================================================
-- Workflow Transactions: State machine for LinkAndShareDocument workflow
-- ============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'WorkflowTransactions') AND type = 'U')
BEGIN
    CREATE TABLE WorkflowTransactions (
        Id                      BIGINT IDENTITY(1,1) PRIMARY KEY,
        TransactionId           NVARCHAR(100)   NOT NULL UNIQUE,
        AbhaAddress             NVARCHAR(100)   NOT NULL,
        HipId                   NVARCHAR(100)   NOT NULL,
        PatientReference        NVARCHAR(200)   NOT NULL,
        CareContextReference    NVARCHAR(200)   NOT NULL,
        CareContextDisplay      NVARCHAR(500)   NOT NULL,
        CurrentStep             INT             NOT NULL DEFAULT 0,
        Status                  INT             NOT NULL DEFAULT 0,
        LinkToken               NVARCHAR(500)   NULL,
        LinkRequestId           NVARCHAR(100)   NULL,
        CareContextRequestId    NVARCHAR(100)   NULL,
        NotifyRequestId         NVARCHAR(100)   NULL,
        SmsRequestId            NVARCHAR(100)   NULL,
        ErrorMessage            NVARCHAR(2000)  NULL,
        CreatedAtUtc            DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc            DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),

        INDEX IX_Workflow_TransactionId NONCLUSTERED (TransactionId),
        INDEX IX_Workflow_RequestIds NONCLUSTERED (LinkRequestId, CareContextRequestId, NotifyRequestId, SmsRequestId),
        INDEX IX_Workflow_AbhaAddress NONCLUSTERED (AbhaAddress)
    );
END
GO

use ABDM_Middleware

SELECT 
    COLUMN_NAME,
    DATA_TYPE,
    CHARACTER_MAXIMUM_LENGTH,
    IS_NULLABLE
FROM INFORMATION_SCHEMA.COLUMNS
WHERE TABLE_NAME = 'WorkflowTransactions' 
  AND COLUMN_NAME = 'LinkToken';


ALTER TABLE WorkflowTransactions
ALTER COLUMN LinkToken NVARCHAR(MAX) NULL;

ALTER TABLE WorkflowTransactions
ADD RequestPayloadCareContext NVARCHAR(MAX) NULL;

SELECT * FROM WorkflowTransactions  

use ABDM_Middleware
SELECT * FROM LinkedCareContexts

SELECT TOP 1 Id, TransactionId, AbhaAddress, HipId, PatientReference, CareContextReference,
                   CareContextDisplay, CurrentStep, Status, LinkToken, LinkRequestId,
                   CareContextRequestId, NotifyRequestId, SmsRequestId, ErrorMessage,
                   CreatedAtUtc, UpdatedAtUtc, RequestPayloadCareContext
            FROM WorkflowTransactions
            WHERE AbhaAddress = 'dhananjay07@sbx'
            ORDER BY CreatedAtUtc DESC

ALTER TABLE WorkflowTransactions
ADD RequestPayloadCareContext NVARCHAR(MAX) NULL;

DBCC FREEPROCCACHE;


ALTER TABLE WorkflowTransactions
DROP COLUMN RequestPayload;

USE ABDM_Middleware;
GO

SELECT COLUMN_NAME 
FROM INFORMATION_SCHEMA.COLUMNS 
WHERE TABLE_NAME = 'WorkflowTransactions' 
  AND COLUMN_NAME = 'RequestPayloadCareContext';


IF NOT EXISTS (
    SELECT *
    FROM sys.objects
    WHERE object_id = OBJECT_ID(N'LinkedCareContexts')
      AND type = 'U'
)
BEGIN
    CREATE TABLE LinkedCareContexts
    (
        Id BIGINT IDENTITY(1,1) PRIMARY KEY,

        -- ABDM Patient Identity
        AbhaAddress               NVARCHAR(150)   NOT NULL,
        AbhaNumber                NVARCHAR(50)    NULL,

        -- HIP Information
        HipId                     NVARCHAR(100)   NOT NULL,

        -- Patient Mapping
        PatientReference          NVARCHAR(150)   NOT NULL,
        PatientDisplay            NVARCHAR(250)   NULL,

        -- Care Context Mapping
        CareContextReference      NVARCHAR(150)   NOT NULL,
        CareContextDisplay        NVARCHAR(250)   NULL,

        -- Health Information Type
        HiType                    NVARCHAR(100)   NOT NULL,

        -- ABDM Linking Metadata
        LinkRequestId             NVARCHAR(100)   NULL,
        LinkReferenceNumber       NVARCHAR(150)   NULL,

        -- Status
        IsLinked                  BIT             NOT NULL DEFAULT 1,

        LinkedAtUtc               DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),

        -- Audit
        CreatedAtUtc              DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc              DATETIME2       NULL,

        -- Optional Raw Payload
        RawPayload                NVARCHAR(MAX)   NULL,

        -- Indexes
        INDEX IX_LinkedCareContexts_AbhaAddress
            NONCLUSTERED (AbhaAddress),

        INDEX IX_LinkedCareContexts_AbhaNumber
            NONCLUSTERED (AbhaNumber),

        INDEX IX_LinkedCareContexts_PatientReference
            NONCLUSTERED (PatientReference),

        INDEX IX_LinkedCareContexts_CareContextReference
            NONCLUSTERED (CareContextReference),

        INDEX IX_LinkedCareContexts_HipId
            NONCLUSTERED (HipId),

        INDEX IX_LinkedCareContexts_IsLinked
            NONCLUSTERED (IsLinked)
    );
END
GO



use ABDM_Middleware;

SELECT * FROM UserInitiatedTransactions

 -- Table use for tracking user-initiated transactions across the ABDM workflow,
 -- from discovery to linking
CREATE TABLE UserInitiatedTransactions
(
    Id BIGINT IDENTITY(1,1) PRIMARY KEY,

    -- ABDM Transaction Tracking
    TransactionId NVARCHAR(100) NOT NULL,
    RequestId NVARCHAR(100) NULL,

    -- ABDM Ecosystem
    HipId NVARCHAR(100) NOT NULL,

    -- Patient Identity
    AbhaAddress NVARCHAR(150) NOT NULL,
    AbhaNumber NVARCHAR(50) NULL,
    MobileNumber NVARCHAR(20) NULL,

    -- Patient Details
    PatientId NVARCHAR(100) NULL,
    PatientName NVARCHAR(255) NULL,
    Gender NVARCHAR(10) NULL,
    YearOfBirth INT NULL,

    -- Workflow Tracking
    CurrentStep INT NOT NULL DEFAULT 0,
    Status INT NOT NULL DEFAULT 0,

    -- Discovery Data
    DiscoveredCareContextsJson NVARCHAR(MAX) NULL,

    -- Linking Details
    LinkReferenceNumber NVARCHAR(100) NULL,
    AuthenticationType NVARCHAR(50) NULL,
    LinkRequestId NVARCHAR(100) NULL,

    -- Error Tracking
    ErrorMessage NVARCHAR(MAX) NULL,

    -- Raw Payload Tracking
    RequestPayload NVARCHAR(MAX) NULL,
    ResponsePayload NVARCHAR(MAX) NULL,

    -- Audit
    CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),

    DiscoveryCompletedAtUtc DATETIME2 NULL,
    LinkCompletedAtUtc DATETIME2 NULL,

    -- Constraints
    CONSTRAINT UQ_UserInitiatedTransactions_TransactionId
        UNIQUE (TransactionId)
);
GO

CREATE INDEX IX_UserInitiatedTransactions_RequestId ON UserInitiatedTransactions(RequestId);
CREATE INDEX IX_UserInitiatedTransactions_AbhaAddress ON UserInitiatedTransactions(AbhaAddress);
CREATE INDEX IX_UserInitiatedTransactions_Status ON UserInitiatedTransactions(Status);






SELECT * FROM ConsentGrants;
DROP TABLE ConsentGrants

-- ============================================================================
-- Consent Grants: Stores ABDM consent artefacts from consent manager
-- ============================================================================
IF NOT EXISTS (
    SELECT * 
    FROM sys.objects 
    WHERE object_id = OBJECT_ID(N'ConsentGrants') 
      AND type = 'U'
)
BEGIN
    CREATE TABLE ConsentGrants
    (
        Id                          BIGINT IDENTITY(1,1) PRIMARY KEY,

        -- Core ABDM Consent Details
        ConsentId                   NVARCHAR(100)   NOT NULL UNIQUE,
        ConsentStatus               NVARCHAR(50)    NOT NULL,   -- GRANTED / REVOKED / EXPIRED

        -- Patient + Ecosystem
        AbhaAddress                 NVARCHAR(150)   NOT NULL,
        HipId                       NVARCHAR(100)   NOT NULL,
        HiuId                       NVARCHAR(100)   NULL,
        ConsentManagerId            NVARCHAR(100)   NULL,

        -- Consent Metadata
        SchemaVersion               NVARCHAR(20)    NULL,
        PurposeCode                 NVARCHAR(50)    NULL,
        PurposeText                 NVARCHAR(200)   NULL,
        PurposeRefUri               NVARCHAR(500)   NULL,

        -- Permission
        AccessMode                  NVARCHAR(50)    NOT NULL,
        PermissionFromUtc           DATETIME2       NOT NULL,
        PermissionToUtc             DATETIME2       NOT NULL,
        DataEraseAtUtc              DATETIME2       NOT NULL,

        -- Frequency
        FrequencyUnit               NVARCHAR(50)    NULL,
        FrequencyValue              INT             NULL,
        FrequencyRepeats            INT             NULL,

        -- HI Types + Care Contexts
        HiTypesJson                 NVARCHAR(MAX)   NOT NULL,
        CareContextsJson            NVARCHAR(MAX)   NULL,

        -- Signature
        Signature                   NVARCHAR(MAX)   NULL,

        -- Full Raw Payload
        RawPayload                  NVARCHAR(MAX)   NOT NULL,

        -- Tracking
        GrantedAtUtc                DATETIME2       NULL,
        RevokedAtUtc                DATETIME2       NULL,

        CreatedAtUtc                DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc                DATETIME2       NULL,

        IsActive                    BIT             NOT NULL DEFAULT 1,

        -- Indexes
        INDEX IX_ConsentGrants_ConsentId 
            NONCLUSTERED (ConsentId),

        INDEX IX_ConsentGrants_AbhaAddress 
            NONCLUSTERED (AbhaAddress, IsActive),

        INDEX IX_ConsentGrants_HipId 
            NONCLUSTERED (HipId),

        INDEX IX_ConsentGrants_Status 
            NONCLUSTERED (ConsentStatus),

        INDEX IX_ConsentGrants_CreatedAt 
            NONCLUSTERED (CreatedAtUtc DESC)
    );
END
GO



-- ============================================================================
-- Callback Logs: Audit trail for all ABDM callback payloads
-- ============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'CallbackLogs') AND type = 'U')
BEGIN
    CREATE TABLE CallbackLogs (
        Id              BIGINT IDENTITY(1,1) PRIMARY KEY,
        RequestId       NVARCHAR(100)   NOT NULL,
        CallbackType    NVARCHAR(100)   NOT NULL,
        RequestBody     NVARCHAR(MAX)   NOT NULL,
        TransactionId   NVARCHAR(100)   NULL,
        AbhaAddress     NVARCHAR(100)   NULL,
        ReceivedAtUtc   DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),

        INDEX IX_Callback_RequestId NONCLUSTERED (RequestId),
        INDEX IX_Callback_TransactionId NONCLUSTERED (TransactionId),
        INDEX IX_Callback_ReceivedAt NONCLUSTERED (ReceivedAtUtc)
    );
END
GO

SELECT * FROM CallbackLogs 

-- ============================================================================
-- Session Tokens: Persists ABDM access and refresh tokens for reuse
-- ============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'SessionTokens') AND type = 'U')
BEGIN
    CREATE TABLE SessionTokens (
        Id                          BIGINT IDENTITY(1,1) PRIMARY KEY,
        AccessToken                 NVARCHAR(2000)  NOT NULL,
        RefreshToken                NVARCHAR(2000)  NOT NULL,
        TokenType                   NVARCHAR(50)    NOT NULL,
        ExpiresIn                   INT             NOT NULL,
        RefreshExpiresIn            INT             NOT NULL,
        AccessTokenExpiresAtUtc     DATETIME2       NOT NULL,
        RefreshTokenExpiresAtUtc    DATETIME2       NOT NULL,
        CreatedAtUtc                DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
        IsActive                    BIT             NOT NULL DEFAULT 1,

        INDEX IX_SessionTokens_Active NONCLUSTERED (IsActive, CreatedAtUtc DESC)
    );
END
GO

-- ============================================================================
-- OpenID Configurations: Caches ABDM OpenID configuration (jwks_uri)
-- ============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'OpenIdConfigurations') AND type = 'U')
BEGIN
    CREATE TABLE OpenIdConfigurations (
        Id              BIGINT IDENTITY(1,1) PRIMARY KEY,
        JwksUri         NVARCHAR(1000)  NOT NULL,
        CreatedAtUtc    DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
        IsActive        BIT             NOT NULL DEFAULT 1,

        INDEX IX_OpenIdConfig_Active NONCLUSTERED (IsActive, CreatedAtUtc DESC)
    );
END
GO

-- ============================================================================
-- Keycloak Certificates: Caches the full JWKS key set as JSON
-- ============================================================================
IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'KeycloakCertificates') AND type = 'U')
BEGIN
    CREATE TABLE KeycloakCertificates (
        Id              BIGINT IDENTITY(1,1) PRIMARY KEY,
        KeysJson        NVARCHAR(MAX)   NOT NULL,
        CreatedAtUtc    DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
        IsActive        BIT             NOT NULL DEFAULT 1,

        INDEX IX_KeycloakCerts_Active NONCLUSTERED (IsActive, CreatedAtUtc DESC)
    );
END
GO



-- 

-- TABLE USED 

--- CallbackLogs 
--- SessionTokens
--- OpenIdConfigurations 
--- KeycloakCertificates
--- WorkflowTransactions
--- LinkedCareContexts
--- UserInitiatedTransactions
--- ConsentGrants
--- HealthInformationRequests


--========================
--   -- Consent Grants: Stores ABDM consent artefacts from consent manager
--========================

CREATE TABLE ConsentGrants
(
    Id BIGINT IDENTITY(1,1) PRIMARY KEY,

    ConsentId NVARCHAR(100) NOT NULL UNIQUE,
    RequestId NVARCHAR(100) NULL,

    PatientAbhaAddress NVARCHAR(150) NOT NULL,

    HipId NVARCHAR(100) NULL,
    HiuId NVARCHAR(100) NULL,

    Status NVARCHAR(50) NOT NULL, -- GRANTED / REVOKED

    PurposeCode NVARCHAR(50) NULL,
    PurposeText NVARCHAR(200) NULL,
    PurposeRefUri NVARCHAR(500) NULL,

    HiTypesJson NVARCHAR(MAX) NULL,

    AccessMode NVARCHAR(50) NULL,

    PermissionFromUtc DATETIME2 NULL,
    PermissionToUtc DATETIME2 NULL,

    DataEraseAtUtc DATETIME2 NULL,

    FrequencyUnit NVARCHAR(50) NULL,
    FrequencyValue INT NULL,
    FrequencyRepeats INT NULL,

    Signature NVARCHAR(MAX) NULL,

    CreatedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAtUtc DATETIME2 NULL,
    RevokedAtUtc DATETIME2 NULL,

    RequestPayload NVARCHAR(MAX) NULL,
    ResponsePayload NVARCHAR(MAX) NULL,

    INDEX IX_ConsentGrants_ConsentId (ConsentId),
    INDEX IX_ConsentGrants_Abha (PatientAbhaAddress),
    INDEX IX_ConsentGrants_Status (Status)
);


use ABDM_Middleware;
SELECT * FROM ConsentGrants;

--=========================================
--  Health Information Requests: Tracks ABDM health information request transactions
--=========================================

SELECT * FROM HealthInformationRequests


-- Storing Health Information Request 
CREATE TABLE HealthInformationRequests
(
    Id BIGINT IDENTITY(1,1) PRIMARY KEY,

    RequestId NVARCHAR(100) NULL,

    ConsentId NVARCHAR(100) NOT NULL,

    HipId NVARCHAR(100) NULL,

    Status NVARCHAR(50) NOT NULL DEFAULT 'REQUESTED',

    DateRangeFromUtc DATETIME2 NULL,
    DateRangeToUtc DATETIME2 NULL,

    DataPushUrl NVARCHAR(MAX) NOT NULL,

    CryptoAlgorithm NVARCHAR(50) NOT NULL,
    Curve NVARCHAR(100) NOT NULL,

    DhPublicKeyExpiryUtc DATETIME2 NULL,
    DhPublicKeyParameters NVARCHAR(MAX) NULL,
    DhPublicKeyValue NVARCHAR(MAX) NOT NULL,

    Nonce NVARCHAR(MAX) NOT NULL,

    RequestedAtUtc DATETIME2 NOT NULL DEFAULT SYSUTCDATETIME(),

    AcknowledgedAtUtc DATETIME2 NULL,

    DataTransferredAtUtc DATETIME2 NULL,

    ErrorMessage NVARCHAR(MAX) NULL,

    RequestPayload NVARCHAR(MAX) NULL,

    ResponsePayload NVARCHAR(MAX) NULL
);

CREATE INDEX IX_HealthInformationRequests_ConsentId
ON HealthInformationRequests(ConsentId);

CREATE INDEX IX_HealthInformationRequests_RequestId
ON HealthInformationRequests(RequestId);

CREATE INDEX IX_HealthInformationRequests_Status
ON HealthInformationRequests(Status);


-- ============================================================================
-- M3 HIU Consent Requests: Tracks HIU-initiated consent requests
-- ============================================================================

use ABDM_Middleware
SELECT * FROM ConsentRequests


IF NOT EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'ConsentRequests') AND type = 'U')
BEGIN
    CREATE TABLE ConsentRequests
    (
        Id                      BIGINT IDENTITY(1,1) PRIMARY KEY,

        -- ABDM Request Tracking
        RequestId               NVARCHAR(100)   NOT NULL,
        ConsentRequestId        NVARCHAR(100)   NULL,
        ConsentId               NVARCHAR(100)   NULL,

        -- Patient + Ecosystem
        PatientAbhaAddress      NVARCHAR(150)   NOT NULL,
        PatientAbhaNumber       NVARCHAR(50)    NULL,
        HipId                   NVARCHAR(100)   NOT NULL,
        HiuId                   NVARCHAR(100)   NULL,

        -- Consent Metadata
        PurposeCode             NVARCHAR(50)    NULL,
        PurposeText             NVARCHAR(200)   NULL,

        -- HI Types
        HiTypesJson             NVARCHAR(MAX)   NULL,

        -- Permission
        PermissionFromUtc       DATETIME2       NULL,
        PermissionToUtc         DATETIME2       NULL,

        -- Access
        AccessMode              NVARCHAR(50)    NULL,

        -- Frequency
        FrequencyUnit           NVARCHAR(50)    NULL,
        FrequencyValue          INT             NULL,
        FrequencyRepeats        INT             NULL,

        -- Status Tracking
        Status                  NVARCHAR(50)    NOT NULL DEFAULT 'CREATED',
        ArtefactFetched         BIT             NOT NULL DEFAULT 0,

        -- Timestamps
        CreatedAtUtc            DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
        UpdatedAtUtc            DATETIME2       NULL,
        ApprovedAtUtc           DATETIME2       NULL,
        RejectedAtUtc           DATETIME2       NULL,

        -- Payloads
        RequestPayload          NVARCHAR(MAX)   NULL,
        ResponsePayload         NVARCHAR(MAX)   NULL,

        -- Indexes for efficient querying
        INDEX IX_ConsentRequests_ConsentId NONCLUSTERED (ConsentId),
        INDEX IX_ConsentRequests_RequestId NONCLUSTERED (RequestId),
        INDEX IX_ConsentRequests_Status NONCLUSTERED (Status),
        INDEX IX_ConsentRequests_AbhaAddress NONCLUSTERED (PatientAbhaAddress)
    );
END
GO




-- Query Testing 

use AIDEVDBNEW

SELECT * FROM  MSTPATINDX WHERE ABHAADDRESS = 'myabhaaddress'


SELECT h.RESULTNO,t.TESTNAME,h.RESULTDATE,h.RESULTTIME,h.REMARKS,h.labtype,H.MRNO,t.CREATEDAT,t.CREATEDON FROM 
LABRESULTHD h inner join LABRESULTDT d on h.RESULTNO = d.RESULTNO inner join 
LABTESTMAST t on t.testcode = d.TESTCODE WHERE H.MRNO  = 'SV125001158'





SELECT * FROM DDTRANHD;

SELECT * FROM LABRESULTHD;





use ABDM_Middleware

SELECT * FROM INFORMATION_SCHEMA.TABLES

SELECT * FROM ConsentRequests ORDER BY CreatedAtUtc DESC

SELECT * FROM ConsentGrants ORDER BY CreatedAtUtc DESC

SELECT * FROM HealthInformationRequests;

