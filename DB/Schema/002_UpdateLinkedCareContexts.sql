/*
    ABDM Middleware Database Schema Update
    Project: WEBABDMM2API

    This script updates the LinkedCareContexts table to store ONE ROW per callback
    with patients and care contexts stored as JSON arrays instead of multiple rows.

    BACKUP YOUR DATA BEFORE RUNNING THIS SCRIPT!
*/

USE ABDM_Middleware;
GO

-- ============================================================================
-- Step 1: Drop the existing LinkedCareContexts table (or rename for backup)
-- ============================================================================

-- Option A: Drop the table (if no data needs to be preserved)
IF EXISTS (SELECT * FROM sys.objects WHERE object_id = OBJECT_ID(N'LinkedCareContexts') AND type = 'U')
BEGIN
    DROP TABLE LinkedCareContexts;
    PRINT 'Dropped existing LinkedCareContexts table.';
END
GO

-- Option B: Rename for backup (uncomment if you want to preserve data)
-- EXEC sp_rename 'LinkedCareContexts', 'LinkedCareContexts_Backup_OLD';
-- GO

-- ============================================================================
-- Step 2: Create the new LinkedCareContexts table with JSON array storage
-- ============================================================================

CREATE TABLE LinkedCareContexts
(
    Id                      BIGINT IDENTITY(1,1) PRIMARY KEY,

    -- ========== ABHA PATIENT IDENTITY ==========
    AbhaAddress             NVARCHAR(150)   NOT NULL,
    AbhaNumber              NVARCHAR(50)    NULL,

    -- ========== HIP REFERENCE ==========
    HipId                   NVARCHAR(100)   NOT NULL,

    -- ========== PATIENTS & CARE CONTEXTS (stored as JSON arrays) ==========
    -- Format: [{"referenceNumber":"...", "display":"...", "hiType":"...", "count":1, "careContexts":[{"referenceNumber":"...", "display":"..."}]}]
    PatientsJson            NVARCHAR(MAX)   NULL,
    PatientCount            INT             NOT NULL DEFAULT 0,
    CareContextCount        INT             NOT NULL DEFAULT 0,

    -- ========== ABDM LINKING METADATA ==========
    LinkRequestId           NVARCHAR(100)   NULL,
    LinkReferenceNumber     NVARCHAR(150)   NULL,

    -- ========== STATUS ==========
    IsLinked                BIT             NOT NULL DEFAULT 1,

    -- ========== TIMESTAMPS ==========
    LinkedAtUtc             DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
    CreatedAtUtc            DATETIME2       NOT NULL DEFAULT SYSUTCDATETIME(),
    UpdatedAtUtc            DATETIME2       NULL,
    UnlinkedAtUtc           DATETIME2       NULL,

    -- ========== AUDIT & DEBUG ==========
    -- Complete original LinkCareContextReq payload as JSON
    RawPayload              NVARCHAR(MAX)   NULL,

    -- ========== INDEXES ==========
    INDEX IX_LinkedCareContexts_AbhaAddress NONCLUSTERED (AbhaAddress),
    INDEX IX_LinkedCareContexts_AbhaNumber NONCLUSTERED (AbhaNumber),
    INDEX IX_LinkedCareContexts_HipId NONCLUSTERED (HipId),
    INDEX IX_LinkedCareContexts_LinkRequestId NONCLUSTERED (LinkRequestId),
    INDEX IX_LinkedCareContexts_IsLinked NONCLUSTERED (IsLinked),
    INDEX IX_LinkedCareContexts_LinkedAtUtc NONCLUSTERED (LinkedAtUtc DESC)
);
GO

PRINT 'Created new LinkedCareContexts table with JSON array storage.';
GO

-- ============================================================================
-- Step 3: Example queries to work with the JSON data
-- ============================================================================

-- Query to extract individual patients from JSON array:
/*
SELECT 
    lcc.Id,
    lcc.AbhaAddress,
    lcc.HipId,
    JSON_VALUE(patient.value, '$.referenceNumber') AS PatientReference,
    JSON_VALUE(patient.value, '$.display') AS PatientDisplay,
    JSON_VALUE(patient.value, '$.hiType') AS HiType,
    JSON_VALUE(patient.value, '$.count') AS RecordCount,
    lcc.PatientCount,
    lcc.CareContextCount,
    lcc.LinkedAtUtc
FROM LinkedCareContexts lcc
CROSS APPLY OPENJSON(lcc.PatientsJson) AS patient
WHERE lcc.AbhaAddress = 'user@sbx' AND lcc.IsLinked = 1;
*/

-- Query to extract individual care contexts from nested JSON:
/*
SELECT 
    lcc.Id,
    lcc.AbhaAddress,
    JSON_VALUE(patient.value, '$.referenceNumber') AS PatientReference,
    JSON_VALUE(careContext.value, '$.referenceNumber') AS CareContextReference,
    JSON_VALUE(careContext.value, '$.display') AS CareContextDisplay,
    JSON_VALUE(patient.value, '$.hiType') AS HiType
FROM LinkedCareContexts lcc
CROSS APPLY OPENJSON(lcc.PatientsJson) AS patient
CROSS APPLY OPENJSON(JSON_QUERY(patient.value, '$.careContexts')) AS careContext
WHERE lcc.AbhaAddress = 'user@sbx' AND lcc.IsLinked = 1;
*/

-- Query to find a specific care context reference within JSON:
/*
SELECT *
FROM LinkedCareContexts lcc
WHERE lcc.AbhaAddress = 'user@sbx'
  AND lcc.IsLinked = 1
  AND EXISTS (
      SELECT 1 
      FROM OPENJSON(lcc.PatientsJson) AS patient
      CROSS APPLY OPENJSON(JSON_QUERY(patient.value, '$.careContexts')) AS careContext
      WHERE JSON_VALUE(careContext.value, '$.referenceNumber') = 'specific-care-context-ref'
  );
*/

use ABDM_Middleware

SELECT * FROM LinkedCareContexts;






-- New Table -- 

-- ConsentGrants
---------------
--ConsentId
--AbhaAddress
--Status
--CareContexts
--HiTypes
--PermissionFrom
--PermissionTo



