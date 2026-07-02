using System.Data;
using WEBABDMM2API.Data.Interfaces;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Models.Entities;
using WEBABDMM2API.Models.Enums;

namespace WEBABDMM2API.Data.Repositories.Implementations;

public sealed class UserInitiatedTransactionRepository : IUserInitiatedTransactionRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<UserInitiatedTransactionRepository> _logger;

    public UserInitiatedTransactionRepository(IDbConnectionFactory connectionFactory, ILogger<UserInitiatedTransactionRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<UserInitiatedTransactionEntity?> GetByTransactionIdAsync(string transactionId)
    {
        const string sql = @"
            SELECT Id, TransactionId, RequestId, AbhaAddress, HipId, PatientId, PatientName,
                   Gender, YearOfBirth, MobileNumber, AbhaNumber, CurrentStep, Status,
                   DiscoveredCareContextsJson, LinkReferenceNumber, AuthenticationType,
                   LinkRequestId, ErrorMessage, RequestPayload, ResponsePayload,
                   CreatedAtUtc, UpdatedAtUtc, DiscoveryCompletedAtUtc, LinkCompletedAtUtc
            FROM UserInitiatedTransactions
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

    public async Task<UserInitiatedTransactionEntity?> GetByRequestIdAsync(string requestId)
    {
        const string sql = @"
            SELECT Id, TransactionId, RequestId, AbhaAddress, HipId, PatientId, PatientName,
                   Gender, YearOfBirth, MobileNumber, AbhaNumber, CurrentStep, Status,
                   DiscoveredCareContextsJson, LinkReferenceNumber, AuthenticationType,
                   LinkRequestId, ErrorMessage, RequestPayload, ResponsePayload,
                   CreatedAtUtc, UpdatedAtUtc, DiscoveryCompletedAtUtc, LinkCompletedAtUtc
            FROM UserInitiatedTransactions
            WHERE RequestId = @RequestId";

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

    public async Task<UserInitiatedTransactionEntity?> GetLatestByAbhaAddressAsync(string abhaAddress)
    {
        const string sql = @"
            SELECT TOP 1 Id, TransactionId, RequestId, AbhaAddress, HipId, PatientId, PatientName,
                   Gender, YearOfBirth, MobileNumber, AbhaNumber, CurrentStep, Status,
                   DiscoveredCareContextsJson, LinkReferenceNumber, AuthenticationType,
                   LinkRequestId, ErrorMessage, RequestPayload, ResponsePayload,
                   CreatedAtUtc, UpdatedAtUtc, DiscoveryCompletedAtUtc, LinkCompletedAtUtc
            FROM UserInitiatedTransactions
            WHERE AbhaAddress = @AbhaAddress
            ORDER BY CreatedAtUtc DESC";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        AddParameter(command, "@AbhaAddress", DbType.String, abhaAddress);

        connection.Open();
        using var reader = await ExecuteReaderAsync(command);

        if (reader.Read())
            return MapToEntity(reader);

        return null;
    }

    public async Task<long> InsertTransactionAsync(UserInitiatedTransactionEntity entity)
    {
        const string sql = @"
            INSERT INTO UserInitiatedTransactions 
                (TransactionId, RequestId, AbhaAddress, HipId, PatientId, PatientName,
                 Gender, YearOfBirth, MobileNumber, AbhaNumber, CurrentStep, Status,
                 DiscoveredCareContextsJson, LinkReferenceNumber, AuthenticationType,
                 LinkRequestId, ErrorMessage, RequestPayload, ResponsePayload,
                 CreatedAtUtc, UpdatedAtUtc)
            VALUES 
                (@TransactionId, @RequestId, @AbhaAddress, @HipId, @PatientId, @PatientName,
                 @Gender, @YearOfBirth, @MobileNumber, @AbhaNumber, @CurrentStep, @Status,
                 @DiscoveredCareContextsJson, @LinkReferenceNumber, @AuthenticationType,
                 @LinkRequestId, @ErrorMessage, @RequestPayload, @ResponsePayload,
                 @CreatedAtUtc, @UpdatedAtUtc);
            SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@TransactionId", DbType.String, entity.TransactionId);
        AddParameter(command, "@RequestId", DbType.String, entity.RequestId);
        AddParameter(command, "@AbhaAddress", DbType.String, entity.AbhaAddress);
        AddParameter(command, "@HipId", DbType.String, entity.HipId);
        AddParameter(command, "@PatientId", DbType.String, entity.PatientId ?? (object)DBNull.Value);
        AddParameter(command, "@PatientName", DbType.String, entity.PatientName ?? (object)DBNull.Value);
        AddParameter(command, "@Gender", DbType.String, entity.Gender ?? (object)DBNull.Value);
        AddParameter(command, "@YearOfBirth", DbType.Int32, entity.YearOfBirth ?? (object)DBNull.Value);
        AddParameter(command, "@MobileNumber", DbType.String, entity.MobileNumber ?? (object)DBNull.Value);
        AddParameter(command, "@AbhaNumber", DbType.String, entity.AbhaNumber ?? (object)DBNull.Value);
        AddParameter(command, "@CurrentStep", DbType.Int32, (int)entity.CurrentStep);
        AddParameter(command, "@Status", DbType.Int32, (int)entity.Status);
        AddParameter(command, "@DiscoveredCareContextsJson", DbType.String, entity.DiscoveredCareContextsJson ?? (object)DBNull.Value);
        AddParameter(command, "@LinkReferenceNumber", DbType.String, entity.LinkReferenceNumber ?? (object)DBNull.Value);
        AddParameter(command, "@AuthenticationType", DbType.String, entity.AuthenticationType ?? (object)DBNull.Value);
        AddParameter(command, "@LinkRequestId", DbType.String, entity.LinkRequestId ?? (object)DBNull.Value);
        AddParameter(command, "@ErrorMessage", DbType.String, entity.ErrorMessage ?? (object)DBNull.Value);
        AddParameter(command, "@RequestPayload", DbType.String, entity.RequestPayload ?? (object)DBNull.Value);
        AddParameter(command, "@ResponsePayload", DbType.String, entity.ResponsePayload ?? (object)DBNull.Value);
        AddParameter(command, "@CreatedAtUtc", DbType.DateTime, entity.CreatedAtUtc);
        AddParameter(command, "@UpdatedAtUtc", DbType.DateTime, entity.UpdatedAtUtc);

        connection.Open();
        var result = await ExecuteScalarAsync(command);
        return Convert.ToInt64(result);
    }

    public async Task<bool> UpdateStepAsync(string transactionId, UserInitiatedStep step, UserInitiatedStatus status, string? errorMessage = null)
    {
        const string sql = @"
            UPDATE UserInitiatedTransactions
            SET CurrentStep = @CurrentStep, Status = @Status, ErrorMessage = @ErrorMessage, UpdatedAtUtc = @UpdatedAtUtc
            WHERE TransactionId = @TransactionId";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@TransactionId", DbType.String, transactionId);
        AddParameter(command, "@CurrentStep", DbType.Int32, (int)step);
        AddParameter(command, "@Status", DbType.Int32, (int)status);
        AddParameter(command, "@ErrorMessage", DbType.String, errorMessage ?? (object)DBNull.Value);
        AddParameter(command, "@UpdatedAtUtc", DbType.DateTime, DateTime.UtcNow);

        connection.Open();
        return await ExecuteNonQueryAsync(command) > 0;
    }

    public async Task<bool> UpdatePatientDetailsAsync(string transactionId, string? patientId, string? patientName, string? gender, int? yearOfBirth, string? mobileNumber, string? abhaNumber)
    {
        const string sql = @"
            UPDATE UserInitiatedTransactions
            SET PatientId = @PatientId, PatientName = @PatientName, Gender = @Gender,
                YearOfBirth = @YearOfBirth, MobileNumber = @MobileNumber, AbhaNumber = @AbhaNumber,
                UpdatedAtUtc = @UpdatedAtUtc
            WHERE TransactionId = @TransactionId";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@TransactionId", DbType.String, transactionId);
        AddParameter(command, "@PatientId", DbType.String, patientId ?? (object)DBNull.Value);
        AddParameter(command, "@PatientName", DbType.String, patientName ?? (object)DBNull.Value);
        AddParameter(command, "@Gender", DbType.String, gender ?? (object)DBNull.Value);
        AddParameter(command, "@YearOfBirth", DbType.Int32, yearOfBirth ?? (object)DBNull.Value);
        AddParameter(command, "@MobileNumber", DbType.String, mobileNumber ?? (object)DBNull.Value);
        AddParameter(command, "@AbhaNumber", DbType.String, abhaNumber ?? (object)DBNull.Value);
        AddParameter(command, "@UpdatedAtUtc", DbType.DateTime, DateTime.UtcNow);

        connection.Open();
        return await ExecuteNonQueryAsync(command) > 0;
    }

    public async Task<bool> SetDiscoveredCareContextsAsync(string transactionId, string careContextsJson)
    {
        const string sql = @"
            UPDATE UserInitiatedTransactions
            SET DiscoveredCareContextsJson = @DiscoveredCareContextsJson, UpdatedAtUtc = @UpdatedAtUtc
            WHERE TransactionId = @TransactionId";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@TransactionId", DbType.String, transactionId);
        AddParameter(command, "@DiscoveredCareContextsJson", DbType.String, careContextsJson);
        AddParameter(command, "@UpdatedAtUtc", DbType.DateTime, DateTime.UtcNow);

        connection.Open();
        return await ExecuteNonQueryAsync(command) > 0;
    }

    public async Task<bool> SetLinkReferenceAsync(string transactionId, string linkReferenceNumber, string authenticationType)
    {
        const string sql = @"
            UPDATE UserInitiatedTransactions
            SET LinkReferenceNumber = @LinkReferenceNumber, AuthenticationType = @AuthenticationType, UpdatedAtUtc = @UpdatedAtUtc
            WHERE TransactionId = @TransactionId";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@TransactionId", DbType.String, transactionId);
        AddParameter(command, "@LinkReferenceNumber", DbType.String, linkReferenceNumber);
        AddParameter(command, "@AuthenticationType", DbType.String, authenticationType);
        AddParameter(command, "@UpdatedAtUtc", DbType.DateTime, DateTime.UtcNow);

        connection.Open();
        return await ExecuteNonQueryAsync(command) > 0;
    }

    public async Task<bool> SetLinkRequestIdAsync(string transactionId, string linkRequestId)
    {
        const string sql = @"
            UPDATE UserInitiatedTransactions
            SET LinkRequestId = @LinkRequestId, UpdatedAtUtc = @UpdatedAtUtc
            WHERE TransactionId = @TransactionId";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@TransactionId", DbType.String, transactionId);
        AddParameter(command, "@LinkRequestId", DbType.String, linkRequestId);
        AddParameter(command, "@UpdatedAtUtc", DbType.DateTime, DateTime.UtcNow);

        connection.Open();
        return await ExecuteNonQueryAsync(command) > 0;
    }

    public async Task<bool> MarkDiscoveryCompletedAsync(string transactionId)
    {
        const string sql = @"
            UPDATE UserInitiatedTransactions
            SET CurrentStep = @CurrentStep, DiscoveryCompletedAtUtc = @DiscoveryCompletedAtUtc, UpdatedAtUtc = @UpdatedAtUtc
            WHERE TransactionId = @TransactionId";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@TransactionId", DbType.String, transactionId);
        AddParameter(command, "@CurrentStep", DbType.Int32, (int)UserInitiatedStep.DiscoveryCompleted);
        AddParameter(command, "@DiscoveryCompletedAtUtc", DbType.DateTime, DateTime.UtcNow);
        AddParameter(command, "@UpdatedAtUtc", DbType.DateTime, DateTime.UtcNow);

        connection.Open();
        return await ExecuteNonQueryAsync(command) > 0;
    }

    public async Task<bool> MarkLinkCompletedAsync(string transactionId)
    {
        const string sql = @"
            UPDATE UserInitiatedTransactions
            SET CurrentStep = @CurrentStep, Status = @Status, LinkCompletedAtUtc = @LinkCompletedAtUtc, UpdatedAtUtc = @UpdatedAtUtc
            WHERE TransactionId = @TransactionId";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@TransactionId", DbType.String, transactionId);
        AddParameter(command, "@CurrentStep", DbType.Int32, (int)UserInitiatedStep.LinkCompleted);
        AddParameter(command, "@Status", DbType.Int32, (int)UserInitiatedStatus.Completed);
        AddParameter(command, "@LinkCompletedAtUtc", DbType.DateTime, DateTime.UtcNow);
        AddParameter(command, "@UpdatedAtUtc", DbType.DateTime, DateTime.UtcNow);

        connection.Open();
        return await ExecuteNonQueryAsync(command) > 0;
    }

    public async Task<UserInitiatedTransactionEntity?> GetLatestTransactionWithinSecondsAsync(int seconds = 360)
    {
        const string sql = @"
            SELECT TOP 1 Id, TransactionId, RequestId, AbhaAddress, HipId, PatientId, PatientName,
                   Gender, YearOfBirth, MobileNumber, AbhaNumber, CurrentStep, Status,
                   DiscoveredCareContextsJson, LinkReferenceNumber, AuthenticationType,
                   LinkRequestId, ErrorMessage, RequestPayload, ResponsePayload,
                   CreatedAtUtc, UpdatedAtUtc, DiscoveryCompletedAtUtc, LinkCompletedAtUtc
            FROM UserInitiatedTransactions
            WHERE CreatedAtUtc >= DATEADD(SECOND, -@Seconds, SYSUTCDATETIME())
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

    public async Task<bool> SetRequestPayloadAsync(string transactionId, string requestPayload)
    {
        const string sql = @"
            UPDATE UserInitiatedTransactions
            SET RequestPayload = @RequestPayload, UpdatedAtUtc = @UpdatedAtUtc
            WHERE TransactionId = @TransactionId";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@TransactionId", DbType.String, transactionId);
        AddParameter(command, "@RequestPayload", DbType.String, requestPayload);
        AddParameter(command, "@UpdatedAtUtc", DbType.DateTime, DateTime.UtcNow);

        connection.Open();
        return await ExecuteNonQueryAsync(command) > 0;
    }

    public async Task<bool> SetResponsePayloadAsync(string transactionId, string responsePayload)
    {
        const string sql = @"
            UPDATE UserInitiatedTransactions
            SET ResponsePayload = @ResponsePayload, UpdatedAtUtc = @UpdatedAtUtc
            WHERE TransactionId = @TransactionId";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@TransactionId", DbType.String, transactionId);
        AddParameter(command, "@ResponsePayload", DbType.String, responsePayload);
        AddParameter(command, "@UpdatedAtUtc", DbType.DateTime, DateTime.UtcNow);

        connection.Open();
        return await ExecuteNonQueryAsync(command) > 0;
    }

    private static UserInitiatedTransactionEntity MapToEntity(IDataReader reader)
    {
        return new UserInitiatedTransactionEntity
        {
            Id = reader.GetInt64(reader.GetOrdinal("Id")),
            TransactionId = reader.GetString(reader.GetOrdinal("TransactionId")),
            RequestId = reader.GetString(reader.GetOrdinal("RequestId")),
            AbhaAddress = reader.GetString(reader.GetOrdinal("AbhaAddress")),
            HipId = reader.GetString(reader.GetOrdinal("HipId")),
            PatientId = reader.IsDBNull(reader.GetOrdinal("PatientId")) ? null : reader.GetString(reader.GetOrdinal("PatientId")),
            PatientName = reader.IsDBNull(reader.GetOrdinal("PatientName")) ? null : reader.GetString(reader.GetOrdinal("PatientName")),
            Gender = reader.IsDBNull(reader.GetOrdinal("Gender")) ? null : reader.GetString(reader.GetOrdinal("Gender")),
            YearOfBirth = reader.IsDBNull(reader.GetOrdinal("YearOfBirth")) ? null : reader.GetInt32(reader.GetOrdinal("YearOfBirth")),
            MobileNumber = reader.IsDBNull(reader.GetOrdinal("MobileNumber")) ? null : reader.GetString(reader.GetOrdinal("MobileNumber")),
            AbhaNumber = reader.IsDBNull(reader.GetOrdinal("AbhaNumber")) ? null : reader.GetString(reader.GetOrdinal("AbhaNumber")),
            CurrentStep = (UserInitiatedStep)reader.GetInt32(reader.GetOrdinal("CurrentStep")),
            Status = (UserInitiatedStatus)reader.GetInt32(reader.GetOrdinal("Status")),
            DiscoveredCareContextsJson = reader.IsDBNull(reader.GetOrdinal("DiscoveredCareContextsJson")) ? null : reader.GetString(reader.GetOrdinal("DiscoveredCareContextsJson")),
            LinkReferenceNumber = reader.IsDBNull(reader.GetOrdinal("LinkReferenceNumber")) ? null : reader.GetString(reader.GetOrdinal("LinkReferenceNumber")),
            AuthenticationType = reader.IsDBNull(reader.GetOrdinal("AuthenticationType")) ? null : reader.GetString(reader.GetOrdinal("AuthenticationType")),
            LinkRequestId = reader.IsDBNull(reader.GetOrdinal("LinkRequestId")) ? null : reader.GetString(reader.GetOrdinal("LinkRequestId")),
            ErrorMessage = reader.IsDBNull(reader.GetOrdinal("ErrorMessage")) ? null : reader.GetString(reader.GetOrdinal("ErrorMessage")),
            RequestPayload = reader.IsDBNull(reader.GetOrdinal("RequestPayload")) ? null : reader.GetString(reader.GetOrdinal("RequestPayload")),
            ResponsePayload = reader.IsDBNull(reader.GetOrdinal("ResponsePayload")) ? null : reader.GetString(reader.GetOrdinal("ResponsePayload")),
            CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
            UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc")),
            DiscoveryCompletedAtUtc = reader.IsDBNull(reader.GetOrdinal("DiscoveryCompletedAtUtc")) ? null : reader.GetDateTime(reader.GetOrdinal("DiscoveryCompletedAtUtc")),
            LinkCompletedAtUtc = reader.IsDBNull(reader.GetOrdinal("LinkCompletedAtUtc")) ? null : reader.GetDateTime(reader.GetOrdinal("LinkCompletedAtUtc"))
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