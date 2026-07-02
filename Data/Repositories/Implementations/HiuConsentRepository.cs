using System.Data;
using Microsoft.Data.SqlClient;
using WEBABDMM2API.Data.Interfaces;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Implementations;

/// <summary>
/// Repository implementation for HIU consent request operations.
/// Manages persistence layer for ConsentRequests table.
/// </summary>
public sealed class HiuConsentRepository : IHiuConsentRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<HiuConsentRepository> _logger;

    public HiuConsentRepository(IDbConnectionFactory connectionFactory, ILogger<HiuConsentRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<ConsentRequestEntity> InsertConsentRequestAsync(ConsentRequestEntity entity)
    {
        const string sql = @"
            INSERT INTO ConsentRequests (
                RequestId, PatientAbhaAddress, PatientAbhaNumber, HipId, HiuId,
                PurposeCode, PurposeText, HiTypesJson, PermissionFromUtc, PermissionToUtc,
                AccessMode, FrequencyUnit, FrequencyValue, FrequencyRepeats,
                Status, CreatedAtUtc, RequestPayload
            ) VALUES (
                @RequestId, @PatientAbhaAddress, @PatientAbhaNumber, @HipId, @HiuId,
                @PurposeCode, @PurposeText, @HiTypesJson, @PermissionFromUtc, @PermissionToUtc,
                @AccessMode, @FrequencyUnit, @FrequencyValue, @FrequencyRepeats,
                @Status, @CreatedAtUtc, @RequestPayload
            );
            SELECT SCOPE_IDENTITY();";

        try
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                if (connection is SqlConnection sqlConnection)
                {
                    await sqlConnection.OpenAsync();
                }
                else
                {
                    connection.Open();
                }

                using (var command = new SqlCommand(sql, connection as SqlConnection))
                {
                    command.CommandType = CommandType.Text;

                    command.Parameters.AddWithValue("@RequestId", entity.RequestId);
                    command.Parameters.AddWithValue("@PatientAbhaAddress", entity.PatientAbhaAddress);
                    command.Parameters.AddWithValue("@PatientAbhaNumber", entity.PatientAbhaNumber ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@HipId", entity.HipId);
                    command.Parameters.AddWithValue("@HiuId", entity.HiuId ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@PurposeCode", entity.PurposeCode ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@PurposeText", entity.PurposeText ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@HiTypesJson", entity.HiTypesJson ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@PermissionFromUtc", entity.PermissionFromUtc ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@PermissionToUtc", entity.PermissionToUtc ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@AccessMode", entity.AccessMode ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@FrequencyUnit", entity.FrequencyUnit ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@FrequencyValue", entity.FrequencyValue ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@FrequencyRepeats", entity.FrequencyRepeats ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@Status", entity.Status);
                    command.Parameters.AddWithValue("@CreatedAtUtc", DateTime.UtcNow);
                    command.Parameters.AddWithValue("@RequestPayload", entity.RequestPayload ?? (object)DBNull.Value);

                    var result = await command.ExecuteScalarAsync();
                    entity.Id = result != null ? Convert.ToInt64(result) : 0;

                    _logger.LogInformation(
                        "Inserted consent request | RequestId: {RequestId} | PatientAbha: {PatientAbha} | Id: {Id}",
                        entity.RequestId, entity.PatientAbhaAddress, entity.Id);

                    return entity;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error inserting consent request | RequestId: {RequestId}",
                entity.RequestId);
            throw;
        }
    }

    public async Task<int> UpdateConsentInitAsync(string requestId, string consentRequestId, string responsePayload)
    {
        const string sql = @"
            UPDATE ConsentRequests
            SET ConsentRequestId = @ConsentRequestId,
                Status = 'INITIATED',
                ResponsePayload = @ResponsePayload,
                UpdatedAtUtc = GETUTCDATE()
            WHERE RequestId = @RequestId";

        try
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                if (connection is SqlConnection sqlConnection)
                {
                    await sqlConnection.OpenAsync();
                }
                else
                {
                    connection.Open();
                }

                using (var command = new SqlCommand(sql, connection as SqlConnection))
                {
                    command.Parameters.AddWithValue("@ConsentRequestId", consentRequestId);
                    command.Parameters.AddWithValue("@ResponsePayload", responsePayload);
                    command.Parameters.AddWithValue("@RequestId", requestId);

                    var rowsAffected = await command.ExecuteNonQueryAsync();

                    _logger.LogInformation(
                        "Updated consent request init | RequestId: {RequestId} | ConsentRequestId: {ConsentRequestId} | RowsAffected: {RowsAffected}",
                        requestId, consentRequestId, rowsAffected);

                    return rowsAffected;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error updating consent request init | RequestId: {RequestId}",
                requestId);
            throw;
        }
    }

    public async Task<int> UpdateConsentStatusAsync(string consentRequestId, string newStatus, string responsePayload)
    {
        const string sql = @"
            UPDATE ConsentRequests
            SET Status = @Status,
                ResponsePayload = @ResponsePayload,
                UpdatedAtUtc = GETUTCDATE()
            WHERE ConsentRequestId = @ConsentRequestId";

        try
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                if (connection is SqlConnection sqlConnection)
                {
                    await sqlConnection.OpenAsync();
                }
                else
                {
                    connection.Open();
                }

                using (var command = new SqlCommand(sql, connection as SqlConnection))
                {
                    command.Parameters.AddWithValue("@Status", newStatus);
                    command.Parameters.AddWithValue("@ResponsePayload", responsePayload);
                    command.Parameters.AddWithValue("@ConsentRequestId", consentRequestId);

                    var rowsAffected = await command.ExecuteNonQueryAsync();

                    _logger.LogInformation(
                        "Updated consent request status | ConsentRequestId: {ConsentRequestId} | NewStatus: {NewStatus} | RowsAffected: {RowsAffected}",
                        consentRequestId, newStatus, rowsAffected);

                    return rowsAffected;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error updating consent request status | ConsentRequestId: {ConsentRequestId}",
                consentRequestId);
            throw;
        }
    }

    public async Task<int> UpdateConsentNotifyAsync(string consentRequestId, string? consentId, string status, string responsePayload)
    {
        const string sql = @"
            UPDATE ConsentRequests
            SET ConsentId = @ConsentId,
                Status = @Status,
                ApprovedAtUtc = CASE WHEN @Status = 'GRANTED' THEN GETUTCDATE() ELSE ApprovedAtUtc END,
                RejectedAtUtc = CASE WHEN @Status = 'DENIED' THEN GETUTCDATE() ELSE RejectedAtUtc END,
                ResponsePayload = @ResponsePayload,
                UpdatedAtUtc = GETUTCDATE()
            WHERE ConsentRequestId = @ConsentRequestId";

        try
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                if (connection is SqlConnection sqlConnection)
                {
                    await sqlConnection.OpenAsync();
                }
                else
                {
                    connection.Open();
                }

                using (var command = new SqlCommand(sql, connection as SqlConnection))
                {
                    command.Parameters.AddWithValue("@ConsentId", consentId ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@Status", status);
                    command.Parameters.AddWithValue("@ResponsePayload", responsePayload);
                    command.Parameters.AddWithValue("@ConsentRequestId", consentRequestId);

                    var rowsAffected = await command.ExecuteNonQueryAsync();

                    _logger.LogInformation(
                        "Updated consent request notify | ConsentRequestId: {ConsentRequestId} | ConsentId: {ConsentId} | Status: {Status} | RowsAffected: {RowsAffected}",
                        consentRequestId, consentId ?? "N/A", status, rowsAffected);

                    return rowsAffected;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error updating consent request notify | ConsentRequestId: {ConsentRequestId}",
                consentRequestId);
            throw;
        }
    }

    public async Task<int> UpdateConsentArtefactAsync(
        string consentId,
        DateTime? permissionFromUtc,
        DateTime? permissionToUtc,
        string? purposeCode,
        string? purposeText,
        string? accessMode,
        string? hiTypes,
        string? frequencyUnit,
        int? frequencyValue,
        int? frequencyRepeats,
        string responsePayload)
    {
        const string sql = @"
            UPDATE ConsentRequests
            SET ArtefactFetched = 1,
                Status = 'ARTEFACT_FETCHED',
                PermissionFromUtc = @PermissionFromUtc,
                PermissionToUtc = @PermissionToUtc,
                PurposeCode = @PurposeCode,
                PurposeText = @PurposeText,
                AccessMode = @AccessMode,
                HiTypesJson = @HiTypesJson,
                FrequencyUnit = @FrequencyUnit,
                FrequencyValue = @FrequencyValue,
                FrequencyRepeats = @FrequencyRepeats,
                ResponsePayload = @ResponsePayload,
                UpdatedAtUtc = GETUTCDATE()
            WHERE ConsentId = @ConsentId";

        try
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                if (connection is SqlConnection sqlConnection)
                {
                    await sqlConnection.OpenAsync();
                }
                else
                {
                    connection.Open();
                }

                using (var command = new SqlCommand(sql, connection as SqlConnection))
                {
                    command.Parameters.AddWithValue("@PermissionFromUtc", permissionFromUtc ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@PermissionToUtc", permissionToUtc ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@PurposeCode", purposeCode ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@PurposeText", purposeText ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@AccessMode", accessMode ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@HiTypesJson", hiTypes ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@FrequencyUnit", frequencyUnit ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@FrequencyValue", frequencyValue ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@FrequencyRepeats", frequencyRepeats ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@ResponsePayload", responsePayload);
                    command.Parameters.AddWithValue("@ConsentId", consentId);

                    var rowsAffected = await command.ExecuteNonQueryAsync();

                    _logger.LogInformation(
                        "Updated consent request artefact | ConsentId: {ConsentId} | RowsAffected: {RowsAffected}",
                        consentId, rowsAffected);

                    return rowsAffected;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex,
                "Error updating consent request artefact | ConsentId: {ConsentId}",
                consentId);
            throw;
        }
    }

    public async Task<ConsentRequestEntity?> GetConsentByRequestIdAsync(string requestId)
    {
        const string sql = @"
            SELECT TOP 1
                Id, RequestId, ConsentRequestId, ConsentId, PatientAbhaAddress, PatientAbhaNumber,
                HipId, HiuId, PurposeCode, PurposeText, HiTypesJson, PermissionFromUtc, PermissionToUtc,
                AccessMode, FrequencyUnit, FrequencyValue, FrequencyRepeats, Status, ArtefactFetched,
                CreatedAtUtc, UpdatedAtUtc, ApprovedAtUtc, RejectedAtUtc, RequestPayload, ResponsePayload
            FROM ConsentRequests
            WHERE RequestId = @RequestId
            ORDER BY CreatedAtUtc DESC";

        return await ExecuteQueryAsync(sql, new[] { ("@RequestId", (object)requestId) });
    }

    public async Task<ConsentRequestEntity?> GetConsentByConsentRequestIdAsync(string consentRequestId)
    {
        const string sql = @"
            SELECT TOP 1
                Id, RequestId, ConsentRequestId, ConsentId, PatientAbhaAddress, PatientAbhaNumber,
                HipId, HiuId, PurposeCode, PurposeText, HiTypesJson, PermissionFromUtc, PermissionToUtc,
                AccessMode, FrequencyUnit, FrequencyValue, FrequencyRepeats, Status, ArtefactFetched,
                CreatedAtUtc, UpdatedAtUtc, ApprovedAtUtc, RejectedAtUtc, RequestPayload, ResponsePayload
            FROM ConsentRequests
            WHERE ConsentRequestId = @ConsentRequestId
            ORDER BY CreatedAtUtc DESC";

        return await ExecuteQueryAsync(sql, new[] { ("@ConsentRequestId", (object)consentRequestId) });
    }

    public async Task<ConsentRequestEntity?> GetConsentByConsentIdAsync(string consentId)
    {
        const string sql = @"
            SELECT TOP 1
                Id, RequestId, ConsentRequestId, ConsentId, PatientAbhaAddress, PatientAbhaNumber,
                HipId, HiuId, PurposeCode, PurposeText, HiTypesJson, PermissionFromUtc, PermissionToUtc,
                AccessMode, FrequencyUnit, FrequencyValue, FrequencyRepeats, Status, ArtefactFetched,
                CreatedAtUtc, UpdatedAtUtc, ApprovedAtUtc, RejectedAtUtc, RequestPayload, ResponsePayload
            FROM ConsentRequests
            WHERE ConsentId = @ConsentId
            ORDER BY CreatedAtUtc DESC";

        return await ExecuteQueryAsync(sql, new[] { ("@ConsentId", (object)consentId) });
    }

    public async Task<List<ConsentRequestEntity>> GetPendingRequestsAsync(string patientAbhaAddress)
    {
        const string sql = @"
            SELECT
                Id, RequestId, ConsentRequestId, ConsentId, PatientAbhaAddress, PatientAbhaNumber,
                HipId, HiuId, PurposeCode, PurposeText, HiTypesJson, PermissionFromUtc, PermissionToUtc,
                AccessMode, FrequencyUnit, FrequencyValue, FrequencyRepeats, Status, ArtefactFetched,
                CreatedAtUtc, UpdatedAtUtc, ApprovedAtUtc, RejectedAtUtc, RequestPayload, ResponsePayload
            FROM ConsentRequests
            WHERE PatientAbhaAddress = @PatientAbhaAddress
              AND Status IN ('REQUESTED', 'INITIATED', 'PENDING')
            ORDER BY CreatedAtUtc DESC";

        return await ExecuteQueryListAsync(sql, new[] { ("@PatientAbhaAddress", (object)patientAbhaAddress) });
    }

    public async Task<List<ConsentRequestEntity>> GetApprovedRequestsAsync(string patientAbhaAddress)
    {
        const string sql = @"
            SELECT
                Id, RequestId, ConsentRequestId, ConsentId, PatientAbhaAddress, PatientAbhaNumber,
                HipId, HiuId, PurposeCode, PurposeText, HiTypesJson, PermissionFromUtc, PermissionToUtc,
                AccessMode, FrequencyUnit, FrequencyValue, FrequencyRepeats, Status, ArtefactFetched,
                CreatedAtUtc, UpdatedAtUtc, ApprovedAtUtc, RejectedAtUtc, RequestPayload, ResponsePayload
            FROM ConsentRequests
            WHERE PatientAbhaAddress = @PatientAbhaAddress
              AND Status = 'GRANTED'
            ORDER BY ApprovedAtUtc DESC";

        return await ExecuteQueryListAsync(sql, new[] { ("@PatientAbhaAddress", (object)patientAbhaAddress) });
    }

    public async Task<List<ConsentRequestEntity>> GetConsentRequestsByPatientAsync(string patientAbhaAddress, int pageNumber, int pageSize)
    {
        int offset = (pageNumber - 1) * pageSize;

        const string sql = @"
            SELECT
                Id, RequestId, ConsentRequestId, ConsentId, PatientAbhaAddress, PatientAbhaNumber,
                HipId, HiuId, PurposeCode, PurposeText, HiTypesJson, PermissionFromUtc, PermissionToUtc,
                AccessMode, FrequencyUnit, FrequencyValue, FrequencyRepeats, Status, ArtefactFetched,
                CreatedAtUtc, UpdatedAtUtc, ApprovedAtUtc, RejectedAtUtc, RequestPayload, ResponsePayload
            FROM ConsentRequests
            WHERE PatientAbhaAddress = @PatientAbhaAddress
            ORDER BY CreatedAtUtc DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

        return await ExecuteQueryListAsync(sql, new[]
        {
            ("@PatientAbhaAddress", (object)patientAbhaAddress),
            ("@Offset", (object)offset),
            ("@PageSize", (object)pageSize)
        });
    }

    public async Task<List<ConsentRequestEntity>> GetConsentRequestsByStatusAsync(string status, int pageNumber, int pageSize)
    {
        int offset = (pageNumber - 1) * pageSize;

        const string sql = @"
            SELECT
                Id, RequestId, ConsentRequestId, ConsentId, PatientAbhaAddress, PatientAbhaNumber,
                HipId, HiuId, PurposeCode, PurposeText, HiTypesJson, PermissionFromUtc, PermissionToUtc,
                AccessMode, FrequencyUnit, FrequencyValue, FrequencyRepeats, Status, ArtefactFetched,
                CreatedAtUtc, UpdatedAtUtc, ApprovedAtUtc, RejectedAtUtc, RequestPayload, ResponsePayload
            FROM ConsentRequests
            WHERE Status = @Status
            ORDER BY CreatedAtUtc DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY";

        return await ExecuteQueryListAsync(sql, new[]
        {
            ("@Status", (object)status),
            ("@Offset", (object)offset),
            ("@PageSize", (object)pageSize)
        });
    }

    public async Task<int> CountPendingRequestsAsync(string patientAbhaAddress)
    {
        const string sql = @"
            SELECT COUNT(*)
            FROM ConsentRequests
            WHERE PatientAbhaAddress = @PatientAbhaAddress
              AND Status IN ('REQUESTED', 'INITIATED', 'PENDING')";

        return await ExecuteCountAsync(sql, new[] { ("@PatientAbhaAddress", (object)patientAbhaAddress) });
    }

    public async Task<int> CountApprovedRequestsAsync(string patientAbhaAddress)
    {
        const string sql = @"
            SELECT COUNT(*)
            FROM ConsentRequests
            WHERE PatientAbhaAddress = @PatientAbhaAddress
              AND Status = 'GRANTED'";

        return await ExecuteCountAsync(sql, new[] { ("@PatientAbhaAddress", (object)patientAbhaAddress) });
    }

    /// <summary>
    /// Helper method to execute query returning a single entity.
    /// </summary>
    private async Task<ConsentRequestEntity?> ExecuteQueryAsync(string sql, (string, object)[] parameters)
    {
        try
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                if (connection is SqlConnection sqlConnection)
                {
                    await sqlConnection.OpenAsync();
                }
                else
                {
                    connection.Open();
                }

                using (var command = new SqlCommand(sql, connection as SqlConnection))
                {
                    foreach (var (paramName, paramValue) in parameters)
                    {
                        command.Parameters.AddWithValue(paramName, paramValue);
                    }

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return MapToEntity(reader);
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing consent request query");
            throw;
        }

        return null;
    }

    /// <summary>
    /// Helper method to execute query returning multiple entities.
    /// </summary>
    private async Task<List<ConsentRequestEntity>> ExecuteQueryListAsync(string sql, (string, object)[] parameters)
    {
        var entities = new List<ConsentRequestEntity>();

        try
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                if (connection is SqlConnection sqlConnection)
                {
                    await sqlConnection.OpenAsync();
                }
                else
                {
                    connection.Open();
                }

                using (var command = new SqlCommand(sql, connection as SqlConnection))
                {
                    foreach (var (paramName, paramValue) in parameters)
                    {
                        command.Parameters.AddWithValue(paramName, paramValue);
                    }

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            entities.Add(MapToEntity(reader));
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing consent request list query");
            throw;
        }

        return entities;
    }

    /// <summary>
    /// Helper method to execute count query.
    /// </summary>
    private async Task<int> ExecuteCountAsync(string sql, (string, object)[] parameters)
    {
        try
        {
            using (var connection = _connectionFactory.CreateConnection())
            {
                if (connection is SqlConnection sqlConnection)
                {
                    await sqlConnection.OpenAsync();
                }
                else
                {
                    connection.Open();
                }

                using (var command = new SqlCommand(sql, connection as SqlConnection))
                {
                    foreach (var (paramName, paramValue) in parameters)
                    {
                        command.Parameters.AddWithValue(paramName, paramValue);
                    }

                    var result = await command.ExecuteScalarAsync();
                    return result != null ? Convert.ToInt32(result) : 0;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error executing count query");
            throw;
        }
    }

    /// <summary>
    /// Maps SqlDataReader to ConsentRequestEntity using ordinal positions.
    /// </summary>
    private static ConsentRequestEntity MapToEntity(SqlDataReader reader)
    {
        return new ConsentRequestEntity
        {
            Id = reader.GetInt64(0),
            RequestId = reader.GetString(1),
            ConsentRequestId = reader.IsDBNull(2) ? null : reader.GetString(2),
            ConsentId = reader.IsDBNull(3) ? null : reader.GetString(3),
            PatientAbhaAddress = reader.GetString(4),
            PatientAbhaNumber = reader.IsDBNull(5) ? null : reader.GetString(5),
            HipId = reader.GetString(6),
            HiuId = reader.IsDBNull(7) ? null : reader.GetString(7),
            PurposeCode = reader.IsDBNull(8) ? null : reader.GetString(8),
            PurposeText = reader.IsDBNull(9) ? null : reader.GetString(9),
            HiTypesJson = reader.IsDBNull(10) ? null : reader.GetString(10),
            PermissionFromUtc = reader.IsDBNull(11) ? null : reader.GetDateTime(11),
            PermissionToUtc = reader.IsDBNull(12) ? null : reader.GetDateTime(12),
            AccessMode = reader.IsDBNull(13) ? null : reader.GetString(13),
            FrequencyUnit = reader.IsDBNull(14) ? null : reader.GetString(14),
            FrequencyValue = reader.IsDBNull(15) ? null : reader.GetInt32(15),
            FrequencyRepeats = reader.IsDBNull(16) ? null : reader.GetInt32(16),
            Status = reader.GetString(17),
            ArtefactFetched = reader.GetBoolean(18),
            CreatedAtUtc = reader.GetDateTime(19),
            UpdatedAtUtc = reader.IsDBNull(20) ? null : reader.GetDateTime(20),
            ApprovedAtUtc = reader.IsDBNull(21) ? null : reader.GetDateTime(21),
            RejectedAtUtc = reader.IsDBNull(22) ? null : reader.GetDateTime(22),
            RequestPayload = reader.IsDBNull(23) ? null : reader.GetString(23),
            ResponsePayload = reader.IsDBNull(24) ? null : reader.GetString(24)
        };
    }
}
