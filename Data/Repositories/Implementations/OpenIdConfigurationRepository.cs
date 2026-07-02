using System.Data;
using WEBABDMM2API.Data.Interfaces;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Implementations;

/// <summary>
/// ADO.NET implementation for OpenID configuration persistence.
/// All queries use parameterized commands (OWASP A03:2021).
/// </summary>
public sealed class OpenIdConfigurationRepository : IOpenIdConfigurationRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<OpenIdConfigurationRepository> _logger;

    public OpenIdConfigurationRepository(IDbConnectionFactory connectionFactory, ILogger<OpenIdConfigurationRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<OpenIdConfigurationEntity?> GetLatestActiveAsync()
    {
        const string sql = @"
            SELECT TOP 1 Id, JwksUri, CreatedAtUtc, IsActive
            FROM OpenIdConfigurations
            WHERE IsActive = 1
            ORDER BY CreatedAtUtc DESC";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        connection.Open();
        using var reader = await ExecuteReaderAsync(command);

        if (reader.Read())
        {
            return new OpenIdConfigurationEntity
            {
                Id = reader.GetInt64(reader.GetOrdinal("Id")),
                JwksUri = reader.GetString(reader.GetOrdinal("JwksUri")),
                CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
            };
        }

        return null;
    }

    public async Task<long> InsertAsync(OpenIdConfigurationEntity entity)
    {
        const string sql = @"
            INSERT INTO OpenIdConfigurations (JwksUri, CreatedAtUtc, IsActive)
            VALUES (@JwksUri, @CreatedAtUtc, @IsActive);
            SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@JwksUri", DbType.String, entity.JwksUri);
        AddParameter(command, "@CreatedAtUtc", DbType.DateTime2, entity.CreatedAtUtc);
        AddParameter(command, "@IsActive", DbType.Boolean, entity.IsActive);

        connection.Open();
        var result = await ExecuteScalarAsync(command);
        return Convert.ToInt64(result);
    }

    public async Task<bool> DeactivateAllAsync()
    {
        const string sql = "UPDATE OpenIdConfigurations SET IsActive = 0 WHERE IsActive = 1";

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
