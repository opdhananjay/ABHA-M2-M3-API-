using Microsoft.Data.SqlClient;
using System.Data;
using WEBABDMM2API.Data.Interfaces;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Implementations;

/// <summary>
/// Repository implementation for LinkedCareContexts table.
/// Stores ONE ROW per ABDM link callback with patients/care contexts as JSON arrays.
/// Uses raw ADO.NET with parameterized queries (OWASP A03:2021 compliance).
/// </summary>
public sealed class LinkedCareContextRepository : ILinkedCareContextRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<LinkedCareContextRepository> _logger;

    public LinkedCareContextRepository(
        IDbConnectionFactory connectionFactory,
        ILogger<LinkedCareContextRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    /// <summary>
    /// Inserts a new linked care context record.
    /// Called after successful care context linking callback.
    /// </summary>
    public async Task InsertAsync(LinkedCareContextEntity entity)
    {
        const string query = @"
            INSERT INTO LinkedCareContexts (
                AbhaAddress,
                AbhaNumber,
                HipId,
                PatientsJson,
                PatientCount,
                CareContextCount,
                LinkRequestId,
                LinkReferenceNumber,
                IsLinked,
                LinkedAtUtc,
                CreatedAtUtc,
                RawPayload
            )
            VALUES (
                @AbhaAddress,
                @AbhaNumber,
                @HipId,
                @PatientsJson,
                @PatientCount,
                @CareContextCount,
                @LinkRequestId,
                @LinkReferenceNumber,
                @IsLinked,
                @LinkedAtUtc,
                @CreatedAtUtc,
                @RawPayload
            )";

        try
        {
            using var connection = _connectionFactory.CreateConnection();
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = query;
            command.CommandTimeout = 30;

            AddParameter(command, "@AbhaAddress", DbType.String, entity.AbhaAddress);
            AddParameter(command, "@AbhaNumber", DbType.String, entity.AbhaNumber ?? (object)DBNull.Value);
            AddParameter(command, "@HipId", DbType.String, entity.HipId);
            AddParameter(command, "@PatientsJson", DbType.String, entity.PatientsJson ?? (object)DBNull.Value);
            AddParameter(command, "@PatientCount", DbType.Int32, entity.PatientCount);
            AddParameter(command, "@CareContextCount", DbType.Int32, entity.CareContextCount);
            AddParameter(command, "@LinkRequestId", DbType.String, entity.LinkRequestId ?? (object)DBNull.Value);
            AddParameter(command, "@LinkReferenceNumber", DbType.String, entity.LinkReferenceNumber ?? (object)DBNull.Value);
            AddParameter(command, "@IsLinked", DbType.Boolean, entity.IsLinked);
            AddParameter(command, "@LinkedAtUtc", DbType.DateTime2, entity.LinkedAtUtc);
            AddParameter(command, "@CreatedAtUtc", DbType.DateTime2, entity.CreatedAtUtc);
            AddParameter(command, "@RawPayload", DbType.String, entity.RawPayload ?? (object)DBNull.Value);

            await ExecuteNonQueryAsync(command);

            _logger.LogInformation(
                "Linked Care Context inserted | ABHA: {AbhaAddress} | PatientCount: {PatientCount} | CareContextCount: {CareContextCount}",
                entity.AbhaAddress,
                entity.PatientCount,
                entity.CareContextCount
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(
                "Error inserting Linked Care Context | ABHA: {AbhaAddress} | Error: {Error}",
                entity.AbhaAddress,
                ex.Message
            );
            throw;
        }
    }

    /// <summary>
    /// Retrieves all active linked care contexts for a given ABHA address.
    /// </summary>
    public async Task<List<LinkedCareContextEntity>> GetByAbhaAddressAsync(string abhaAddress)
    {
        const string query = @"
            SELECT 
                Id, AbhaAddress, AbhaNumber, HipId,
                PatientsJson, PatientCount, CareContextCount,
                LinkRequestId, LinkReferenceNumber,
                IsLinked, LinkedAtUtc, CreatedAtUtc, UpdatedAtUtc, RawPayload
            FROM LinkedCareContexts
            WHERE AbhaAddress = @AbhaAddress AND IsLinked = 1
            ORDER BY LinkedAtUtc DESC";

        try
        {
            using var connection = _connectionFactory.CreateConnection();
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = query;
            command.CommandTimeout = 30;
            AddParameter(command, "@AbhaAddress", DbType.String, abhaAddress);

            var linkedContexts = new List<LinkedCareContextEntity>();

            using var reader = await ExecuteReaderAsync(command);
            while (reader.Read())
            {
                linkedContexts.Add(MapReaderToEntity(reader));
            }

            _logger.LogInformation(
                "Retrieved {Count} linked care contexts for ABHA: {AbhaAddress}",
                linkedContexts.Count,
                abhaAddress
            );

            return linkedContexts;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                "Error retrieving Linked Care Contexts for ABHA: {AbhaAddress} | Error: {Error}",
                abhaAddress,
                ex.Message
            );
            throw;
        }
    }

    /// <summary>
    /// Retrieves a linked care context by LinkRequestId.
    /// </summary>
    public async Task<LinkedCareContextEntity?> GetByLinkRequestIdAsync(string linkRequestId)
    {
        const string query = @"
            SELECT 
                Id, AbhaAddress, AbhaNumber, HipId,
                PatientsJson, PatientCount, CareContextCount,
                LinkRequestId, LinkReferenceNumber,
                IsLinked, LinkedAtUtc, CreatedAtUtc, UpdatedAtUtc, RawPayload
            FROM LinkedCareContexts
            WHERE LinkRequestId = @LinkRequestId";

        try
        {
            using var connection = _connectionFactory.CreateConnection();
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = query;
            command.CommandTimeout = 30;
            AddParameter(command, "@LinkRequestId", DbType.String, linkRequestId);

            using var reader = await ExecuteReaderAsync(command);
            if (reader.Read())
            {
                return MapReaderToEntity(reader);
            }

            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                "Error retrieving Linked Care Context by LinkRequestId: {LinkRequestId} | Error: {Error}",
                linkRequestId,
                ex.Message
            );
            throw;
        }
    }

    /// <summary>
    /// Retrieves all linked care contexts for a specific HIP and ABHA address.
    /// </summary>
    public async Task<List<LinkedCareContextEntity>> GetByAbhaAndHipAsync(string abhaAddress, string hipId)
    {
        const string query = @"
            SELECT 
                Id, AbhaAddress, AbhaNumber, HipId,
                PatientsJson, PatientCount, CareContextCount,
                LinkRequestId, LinkReferenceNumber,
                IsLinked, LinkedAtUtc, CreatedAtUtc, UpdatedAtUtc, RawPayload
            FROM LinkedCareContexts
            WHERE AbhaAddress = @AbhaAddress AND HipId = @HipId AND IsLinked = 1
            ORDER BY LinkedAtUtc DESC";

        try
        {
            using var connection = _connectionFactory.CreateConnection();
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = query;
            command.CommandTimeout = 30;
            AddParameter(command, "@AbhaAddress", DbType.String, abhaAddress);
            AddParameter(command, "@HipId", DbType.String, hipId);

            var linkedContexts = new List<LinkedCareContextEntity>();

            using var reader = await ExecuteReaderAsync(command);
            while (reader.Read())
            {
                linkedContexts.Add(MapReaderToEntity(reader));
            }

            return linkedContexts;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                "Error retrieving Linked Care Contexts for ABHA: {AbhaAddress} and HIP: {HipId} | Error: {Error}",
                abhaAddress,
                hipId,
                ex.Message
            );
            throw;
        }
    }

    /// <summary>
    /// Updates the IsLinked status of a care context.
    /// </summary>
    public async Task UpdateIsLinkedAsync(long id, bool isLinked)
    {
        const string query = @"
            UPDATE LinkedCareContexts
            SET IsLinked = @IsLinked, UpdatedAtUtc = GETUTCDATE()
            WHERE Id = @Id";

        try
        {
            using var connection = _connectionFactory.CreateConnection();
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = query;
            command.CommandTimeout = 30;
            AddParameter(command, "@Id", DbType.Int64, id);
            AddParameter(command, "@IsLinked", DbType.Boolean, isLinked);

            await ExecuteNonQueryAsync(command);

            _logger.LogInformation("Updated IsLinked status | Id: {Id} | IsLinked: {IsLinked}", id, isLinked);
        }
        catch (Exception ex)
        {
            _logger.LogError("Error updating IsLinked status | Id: {Id} | Error: {Error}", id, ex.Message);
            throw;
        }
    }

    /// <summary>
    /// Marks a care context as unlinked.
    /// </summary>
    public async Task UnlinkAsync(long id)
    {
        const string query = @"
            UPDATE LinkedCareContexts
            SET IsLinked = 0, UpdatedAtUtc = GETUTCDATE(), UnlinkedAtUtc = GETUTCDATE()
            WHERE Id = @Id";

        try
        {
            using var connection = _connectionFactory.CreateConnection();
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = query;
            command.CommandTimeout = 30;
            AddParameter(command, "@Id", DbType.Int64, id);

            await ExecuteNonQueryAsync(command);

            _logger.LogInformation("Care context unlinked | Id: {Id}", id);
        }
        catch (Exception ex)
        {
            _logger.LogError("Error unlinking care context | Id: {Id} | Error: {Error}", id, ex.Message);
            throw;
        }
    }

    /// <summary>
    /// Counts total linked care context records for a patient.
    /// </summary>
    public async Task<int> CountByAbhaAddressAsync(string abhaAddress)
    {
        const string query = @"
            SELECT COUNT(*) FROM LinkedCareContexts
            WHERE AbhaAddress = @AbhaAddress AND IsLinked = 1";

        try
        {
            using var connection = _connectionFactory.CreateConnection();
            connection.Open();

            using var command = connection.CreateCommand();
            command.CommandText = query;
            command.CommandTimeout = 30;
            AddParameter(command, "@AbhaAddress", DbType.String, abhaAddress);

            var result = await ExecuteScalarAsync(command);
            return result != null ? (int)result : 0;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                "Error counting Linked Care Contexts for ABHA: {AbhaAddress} | Error: {Error}",
                abhaAddress,
                ex.Message
            );
            throw;
        }
    }

    /// <summary>
    /// Maps IDataReader row to LinkedCareContextEntity.
    /// Column order: Id, AbhaAddress, AbhaNumber, HipId, PatientsJson, PatientCount, 
    ///               CareContextCount, LinkRequestId, LinkReferenceNumber, IsLinked, 
    ///               LinkedAtUtc, CreatedAtUtc, UpdatedAtUtc, RawPayload
    /// </summary>
    private static LinkedCareContextEntity MapReaderToEntity(IDataReader reader)
    {
        return new LinkedCareContextEntity
        {
            Id = reader.GetInt64(0),
            AbhaAddress = reader.GetString(1),
            AbhaNumber = reader.IsDBNull(2) ? null : reader.GetString(2),
            HipId = reader.GetString(3),
            PatientsJson = reader.IsDBNull(4) ? null : reader.GetString(4),
            PatientCount = reader.GetInt32(5),
            CareContextCount = reader.GetInt32(6),
            LinkRequestId = reader.IsDBNull(7) ? null : reader.GetString(7),
            LinkReferenceNumber = reader.IsDBNull(8) ? null : reader.GetString(8),
            IsLinked = reader.GetBoolean(9),
            LinkedAtUtc = reader.GetDateTime(10),
            CreatedAtUtc = reader.GetDateTime(11),
            UpdatedAtUtc = reader.IsDBNull(12) ? null : reader.GetDateTime(12),
            RawPayload = reader.IsDBNull(13) ? null : reader.GetString(13)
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
        if (command is SqlCommand sqlCommand)
        {
            return await sqlCommand.ExecuteReaderAsync();
        }
        return command.ExecuteReader();
    }

    private static async Task<object?> ExecuteScalarAsync(IDbCommand command)
    {
        if (command is SqlCommand sqlCommand)
        {
            return await sqlCommand.ExecuteScalarAsync();
        }
        return command.ExecuteScalar();
    }

    private static async Task<int> ExecuteNonQueryAsync(IDbCommand command)
    {
        if (command is SqlCommand sqlCommand)
        {
            return await sqlCommand.ExecuteNonQueryAsync();
        }
        return command.ExecuteNonQuery();
    }
}