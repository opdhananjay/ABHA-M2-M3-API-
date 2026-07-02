using System.Data;
using WEBABDMM2API.Data.Interfaces;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Implementations;

/// <summary>
/// ADO.NET implementation for Keycloak certificate persistence.
/// Stores the full JWKS keys payload as JSON for flexible retrieval.
/// All queries use parameterized commands (OWASP A03:2021).
/// </summary>
public sealed class KeycloakCertificateRepository : IKeycloakCertificateRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<KeycloakCertificateRepository> _logger;

    public KeycloakCertificateRepository(IDbConnectionFactory connectionFactory, ILogger<KeycloakCertificateRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<KeycloakCertificateEntity?> GetLatestActiveAsync()
    {
        const string sql = @"
            SELECT TOP 1 Id, KeysJson, CreatedAtUtc, IsActive
            FROM KeycloakCertificates
            WHERE IsActive = 1
            ORDER BY CreatedAtUtc DESC";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        connection.Open();
        using var reader = await ExecuteReaderAsync(command);

        if (reader.Read())
        {
            return new KeycloakCertificateEntity
            {
                Id = reader.GetInt64(reader.GetOrdinal("Id")),
                KeysJson = reader.GetString(reader.GetOrdinal("KeysJson")),
                CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
            };
        }

        return null;
    }

    public async Task<long> InsertAsync(KeycloakCertificateEntity entity)
    {
        const string sql = @"
            INSERT INTO KeycloakCertificates (KeysJson, CreatedAtUtc, IsActive)
            VALUES (@KeysJson, @CreatedAtUtc, @IsActive);
            SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@KeysJson", DbType.String, entity.KeysJson);
        AddParameter(command, "@CreatedAtUtc", DbType.DateTime2, entity.CreatedAtUtc);
        AddParameter(command, "@IsActive", DbType.Boolean, entity.IsActive);

        connection.Open();
        var result = await ExecuteScalarAsync(command);
        return Convert.ToInt64(result);
    }

    public async Task<bool> DeactivateAllAsync()
    {
        const string sql = "UPDATE KeycloakCertificates SET IsActive = 0 WHERE IsActive = 1";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        connection.Open();
        return await ExecuteNonQueryAsync(command) > 0;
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
