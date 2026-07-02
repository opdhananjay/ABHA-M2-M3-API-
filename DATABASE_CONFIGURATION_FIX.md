# Fix Summary: Database Configuration for External Patient Data

## Problem
The `HealthDataRepository` was trying to query tables (`MSTPATINDX`, `LABRESULTHD`, etc.) that exist in a **different database** (AIDEVDBNEW) than the primary ABDM middleware database (ABDM_Middleware).

Error: `Invalid object name 'MSTPATINDX'`

## Root Cause
The application was using a single connection factory pointing to the `ABDM_Middleware` database for all repository operations, but patient data and lab results are stored in a separate `AIDEVDBNEW` database.

## Solution Implemented

### 1. **Added Patient Database Configuration** (`appsettings.json`)
```json
"PatientDatabase": {
  "ConnectionString": "Server=192.168.1.10;Database=AIDEVDBNEW;User Id=SIRAADMIN;Password=Med!@Keny@;Encrypt=True;TrustServerCertificate=True;Connection Timeout=30;",
  "CommandTimeoutSeconds": 30
}
```

### 2. **Created Patient Database Settings Class** (`Models/Configuration/PatientDatabaseSettings.cs`)
- New configuration class to bind the `PatientDatabase` section from appsettings.json
- Mirrors the structure of `DatabaseSettings` for consistency

### 3. **Created Patient Database Connection Factory** (`Data/PatientDbConnectionFactory.cs`)
- Dedicated factory for creating connections to the patient data database
- Uses `PatientDatabaseSettings` for configuration
- Returns SQL Server connections to AIDEVDBNEW database

### 4. **Updated HealthDataRepository** (`Data/Repositories/Implementations/HealthDataRepository.cs`)
- Changed constructor to inject `PatientDbConnectionFactory` instead of generic `IDbConnectionFactory`
- Updated both query methods to use the patient database connection factory
- Maintained async connection opening pattern for performance

### 5. **Updated Dependency Injection** (`Extensions/ServiceCollectionExtensions.cs`)
- Added registration of `PatientDatabaseSettings` configuration
- Registered `PatientDbConnectionFactory` as singleton in DI container
- Kept main `DbConnectionFactory` for ABDM middleware database operations

## Files Modified/Created

**Created:**
- `Models/Configuration/PatientDatabaseSettings.cs` - Configuration model
- `Data/PatientDbConnectionFactory.cs` - Connection factory for patient database

**Modified:**
- `appsettings.json` - Added PatientDatabase connection string
- `Data/Repositories/Implementations/HealthDataRepository.cs` - Uses PatientDbConnectionFactory
- `Extensions/ServiceCollectionExtensions.cs` - DI registration

## Architecture

```
┌─────────────────────────────────────────────────┐
│         ABDM Middleware Application             │
├─────────────────────────────────────────────────┤
│  Repositories Layer                             │
│  ├─ HealthInformationRequestRepository          │
│  │  └─ Uses: DbConnectionFactory                │
│  │     └─ DB: ABDM_Middleware                   │
│  │                                              │
│  └─ HealthDataRepository                        │
│     └─ Uses: PatientDbConnectionFactory         │
│        └─ DB: AIDEVDBNEW                        │
└─────────────────────────────────────────────────┘
       ↓
┌────────────────────────────────────────────────┐
│  SQL Server Instance (192.168.1.10)            │
├────────────────────────────────────────────────┤
│ Database: ABDM_Middleware                      │
│ └─ Tables: ConsentGrants, HealthInfoRequests  │
│                                                │
│ Database: AIDEVDBNEW                           │
│ └─ Tables: MSTPATINDX, LABRESULTHD, etc.      │
└────────────────────────────────────────────────┘
```

## How It Works

1. **Consent Grant Service** calls `PrepareHealthDataMain()` in HealthDataService
2. **HealthDataService** calls repository methods via IHealthDataRepository interface
3. **HealthDataRepository** injects `PatientDbConnectionFactory` which:
   - Creates connections to AIDEVDBNEW database
   - Queries patient records and lab data
   - Returns mapped entities to the service
4. Data flows back up through the service layer for FHIR bundle creation

## Next Steps

1. **Stop the debugger** and rebuild the solution
2. **Verify the connection string** in appsettings.json has correct:
   - Server IP/name
   - Database name (AIDEVDBNEW)
   - Credentials
3. **Test the flow** by triggering a health information request
4. The patient data queries should now succeed

## Performance Optimization

- Async connection opening (`await sqlConnection.OpenAsync()`) prevents thread pool starvation
- Separate connection factories avoid mixing concerns
- Connection pooling applies independently to each database connection
