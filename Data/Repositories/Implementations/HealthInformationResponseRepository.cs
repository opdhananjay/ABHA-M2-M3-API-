using System.Data;
using Microsoft.Data.SqlClient;
using WEBABDMM2API.Data.Interfaces;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Implementations;

/// <summary>
/// Repository implementation for Health Information request/response operations.
/// Manages persistence layer for HealthInformationResponses table.
/// </summary>
public sealed class HealthInformationResponseRepository : IHealthInformationResponseRepository
{
    private readonly IDbConnectionFactory _connectionFactory;
    private readonly ILogger<HealthInformationResponseRepository> _logger;

    public HealthInformationResponseRepository(
        IDbConnectionFactory connectionFactory,
        ILogger<HealthInformationResponseRepository> logger)
    {
        _connectionFactory = connectionFactory;
        _logger = logger;
    }

    public async Task<HealthInformationResponseEntity> InsertHealthInformationRequestAsync(
        HealthInformationResponseEntity entity)
    {
        const string sql = @"
            INSERT INTO HealthInformationResponses (
                RequestId, TransactionId, ConsentId, PatientAbhaAddress, HipId,
                Status, DataPushUrl, CryptoAlgorithm, Curve, PublicKey, Nonce,
                RequestPayload, CreatedAtUtc, UpdatedAtUtc
            ) VALUES (
                @RequestId, @TransactionId, @ConsentId, @PatientAbhaAddress, @HipId,
                @Status, @DataPushUrl, @CryptoAlgorithm, @Curve, @PublicKey, @Nonce,
                @RequestPayload, @CreatedAtUtc, @UpdatedAtUtc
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
                    command.Parameters.AddWithValue("@TransactionId", entity.TransactionId ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@ConsentId", entity.ConsentId);
                    command.Parameters.AddWithValue("@PatientAbhaAddress", entity.PatientAbhaAddress);
                    command.Parameters.AddWithValue("@HipId", entity.HipId);
                    command.Parameters.AddWithValue("@Status", entity.Status);
                    command.Parameters.AddWithValue("@DataPushUrl", entity.DataPushUrl ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@CryptoAlgorithm", entity.CryptoAlgorithm ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@Curve", entity.Curve ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@PublicKey", entity.PublicKey ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@Nonce", entity.Nonce ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@RequestPayload", entity.RequestPayload ?? (object)DBNull.Value);
                    command.Parameters.AddWithValue("@CreatedAtUtc", entity.CreatedAtUtc);
                    command.Parameters.AddWithValue("@UpdatedAtUtc", entity.UpdatedAtUtc);

                    var result = await command.ExecuteScalarAsync();
                    if (result is decimal decimalId)
                    {
                        entity.Id = (long)decimalId;
                    }

                    _logger.LogInformation(
                        "Health information request inserted | RequestId: {RequestId} | ConsentId: {ConsentId}",
                        entity.RequestId, entity.ConsentId);

                    return entity;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error inserting health information request");
            throw;
        }
    }

    public async Task<int> UpdateWaitingStatusAsync(string requestId, string dataPushUrl)
    {
        const string sql = @"
            UPDATE HealthInformationResponses
            SET Status = 'WAITING',
                DataPushUrl = @DataPushUrl,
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
                    command.Parameters.AddWithValue("@RequestId", requestId);
                    command.Parameters.AddWithValue("@DataPushUrl", dataPushUrl);

                    var result = await command.ExecuteNonQueryAsync();
                    _logger.LogInformation("Health information waiting status updated | RequestId: {RequestId}", requestId);
                    return result;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating waiting status");
            throw;
        }
    }

    public async Task<int> SaveEncryptedPayloadAsync(
        string transactionId,
        string encryptedPayload,
        string checksum,
        string responsePayload)
    {
        const string sql = @"
            UPDATE HealthInformationResponses
            SET Status = 'RECEIVED',
                TransactionId = @TransactionId,
                EncryptedPayload = @EncryptedPayload,
                Checksum = @Checksum,
                ResponsePayload = @ResponsePayload,
                ReceivedAtUtc = GETUTCDATE(),
                UpdatedAtUtc = GETUTCDATE()
            WHERE TransactionId = @TransactionId OR (
                SELECT TOP 1 RequestId FROM HealthInformationResponses 
                WHERE Status IN ('REQUESTED', 'WAITING') 
                ORDER BY CreatedAtUtc DESC
            )";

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
                    command.Parameters.AddWithValue("@TransactionId", transactionId);
                    command.Parameters.AddWithValue("@EncryptedPayload", encryptedPayload);
                    command.Parameters.AddWithValue("@Checksum", checksum);
                    command.Parameters.AddWithValue("@ResponsePayload", responsePayload);

                    var result = await command.ExecuteNonQueryAsync();
                    _logger.LogInformation("Encrypted payload saved | TransactionId: {TransactionId}", transactionId);
                    return result;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving encrypted payload");
            throw;
        }
    }

