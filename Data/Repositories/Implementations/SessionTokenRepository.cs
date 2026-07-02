using System.Data;
using WEBABDMM2API.Data.Interfaces;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Implementations;

/// <summary>
/// ADO.NET implementation for session token persistence.
/// All queries use parameterized commands (OWASP A03:2021).
/// </summary>
public sealed class SessionTokenRepository : ISessionTokenRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<SessionTokenRepository> _logger;

    public SessionTokenRepository(IDbConnectionFactory connectionFactory, ILogger<SessionTokenRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<SessionTokenEntity?> GetLatestActiveTokenAsync()
    {
        const string sql = @"
            SELECT TOP 1 Id, AccessToken, RefreshToken, TokenType,
                   ExpiresIn, RefreshExpiresIn,
                   AccessTokenExpiresAtUtc, RefreshTokenExpiresAtUtc,
                   CreatedAtUtc, IsActive
            FROM SessionTokens
            WHERE IsActive = 1
            ORDER BY CreatedAtUtc DESC";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        connection.Open();
        using var reader = await ExecuteReaderAsync(command);

        if (reader.Read())
        {
            return MapToEntity(reader);
        }

        return null;
    }

    public async Task<long> InsertTokenAsync(SessionTokenEntity entity)
    {
        const string sql = @"
            INSERT INTO SessionTokens
                (AccessToken, RefreshToken, TokenType, ExpiresIn, RefreshExpiresIn,
                 AccessTokenExpiresAtUtc, RefreshTokenExpiresAtUtc, CreatedAtUtc, IsActive)
            VALUES
                (@AccessToken, @RefreshToken, @TokenType, @ExpiresIn, @RefreshExpiresIn,
                 @AccessTokenExpiresAtUtc, @RefreshTokenExpiresAtUtc, @CreatedAtUtc, @IsActive);
            SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        AddParameter(command, "@AccessToken", DbType.String, entity.AccessToken);
        AddParameter(command, "@RefreshToken", DbType.String, entity.RefreshToken);
        AddParameter(command, "@TokenType", DbType.String, entity.TokenType);
        AddParameter(command, "@ExpiresIn", DbType.Int32, entity.ExpiresIn);
        AddParameter(command, "@RefreshExpiresIn", DbType.Int32, entity.RefreshExpiresIn);
        AddParameter(command, "@AccessTokenExpiresAtUtc", DbType.DateTime2, entity.AccessTokenExpiresAtUtc);
        AddParameter(command, "@RefreshTokenExpiresAtUtc", DbType.DateTime2, entity.RefreshTokenExpiresAtUtc);
        AddParameter(command, "@CreatedAtUtc", DbType.DateTime2, entity.CreatedAtUtc);
        AddParameter(command, "@IsActive", DbType.Boolean, entity.IsActive);

        connection.Open();
        var result = await ExecuteScalarAsync(command);
        return Convert.ToInt64(result);
    }

    public async Task<bool> DeactivateAllTokensAsync()
    {
        const string sql = "UPDATE SessionTokens SET IsActive = 0 WHERE IsActive = 1";

        using var connection = _connectionFactory.CreateConnection();
        using var command = connection.CreateCommand();
        command.CommandText = sql;

        connection.Open();
        return await ExecuteNonQueryAsync(command) > 0;
    }

    private static SessionTokenEntity MapToEntity(IDataReader reader)
    {
        return new SessionTokenEntity
        {
            Id = reader.GetInt64(reader.GetOrdinal("Id")),
            AccessToken = reader.GetString(reader.GetOrdinal("AccessToken")),
            RefreshToken = reader.GetString(reader.GetOrdinal("RefreshToken")),
            TokenType = reader.GetString(reader.GetOrdinal("TokenType")),
            ExpiresIn = reader.GetInt32(reader.GetOrdinal("ExpiresIn")),
            RefreshExpiresIn = reader.GetInt32(reader.GetOrdinal("RefreshExpiresIn")),
            AccessTokenExpiresAtUtc = reader.GetDateTime(reader.GetOrdinal("AccessTokenExpiresAtUtc")),
            RefreshTokenExpiresAtUtc = reader.GetDateTime(reader.GetOrdinal("RefreshTokenExpiresAtUtc")),
            CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
            IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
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
