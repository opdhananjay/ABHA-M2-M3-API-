using System.Data;
using WEBABDMM2API.Data.Interfaces;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Models.Entities;
using WEBABDMM2API.Models.Enums;

namespace WEBABDMM2API.Data.Repositories.Implementations;

/// <summary>
/// ADO.NET implementation of workflow transaction repository.
/// Tracks the state machine for LinkAndShareDocument async workflows.
/// </summary>
public sealed class WorkflowTransactionRepository : IWorkflowTransactionRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<WorkflowTransactionRepository> _logger;

    public WorkflowTransactionRepository(IDbConnectionFactory connectionFactory, ILogger<WorkflowTransactionRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<WorkflowTransactionEntity?> GetByTransactionIdAsync(string transactionId)
    {
        const string sql = @"
            SELECT Id, TransactionId, AbhaAddress, HipId, PatientReference, CareContextReference,
                   CareContextDisplay, CurrentStep, Status, LinkToken, LinkRequestId,
                   CareContextRequestId, NotifyRequestId, SmsRequestId, ErrorMessage,
                   CreatedAtUtc, UpdatedAtUtc, RequestPayloadCareContext
            FROM WorkflowTransactions
            WHERE TransactionId = @TransactionId";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        AddParameter(command, "@TransactionId", DbType.String, transactionId);

        connection.Open();
        using var reader = await ExecuteReaderAsync(command);

        if (reader.Read())
            return MapToEntity(reader);

        return null;
    }

    public async Task<WorkflowTransactionEntity?> GetByRequestIdAsync(string requestId)
    {
        const string sql = @"
            SELECT Id, TransactionId, AbhaAddress, HipId, PatientReference, CareContextReference,
                   CareContextDisplay, CurrentStep, Status, LinkToken, LinkRequestId,
                   CareContextRequestId, NotifyRequestId, SmsRequestId, ErrorMessage,
                   CreatedAtUtc, UpdatedAtUtc
            FROM WorkflowTransactions
            WHERE LinkRequestId = @RequestId
               OR CareContextRequestId = @RequestId
               OR NotifyRequestId = @RequestId
               OR SmsRequestId = @RequestId";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        AddParameter(command, "@RequestId", DbType.String, requestId);

        connection.Open();
        using var reader = await ExecuteReaderAsync(command);

        if (reader.Read())
            return MapToEntity(reader);

        return null;
    }


    // Added by Dhananjay 2024-06-28:
    // GetLatestActiveByAbhaAddressAsync to fetch the latest active
    // transaction for an AbhaAddress
    public async Task<WorkflowTransactionEntity> GetLatestActiveByAbhaAddressAsync(string abhaAddress)
    {
        const string sql = @"
            SELECT TOP 1 Id, TransactionId, AbhaAddress, HipId, PatientReference, CareContextReference,
                   CareContextDisplay, CurrentStep, Status, LinkToken, LinkRequestId,
                   CareContextRequestId, NotifyRequestId, SmsRequestId, ErrorMessage,
                   CreatedAtUtc, UpdatedAtUtc, RequestPayloadCareContext
            FROM WorkflowTransactions
            WHERE AbhaAddress = @AbhaAddress AND Status IN (@ActiveStatus1)
            ORDER BY CreatedAtUtc DESC";

        using var connection = _connectionFactory.CreateConnection();

        using var command = connection.CreateCommand();

        command.CommandText = sql;

        AddParameter(command, "@AbhaAddress", DbType.String, abhaAddress);

        AddParameter(command, "@ActiveStatus1", DbType.Int32, (int)WorkflowStatus.InProgress);

        connection.Open();

        using var reader = await ExecuteReaderAsync(command);

        if (reader.Read())
            return MapToEntity(reader);

        return null;
    }

    public async Task<long> InsertTransactionAsync(WorkflowTransactionEntity entity)
    {
        const string sql = @"
            INSERT INTO WorkflowTransactions
                (TransactionId, AbhaAddress, HipId, LinkRequestId, PatientReference, CareContextReference,
                 CareContextDisplay, CurrentStep, Status, CreatedAtUtc, UpdatedAtUtc)
            VALUES
                (@TransactionId, @AbhaAddress, @HipId, @LinkRequestId, @PatientReference, @CareContextReference,
                 @CareContextDisplay, @CurrentStep, @Status, @CreatedAtUtc, @UpdatedAtUtc);
            SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@TransactionId", DbType.String, entity.TransactionId);
        AddParameter(command, "@AbhaAddress", DbType.String, entity.AbhaAddress);
        AddParameter(command, "@HipId", DbType.String, entity.HipId);
        AddParameter(command, "@PatientReference", DbType.String, entity.PatientReference);
        AddParameter(command, "@CareContextReference", DbType.String, entity.CareContextReference);
        AddParameter(command, "@CareContextDisplay", DbType.String, entity.CareContextDisplay);
        AddParameter(command, "@CurrentStep", DbType.Int32, (int)entity.CurrentStep);
        AddParameter(command, "@Status", DbType.Int32, (int)entity.Status);
        AddParameter(command, "@CreatedAtUtc", DbType.DateTime2, entity.CreatedAtUtc);
        AddParameter(command, "@UpdatedAtUtc", DbType.DateTime2, entity.UpdatedAtUtc);
        AddParameter(command, "@LinkRequestId", DbType.String, entity.LinkRequestId);

        connection.Open();
        var result = await ExecuteScalarAsync(command);
        return Convert.ToInt64(result);
    }

    public async Task<bool> UpdateStepAsync(string transactionId, WorkflowStep step, WorkflowStatus status, string? errorMessage = null)
    {
        const string sql = @"
            UPDATE WorkflowTransactions
            SET CurrentStep = @CurrentStep, Status = @Status,
                ErrorMessage = @ErrorMessage, UpdatedAtUtc = @UpdatedAtUtc
            WHERE TransactionId = @TransactionId";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@CurrentStep", DbType.Int32, (int)step);
        AddParameter(command, "@Status", DbType.Int32, (int)status);
        AddParameter(command, "@ErrorMessage", DbType.String, (object?)errorMessage ?? DBNull.Value);
        AddParameter(command, "@UpdatedAtUtc", DbType.DateTime2, DateTime.UtcNow);
        AddParameter(command, "@TransactionId", DbType.String, transactionId);

        connection.Open();
        return await ExecuteNonQueryAsync(command) > 0;
    }

    public Task<bool> SetLinkTokenAsync(string transactionId, string linkToken)
        => UpdateFieldAsync(transactionId, "LinkToken", linkToken);

    public Task<bool> SetLinkRequestIdAsync(string transactionId, string linkRequestId)
        => UpdateFieldAsync(transactionId, "LinkRequestId", linkRequestId);

    public Task<bool> SetCareContextRequestIdAsync(string transactionId, string careContextRequestId)
        => UpdateFieldAsync(transactionId, "CareContextRequestId", careContextRequestId);

    public Task<bool> SetNotifyRequestIdAsync(string transactionId, string notifyRequestId)
        => UpdateFieldAsync(transactionId, "NotifyRequestId", notifyRequestId);

    public Task<bool> SetSmsRequestIdAsync(string transactionId, string smsRequestId)
        => UpdateFieldAsync(transactionId, "SmsRequestId", smsRequestId);

    public Task<bool> SetRequestPayloadCareContextAsync(string transactionId, string requestPayloadCareContext)
        => UpdateFieldAsync(transactionId, "RequestPayloadCareContext", requestPayloadCareContext);

    // New method added as part of the code change
    /// <summary>
    /// Gets the most recent workflow transaction created within the last 120 seconds.
    /// Useful for callbacks where ABHA address is not available.
    /// </summary>
    public async Task<WorkflowTransactionEntity?> GetLatestTransactionWithinSecondsAsync(int seconds = 540)
    {
        const string sql = @"
            SELECT TOP 1 Id, TransactionId, AbhaAddress, HipId, PatientReference, CareContextReference,
                   CareContextDisplay, CurrentStep, Status, LinkToken, LinkRequestId,
                   CareContextRequestId, NotifyRequestId, SmsRequestId, ErrorMessage,
                   CreatedAtUtc, UpdatedAtUtc, RequestPayloadCareContext
            FROM WorkflowTransactions
            WHERE CreatedAtUtc >= DATEADD(SECOND, -@Seconds, GETUTCDATE())
            ORDER BY CreatedAtUtc DESC";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@Seconds", DbType.Int32, seconds);

        connection.Open();
        using var reader = await ExecuteReaderAsync(command);

        if (reader.Read())
            return MapToEntity(reader);

        return null;
    }

    private async Task<bool> UpdateFieldAsync(string transactionId, string fieldName, string value)
    {
        // Field name is internal and never from user input — safe for string interpolation.
        string sql = $@"
            UPDATE WorkflowTransactions
            SET {fieldName} = @Value, UpdatedAtUtc = @UpdatedAtUtc
            WHERE TransactionId = @TransactionId";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@Value", DbType.String, value);
        AddParameter(command, "@UpdatedAtUtc", DbType.DateTime2, DateTime.UtcNow);
        AddParameter(command, "@TransactionId", DbType.String, transactionId);

        connection.Open();
        return await ExecuteNonQueryAsync(command) > 0;
    }

    private static WorkflowTransactionEntity MapToEntity(IDataReader reader)
    {
        return new WorkflowTransactionEntity
        {
            Id = reader.GetInt64(reader.GetOrdinal("Id")),
            TransactionId = reader.GetString(reader.GetOrdinal("TransactionId")),
            AbhaAddress = reader.GetString(reader.GetOrdinal("AbhaAddress")),
            HipId = reader.GetString(reader.GetOrdinal("HipId")),
            PatientReference = reader.GetString(reader.GetOrdinal("PatientReference")),
            CareContextReference = reader.GetString(reader.GetOrdinal("CareContextReference")),
            CareContextDisplay = reader.GetString(reader.GetOrdinal("CareContextDisplay")),
            CurrentStep = (WorkflowStep)reader.GetInt32(reader.GetOrdinal("CurrentStep")),
            Status = (WorkflowStatus)reader.GetInt32(reader.GetOrdinal("Status")),
            LinkToken = reader.IsDBNull(reader.GetOrdinal("LinkToken")) ? null : reader.GetString(reader.GetOrdinal("LinkToken")),
            LinkRequestId = reader.IsDBNull(reader.GetOrdinal("LinkRequestId")) ? null : reader.GetString(reader.GetOrdinal("LinkRequestId")),
            CareContextRequestId = reader.IsDBNull(reader.GetOrdinal("CareContextRequestId")) ? null : reader.GetString(reader.GetOrdinal("CareContextRequestId")),
            NotifyRequestId = reader.IsDBNull(reader.GetOrdinal("NotifyRequestId")) ? null : reader.GetString(reader.GetOrdinal("NotifyRequestId")),
            SmsRequestId = reader.IsDBNull(reader.GetOrdinal("SmsRequestId")) ? null : reader.GetString(reader.GetOrdinal("SmsRequestId")),
            ErrorMessage = reader.IsDBNull(reader.GetOrdinal("ErrorMessage")) ? null : reader.GetString(reader.GetOrdinal("ErrorMessage")),
            CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
            UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc")),
            RequestPayloadCareContext = reader.IsDBNull(reader.GetOrdinal("RequestPayloadCareContext")) ? null : reader.GetString(reader.GetOrdinal("RequestPayloadCareContext"))
        };
    }

    private static void AddParameter(IDbCommand command, string name, DbType dbType, object value)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.DbType = dbType;
        parameter.Value = value ?? DBNull.Value;
        command.Parameters.Add(parameter);
    }

    private static async Task<IDataReader> ExecuteReaderAsync(IDbCommand command)
    {
        if (command is Microsoft.Data.SqlClient.SqlCommand sqlCommand)
            return await sqlCommand.ExecuteReaderAsync();
        return command.ExecuteReader();
    }

    private static async Task<object?> ExecuteScalarAsync(IDbCommand command)
    {
        if (command is Microsoft.Data.SqlClient.SqlCommand sqlCommand)
            return await sqlCommand.ExecuteScalarAsync();
        return command.ExecuteScalar();
    }

    private static async Task<int> ExecuteNonQueryAsync(IDbCommand command)
    {
        if (command is Microsoft.Data.SqlClient.SqlCommand sqlCommand)
            return await sqlCommand.ExecuteNonQueryAsync();
        return command.ExecuteNonQuery();
    }
}