    public async Task<int> SaveDecryptedBundleAsync(string transactionId, string fhirBundleJson)
    {
        const string sql = @"
            UPDATE HealthInformationResponses
            SET Status = 'DECRYPTED',
                FhirBundleJson = @FhirBundleJson,
                DecryptedAtUtc = GETUTCDATE(),
                UpdatedAtUtc = GETUTCDATE()
            WHERE TransactionId = @TransactionId";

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
                    command.Parameters.AddWithValue("@TransactionId", transactionId);
                    command.Parameters.AddWithValue("@FhirBundleJson", fhirBundleJson);

                    var result = await command.ExecuteNonQueryAsync();
                    _logger.LogInformation("Decrypted bundle saved | TransactionId: {TransactionId}", transactionId);
                    return result;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error saving decrypted bundle");
            throw;
        }
    }

    public async Task<int> UpdateFhirParsedStatusAsync(string transactionId)
    {
        const string sql = @"
            UPDATE HealthInformationResponses
            SET Status = 'FHIR_PARSED',
                ParsedAtUtc = GETUTCDATE(),
                UpdatedAtUtc = GETUTCDATE()
            WHERE TransactionId = @TransactionId";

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
                    command.Parameters.AddWithValue("@TransactionId", transactionId);

                    var result = await command.ExecuteNonQueryAsync();
                    _logger.LogInformation("FHIR parsed status updated | TransactionId: {TransactionId}", transactionId);
                    return result;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating FHIR parsed status");
            throw;
        }
    }

    public async Task<int> UpdateCompletedStatusAsync(string transactionId)
    {
        const string sql = @"
            UPDATE HealthInformationResponses
            SET Status = 'COMPLETED',
                CompletedAtUtc = GETUTCDATE(),
                UpdatedAtUtc = GETUTCDATE()
            WHERE TransactionId = @TransactionId";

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
                    command.Parameters.AddWithValue("@TransactionId", transactionId);

                    var result = await command.ExecuteNonQueryAsync();
                    _logger.LogInformation("Completed status updated | TransactionId: {TransactionId}", transactionId);
                    return result;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating completed status");
            throw;
        }
    }

    public async Task<int> UpdateFailedStatusAsync(string transactionId, string errorMessage)
    {
        const string sql = @"
            UPDATE HealthInformationResponses
            SET Status = 'FAILED',
                ErrorMessage = @ErrorMessage,
                UpdatedAtUtc = GETUTCDATE()
            WHERE TransactionId = @TransactionId";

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
                    command.Parameters.AddWithValue("@TransactionId", transactionId);
                    command.Parameters.AddWithValue("@ErrorMessage", errorMessage);

                    var result = await command.ExecuteNonQueryAsync();
                    _logger.LogInformation("Failed status updated | TransactionId: {TransactionId}", transactionId);
                    return result;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error updating failed status");
            throw;
        }
    }

    public async Task<HealthInformationResponseEntity?> GetByTransactionIdAsync(string transactionId)
    {
        const string sql = @"
            SELECT Id, RequestId, TransactionId, ConsentId, PatientAbhaAddress, HipId,
                   Status, DataPushUrl, CryptoAlgorithm, Curve, PublicKey, Nonce,
                   EncryptedPayload, Checksum, FhirBundleJson,
                   ReceivedAtUtc, DecryptedAtUtc, ParsedAtUtc, CompletedAtUtc,
                   RequestPayload, ResponsePayload, ErrorMessage,
                   CreatedAtUtc, UpdatedAtUtc
            FROM HealthInformationResponses
            WHERE TransactionId = @TransactionId";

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
                    command.Parameters.AddWithValue("@TransactionId", transactionId);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return MapToEntity(reader);
                        }
                    }
                }

                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting health information by transaction ID");
            throw;
        }
    }

    public async Task<List<HealthInformationResponseEntity>> GetByConsentIdAsync(string consentId)
    {
        const string sql = @"
            SELECT Id, RequestId, TransactionId, ConsentId, PatientAbhaAddress, HipId,
                   Status, DataPushUrl, CryptoAlgorithm, Curve, PublicKey, Nonce,
                   EncryptedPayload, Checksum, FhirBundleJson,
                   ReceivedAtUtc, DecryptedAtUtc, ParsedAtUtc, CompletedAtUtc,
                   RequestPayload, ResponsePayload, ErrorMessage,
                   CreatedAtUtc, UpdatedAtUtc
            FROM HealthInformationResponses
            WHERE ConsentId = @ConsentId
            ORDER BY CreatedAtUtc DESC";

        var results = new List<HealthInformationResponseEntity>();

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
                    command.Parameters.AddWithValue("@ConsentId", consentId);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            results.Add(MapToEntity(reader));
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting health information by consent ID");
            throw;
        }

        return results;
    }

    public async Task<List<HealthInformationResponseEntity>> GetCompletedByPatientAsync(string patientAbhaAddress)
    {
        const string sql = @"
            SELECT Id, RequestId, TransactionId, ConsentId, PatientAbhaAddress, HipId,
                   Status, DataPushUrl, CryptoAlgorithm, Curve, PublicKey, Nonce,
                   EncryptedPayload, Checksum, FhirBundleJson,
                   ReceivedAtUtc, DecryptedAtUtc, ParsedAtUtc, CompletedAtUtc,
                   RequestPayload, ResponsePayload, ErrorMessage,
                   CreatedAtUtc, UpdatedAtUtc
            FROM HealthInformationResponses
            WHERE PatientAbhaAddress = @PatientAbhaAddress
            AND Status = 'COMPLETED'
            ORDER BY CompletedAtUtc DESC";

        var results = new List<HealthInformationResponseEntity>();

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
                    command.Parameters.AddWithValue("@PatientAbhaAddress", patientAbhaAddress);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            results.Add(MapToEntity(reader));
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting completed health information by patient");
            throw;
        }

        return results;
    }

    public async Task<HealthInformationResponseEntity?> GetByRequestIdAsync(string requestId)
    {
        const string sql = @"
            SELECT Id, RequestId, TransactionId, ConsentId, PatientAbhaAddress, HipId,
                   Status, DataPushUrl, CryptoAlgorithm, Curve, PublicKey, Nonce,
                   EncryptedPayload, Checksum, FhirBundleJson,
                   ReceivedAtUtc, DecryptedAtUtc, ParsedAtUtc, CompletedAtUtc,
                   RequestPayload, ResponsePayload, ErrorMessage,
                   CreatedAtUtc, UpdatedAtUtc
            FROM HealthInformationResponses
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
                    command.Parameters.AddWithValue("@RequestId", requestId);

                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        if (await reader.ReadAsync())
                        {
                            return MapToEntity(reader);
                        }
                    }
                }

                return null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting health information by request ID");
            throw;
        }
    }

    private static HealthInformationResponseEntity MapToEntity(SqlDataReader reader)
    {
        return new HealthInformationResponseEntity
        {
            Id = reader.GetInt64(reader.GetOrdinal("Id")),
            RequestId = reader.GetString(reader.GetOrdinal("RequestId")),
            TransactionId = reader.IsDBNull(reader.GetOrdinal("TransactionId")) ? null : reader.GetString(reader.GetOrdinal("TransactionId")),
            ConsentId = reader.GetString(reader.GetOrdinal("ConsentId")),
            PatientAbhaAddress = reader.GetString(reader.GetOrdinal("PatientAbhaAddress")),
            HipId = reader.GetString(reader.GetOrdinal("HipId")),
            Status = reader.GetString(reader.GetOrdinal("Status")),
            DataPushUrl = reader.IsDBNull(reader.GetOrdinal("DataPushUrl")) ? null : reader.GetString(reader.GetOrdinal("DataPushUrl")),
            CryptoAlgorithm = reader.IsDBNull(reader.GetOrdinal("CryptoAlgorithm")) ? null : reader.GetString(reader.GetOrdinal("CryptoAlgorithm")),
            Curve = reader.IsDBNull(reader.GetOrdinal("Curve")) ? null : reader.GetString(reader.GetOrdinal("Curve")),
            PublicKey = reader.IsDBNull(reader.GetOrdinal("PublicKey")) ? null : reader.GetString(reader.GetOrdinal("PublicKey")),
            Nonce = reader.IsDBNull(reader.GetOrdinal("Nonce")) ? null : reader.GetString(reader.GetOrdinal("Nonce")),
            EncryptedPayload = reader.IsDBNull(reader.GetOrdinal("EncryptedPayload")) ? null : reader.GetString(reader.GetOrdinal("EncryptedPayload")),
            Checksum = reader.IsDBNull(reader.GetOrdinal("Checksum")) ? null : reader.GetString(reader.GetOrdinal("Checksum")),
            FhirBundleJson = reader.IsDBNull(reader.GetOrdinal("FhirBundleJson")) ? null : reader.GetString(reader.GetOrdinal("FhirBundleJson")),
            ReceivedAtUtc = reader.IsDBNull(reader.GetOrdinal("ReceivedAtUtc")) ? null : reader.GetDateTime(reader.GetOrdinal("ReceivedAtUtc")),
            DecryptedAtUtc = reader.IsDBNull(reader.GetOrdinal("DecryptedAtUtc")) ? null : reader.GetDateTime(reader.GetOrdinal("DecryptedAtUtc")),
            ParsedAtUtc = reader.IsDBNull(reader.GetOrdinal("ParsedAtUtc")) ? null : reader.GetDateTime(reader.GetOrdinal("ParsedAtUtc")),
            CompletedAtUtc = reader.IsDBNull(reader.GetOrdinal("CompletedAtUtc")) ? null : reader.GetDateTime(reader.GetOrdinal("CompletedAtUtc")),
            RequestPayload = reader.IsDBNull(reader.GetOrdinal("RequestPayload")) ? null : reader.GetString(reader.GetOrdinal("RequestPayload")),
            ResponsePayload = reader.IsDBNull(reader.GetOrdinal("ResponsePayload")) ? null : reader.GetString(reader.GetOrdinal("ResponsePayload")),
            ErrorMessage = reader.IsDBNull(reader.GetOrdinal("ErrorMessage")) ? null : reader.GetString(reader.GetOrdinal("ErrorMessage")),
            CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
            UpdatedAtUtc = reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc"))
        };
    }
}
