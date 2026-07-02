using Microsoft.Data.SqlClient;
using System.Data;
using WEBABDMM2API.Data.Interfaces;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Implementations
{
    public class HealthInformationRequestRepository : IHealthInformationRequestRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly ILogger<HealthInformationRequestRepository> _logger;

        public HealthInformationRequestRepository(
            IDbConnectionFactory connectionFactory,
            ILogger<HealthInformationRequestRepository> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
        }

        public async Task InsertHealthInformationRequestAsync(HealthInformationRequestEntity entity)
        {
            try
            {
                _logger.LogInformation(
                    "Inserting health information request | TransactionId: {TransactionId} | ConsentId: {ConsentId}",
                    entity.TransactionId,
                    entity.ConsentId);

                const string sql = @"
                    INSERT INTO HealthInformationRequests
                    (
                        RequestId,
                        ConsentId,
                        DateRangeFromUtc,
                        DateRangeToUtc,
                        DataPushUrl,
                        CryptoAlgorithm,
                        Curve,
                        DhPublicKeyValue,
                        Nonce,
                        Status,
                        RequestedAtUtc,
                        RequestPayload
                    )
                    VALUES
                    (
                        @RequestId,
                        @ConsentId,
                        @DateRangeFromUtc,
                        @DateRangeToUtc,
                        @DataPushUrl,
                        @CryptoAlgorithm,
                        @Curve,
                        @DhPublicKeyValue,
                        @Nonce,
                        @Status,
                        @RequestedAtUtc,
                        @RequestPayload
                    )";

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
                        command.Parameters.AddWithValue("@RequestId", entity.RequestId ?? "");
                        command.Parameters.AddWithValue("@ConsentId", entity.ConsentId ?? "");
                        command.Parameters.AddWithValue("@DateRangeFromUtc", entity.DateRangeFrom);
                        command.Parameters.AddWithValue("@DateRangeToUtc", entity.DateRangeTo);
                        command.Parameters.AddWithValue("@DataPushUrl", entity.DataPushUrl ?? "");
                        command.Parameters.AddWithValue("@CryptoAlgorithm", entity.CryptoAlgorithm ?? "");
                        command.Parameters.AddWithValue("@Curve", entity.Curve ?? "");
                        command.Parameters.AddWithValue("@DhPublicKeyValue", entity.DhPublicKey ?? "");
                        command.Parameters.AddWithValue("@Nonce", entity.Nonce ?? "");
                        command.Parameters.AddWithValue("@Status", entity.Status ?? "REQUESTED");
                        command.Parameters.AddWithValue("@RequestedAtUtc", entity.ReceivedAtUtc);
                        command.Parameters.AddWithValue("@RequestPayload", entity.RequestPayload ?? "");

                        await command.ExecuteNonQueryAsync();
                    }
                }

                _logger.LogInformation(
                    "Health information request inserted successfully | TransactionId: {TransactionId}",
                    entity.TransactionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error inserting health information request | TransactionId: {TransactionId}",
                    entity.TransactionId);
                throw;
            }
        }

        public async Task<HealthInformationRequestEntity> GetByTransactionIdAsync(string transactionId)
        {
            try
            {
                _logger.LogInformation(
                    "Fetching health information request | TransactionId: {TransactionId}",
                    transactionId);

                const string sql = @"
                    SELECT Id, RequestId, ConsentId, DateRangeFromUtc, DateRangeToUtc, 
                           DataPushUrl, CryptoAlgorithm, Curve, DhPublicKeyValue, Nonce, Status, 
                           RequestedAtUtc, AcknowledgedAtUtc, DataTransferredAtUtc, RequestPayload, ErrorMessage
                    FROM HealthInformationRequests
                    WHERE RequestId = @TransactionId";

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
                        command.Parameters.AddWithValue("@TransactionId", transactionId);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                return MapToEntity(reader);
                            }
                        }
                    }
                }

                _logger.LogWarning(
                    "Health information request not found | TransactionId: {TransactionId}",
                    transactionId);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error fetching health information request | TransactionId: {TransactionId}",
                    transactionId);
                throw;
            }
        }

        public async Task<HealthInformationRequestEntity> GetByRequestIdAsync(string requestId)
        {
            try
            {
                _logger.LogInformation(
                    "Fetching health information request | RequestId: {RequestId}",
                    requestId);

                const string sql = @"
                    SELECT Id, RequestId, ConsentId, DateRangeFromUtc, DateRangeToUtc, 
                           DataPushUrl, CryptoAlgorithm, Curve, DhPublicKeyValue, Nonce, Status, 
                           RequestedAtUtc, AcknowledgedAtUtc, DataTransferredAtUtc, RequestPayload, ErrorMessage
                    FROM HealthInformationRequests
                    WHERE RequestId = @RequestId";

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
                        command.Parameters.AddWithValue("@RequestId", requestId);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            if (await reader.ReadAsync())
                            {
                                return MapToEntity(reader);
                            }
                        }
                    }
                }

                _logger.LogWarning(
                    "Health information request not found | RequestId: {RequestId}",
                    requestId);
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error fetching health information request | RequestId: {RequestId}",
                    requestId);
                throw;
            }
        }

        public async Task<List<HealthInformationRequestEntity>> GetPendingRequestsAsync()
        {
            try
            {
                _logger.LogInformation("Fetching pending health information requests");

                const string sql = @"
                    SELECT Id, RequestId, ConsentId, DateRangeFromUtc, DateRangeToUtc, 
                           DataPushUrl, CryptoAlgorithm, Curve, DhPublicKeyValue, Nonce, Status, 
                           RequestedAtUtc, AcknowledgedAtUtc, DataTransferredAtUtc, RequestPayload, ErrorMessage
                    FROM HealthInformationRequests
                    WHERE Status IN ('RECEIVED', 'ACKNOWLEDGED', 'DATA_FETCHED', 'ENCRYPTED')
                    ORDER BY RequestedAtUtc ASC";

                var requests = new List<HealthInformationRequestEntity>();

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

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                requests.Add(MapToEntity(reader));
                            }
                        }
                    }
                }

                _logger.LogInformation("Found {Count} pending health information requests", requests.Count);
                return requests;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error fetching pending health information requests");
                throw;
            }
        }

        public async Task<List<HealthInformationRequestEntity>> GetByConsentIdAsync(string consentId)
        {
            try
            {
                _logger.LogInformation(
                    "Fetching health information requests for consent | ConsentId: {ConsentId}",
                    consentId);

                const string sql = @"
                    SELECT Id, RequestId, ConsentId, DateRangeFromUtc, DateRangeToUtc, 
                           DataPushUrl, CryptoAlgorithm, Curve, DhPublicKeyValue, Nonce, Status, 
                           RequestedAtUtc, AcknowledgedAtUtc, DataTransferredAtUtc, RequestPayload, ErrorMessage
                    FROM HealthInformationRequests
                    WHERE ConsentId = @ConsentId
                    ORDER BY RequestedAtUtc DESC";

                var requests = new List<HealthInformationRequestEntity>();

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
                        command.Parameters.AddWithValue("@ConsentId", consentId);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                requests.Add(MapToEntity(reader));
                            }
                        }
                    }
                }

                _logger.LogInformation(
                    "Found {Count} health information requests for consent | ConsentId: {ConsentId}",
                    requests.Count,
                    consentId);

                return requests;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error fetching health information requests for consent | ConsentId: {ConsentId}",
                    consentId);
                throw;
            }
        }

        public async Task UpdateHealthInformationRequestAsync(HealthInformationRequestEntity entity)
        {
            try
            {
                _logger.LogInformation(
                    "Updating health information request | TransactionId: {TransactionId} | Status: {Status}",
                    entity.TransactionId,
                    entity.Status);

                const string sql = @"
                    UPDATE HealthInformationRequests
                    SET Status = @Status,
                        AcknowledgedAtUtc = @AcknowledgedAtUtc,
                        DataTransferredAtUtc = @DataTransferredAtUtc,
                        ErrorMessage = @ErrorMessage
                    WHERE RequestId = @RequestId";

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
                        command.Parameters.AddWithValue("@RequestId", entity.TransactionId);
                        command.Parameters.AddWithValue("@Status", entity.Status ?? "");
                        command.Parameters.AddWithValue("@AcknowledgedAtUtc", entity.AcknowledgedAtUtc ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@DataTransferredAtUtc", entity.PushedAtUtc ?? (object)DBNull.Value);
                        command.Parameters.AddWithValue("@ErrorMessage", entity.ErrorDetails ?? "");

                        await command.ExecuteNonQueryAsync();
                    }
                }

                _logger.LogInformation(
                    "Health information request updated successfully | TransactionId: {TransactionId}",
                    entity.TransactionId);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error updating health information request | TransactionId: {TransactionId}",
                    entity.TransactionId);
                throw;
            }
        }

        public async Task UpdateStatusToAcknowledgedAsync(string transactionId)
        {
            try
            {
                var request = await GetByTransactionIdAsync(transactionId);
                if (request is null)
                {
                    _logger.LogError(
                        "Cannot update status - health information request not found | TransactionId: {TransactionId}",
                        transactionId);
                    return;
                }

                request.Status = "ACKNOWLEDGED";
                request.AcknowledgedAtUtc = DateTime.UtcNow;
                await UpdateHealthInformationRequestAsync(request);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error updating status to ACKNOWLEDGED | TransactionId: {TransactionId}",
                    transactionId);
                throw;
            }
        }

        public async Task UpdateStatusToPushedAsync(string transactionId, DateTime pushedAtUtc)
        {
            try
            {
                var request = await GetByTransactionIdAsync(transactionId);
                if (request is null)
                {
                    _logger.LogError(
                        "Cannot update status - health information request not found | TransactionId: {TransactionId}",
                        transactionId);
                    return;
                }

                request.Status = "PUSHED";
                request.PushedAtUtc = pushedAtUtc;
                await UpdateHealthInformationRequestAsync(request);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error updating status to PUSHED | TransactionId: {TransactionId}",
                    transactionId);
                throw;
            }
        }

        public async Task UpdateStatusToErrorAsync(string transactionId, string errorDetails)
        {
            try
            {
                var request = await GetByTransactionIdAsync(transactionId);
                if (request is null)
                {
                    _logger.LogError(
                        "Cannot update status - health information request not found | TransactionId: {TransactionId}",
                        transactionId);
                    return;
                }

                request.Status = "ERROR";
                request.ErrorDetails = errorDetails;
                await UpdateHealthInformationRequestAsync(request);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error updating status to ERROR | TransactionId: {TransactionId}",
                    transactionId);
                throw;
            }
        }

        private HealthInformationRequestEntity MapToEntity(SqlDataReader reader)
        {
            return new HealthInformationRequestEntity
            {
                Id = reader.GetInt64(0),
                RequestId = reader.GetString(1),
                ConsentId = reader.GetString(2),
                DateRangeFrom = reader.GetDateTime(3),
                DateRangeTo = reader.GetDateTime(4),
                DataPushUrl = reader.GetString(5),
                CryptoAlgorithm = reader.IsDBNull(6) ? null : reader.GetString(6),
                Curve = reader.IsDBNull(7) ? null : reader.GetString(7),
                DhPublicKey = reader.IsDBNull(8) ? null : reader.GetString(8),
                Nonce = reader.IsDBNull(9) ? null : reader.GetString(9),
                Status = reader.GetString(10),
                ReceivedAtUtc = reader.GetDateTime(11),
                AcknowledgedAtUtc = reader.IsDBNull(12) ? null : reader.GetDateTime(12),
                PushedAtUtc = reader.IsDBNull(13) ? null : reader.GetDateTime(13),
                RequestPayload = reader.IsDBNull(14) ? null : reader.GetString(14),
                ErrorDetails = reader.IsDBNull(15) ? null : reader.GetString(15)
            };
        }
    }
}
