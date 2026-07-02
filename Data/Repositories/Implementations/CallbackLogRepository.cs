using System.Data;
using WEBABDMM2API.Data.Interfaces;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Implementations;

/// <summary>
/// ADO.NET implementation of callback log repository for audit trail.
/// </summary>
public sealed class CallbackLogRepository : ICallbackLogRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<CallbackLogRepository> _logger;

    public CallbackLogRepository(IDbConnectionFactory connectionFactory, ILogger<CallbackLogRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<long> InsertCallbackLogAsync(CallbackLogEntity entity)
    {
        const string sql = @"
            INSERT INTO CallbackLogs (RequestId, CallbackType, RequestBody, TransactionId, AbhaAddress, ReceivedAtUtc)
            VALUES (@RequestId, @CallbackType, @RequestBody, @TransactionId, @AbhaAddress, @ReceivedAtUtc);
            SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@RequestId", DbType.String, entity.RequestId);
        AddParameter(command, "@CallbackType", DbType.String, entity.CallbackType);
        AddParameter(command, "@RequestBody", DbType.String, entity.RequestBody);
        AddParameter(command, "@TransactionId", DbType.String, (object?)entity.TransactionId ?? DBNull.Value);
        AddParameter(command, "@AbhaAddress", DbType.String, (object?)entity.AbhaAddress ?? DBNull.Value);
        AddParameter(command, "@ReceivedAtUtc", DbType.DateTime2, entity.ReceivedAtUtc);

        connection.Open();
        var result = await ExecuteScalarAsync(command);
        return Convert.ToInt64(result);
    }

    public async Task<List<CallbackLogEntity>> GetByTransactionIdAsync(string transactionId)
    {
        const string sql = @"
            SELECT Id, RequestId, CallbackType, RequestBody, TransactionId, AbhaAddress, ReceivedAtUtc
            FROM CallbackLogs
            WHERE TransactionId = @TransactionId
            ORDER BY ReceivedAtUtc DESC";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;  
        AddParameter(command, "@TransactionId", DbType.String, transactionId);

        connection.Open();
        using var reader = await ExecuteReaderAsync(command);

        var results = new List<CallbackLogEntity>();
        while (reader.Read())
        {
            results.Add(MapToEntity(reader));
        }

        return results;
    }

    public async Task<CallbackLogEntity?> GetByRequestIdAsync(string requestId)
    {
        const string sql = @"
            SELECT TOP 1 Id, RequestId, CallbackType, RequestBody, TransactionId, AbhaAddress, ReceivedAtUtc
            FROM CallbackLogs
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

    private static CallbackLogEntity MapToEntity(IDataReader reader)
    {
        return new CallbackLogEntity
        {
            Id = reader.GetInt64(reader.GetOrdinal("Id")),
            RequestId = reader.GetString(reader.GetOrdinal("RequestId")),
            CallbackType = reader.GetString(reader.GetOrdinal("CallbackType")),
            RequestBody = reader.GetString(reader.GetOrdinal("RequestBody")),
            TransactionId = reader.IsDBNull(reader.GetOrdinal("TransactionId")) ? null : reader.GetString(reader.GetOrdinal("TransactionId")),
            AbhaAddress = reader.IsDBNull(reader.GetOrdinal("AbhaAddress")) ? null : reader.GetString(reader.GetOrdinal("AbhaAddress")),
            ReceivedAtUtc = reader.GetDateTime(reader.GetOrdinal("ReceivedAtUtc"))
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
}
