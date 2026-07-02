using Microsoft.Data.SqlClient;
using System.Data;
using WEBABDMM2API.Data.Interfaces;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Implementations
{
    public class ConsentGrantRepository: IConsentGrantRepository
    {
        private readonly IDbConnectionFactory _connectionFactory;
        private readonly ILogger<ConsentGrantRepository> _logger;

        public ConsentGrantRepository(
            IDbConnectionFactory connectionFactory,
            ILogger<ConsentGrantRepository> logger)
        {
            _connectionFactory = connectionFactory;
            _logger = logger;
        }


        // Create InsertConsentGrantAsync method to insert a new consent grant record into the database
        public async Task<long> InsertConsentGrantAsync(ConsentGrantEntity entity)
        {
            const string sql = @"
                    INSERT INTO ConsentGrants
                    (
                        ConsentId,
                        RequestId,
                        PatientAbhaAddress,
                        HipId,
                        HiuId,
                        Status,
                        PurposeCode,
                        PurposeText,
                        PurposeRefUri,
                        HiTypesJson,
                        AccessMode,
                        PermissionFromUtc,
                        PermissionToUtc,
                        DataEraseAtUtc,
                        FrequencyUnit,
                        FrequencyValue,
                        FrequencyRepeats,
                        Signature,
                        CreatedAtUtc,
                        UpdatedAtUtc,
                        RevokedAtUtc,
                        RequestPayload,
                        ResponsePayload
                    )
                    VALUES
                    (
                        @ConsentId,
                        @RequestId,
                        @PatientAbhaAddress,
                        @HipId,
                        @HiuId,
                        @Status,
                        @PurposeCode,
                        @PurposeText,
                        @PurposeRefUri,
                        @HiTypesJson,
                        @AccessMode,
                        @PermissionFromUtc,
                        @PermissionToUtc,
                        @DataEraseAtUtc,
                        @FrequencyUnit,
                        @FrequencyValue,
                        @FrequencyRepeats,
                        @Signature,
                        @CreatedAtUtc,
                        @UpdatedAtUtc,
                        @RevokedAtUtc,
                        @RequestPayload,
                        @ResponsePayload
                    );

                    SELECT CAST(SCOPE_IDENTITY() AS BIGINT);";

            using var connection = _connectionFactory.CreateConnection();
            using var command = connection.CreateCommand();

            command.CommandText = sql;

            AddParameter(command, "@ConsentId", DbType.String, entity.ConsentId);
            AddParameter(command, "@RequestId", DbType.String, entity.RequestId);

            AddParameter(command, "@PatientAbhaAddress", DbType.String, entity.PatientAbhaAddress);

            AddParameter(command, "@HipId", DbType.String, entity.HipId);
            AddParameter(command, "@HiuId", DbType.String, entity.HiuId);

            AddParameter(command, "@Status", DbType.String, entity.Status);

            AddParameter(command, "@PurposeCode", DbType.String, entity.PurposeCode);
            AddParameter(command, "@PurposeText", DbType.String, entity.PurposeText);
            AddParameter(command, "@PurposeRefUri", DbType.String, entity.PurposeRefUri);

            AddParameter(command, "@HiTypesJson", DbType.String, entity.HiTypesJson);

            AddParameter(command, "@AccessMode", DbType.String, entity.AccessMode);

            AddParameter(command, "@PermissionFromUtc", DbType.DateTime2, entity.PermissionFromUtc);
            AddParameter(command, "@PermissionToUtc", DbType.DateTime2, entity.PermissionToUtc);

            AddParameter(command, "@DataEraseAtUtc", DbType.DateTime2, entity.DataEraseAtUtc);

            AddParameter(command, "@FrequencyUnit", DbType.String, entity.FrequencyUnit);
            AddParameter(command, "@FrequencyValue", DbType.Int32, entity.FrequencyValue);
            AddParameter(command, "@FrequencyRepeats", DbType.Int32, entity.FrequencyRepeats);

            AddParameter(command, "@Signature", DbType.String, entity.Signature);

            AddParameter(command, "@CreatedAtUtc", DbType.DateTime2, entity.CreatedAtUtc);
            AddParameter(command, "@UpdatedAtUtc", DbType.DateTime2, entity.UpdatedAtUtc);
            AddParameter(command, "@RevokedAtUtc", DbType.DateTime2, entity.RevokedAtUtc);

            AddParameter(command, "@RequestPayload", DbType.String, entity.RequestPayload);
            AddParameter(command, "@ResponsePayload", DbType.String, entity.ResponsePayload);

            connection.Open();

            var result = await ExecuteScalarAsync(command);

            return Convert.ToInt64(result);
        }


        // Get Existing Consent Grant by ConsentId
        public async Task<ConsentGrantEntity?> GetConsentGrantByConsentIdAsync(string consentId)
        {
            const string sql = @"
                    SELECT TOP 1 *
                    FROM ConsentGrants
                    WHERE ConsentId = @ConsentId
                    ORDER BY CreatedAtUtc DESC";
            using var connection = _connectionFactory.CreateConnection();
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            AddParameter(command, "@ConsentId", DbType.String, consentId);
            connection.Open();
            using var reader = await ExecuteReaderAsync(command);
            if (reader.Read())
            {
                return MapToEntity(reader);
            }
            return null;
        }

        // UpdateConsentGrantAsync 
        public async Task UpdateConsentGrantAsync(ConsentGrantEntity entity)
        {
            const string sql = @"
                    UPDATE ConsentGrants
                    SET 
                        Status = @Status,
                        UpdatedAtUtc = @UpdatedAtUtc,
                        RevokedAtUtc = @RevokedAtUtc,
                        ResponsePayload = @ResponsePayload
                    WHERE Id = @Id";
            using var connection = _connectionFactory.CreateConnection();
            using var command = connection.CreateCommand();
            command.CommandText = sql;
            AddParameter(command, "@Status", DbType.String, entity.Status);
            AddParameter(command, "@UpdatedAtUtc", DbType.DateTime2, entity.UpdatedAtUtc);
            AddParameter(command, "@RevokedAtUtc", DbType.DateTime2, entity.RevokedAtUtc);
            AddParameter(command, "@ResponsePayload", DbType.String, entity.ResponsePayload);
            AddParameter(command, "@Id", DbType.Int64, entity.Id);
            connection.Open();
            await ExecuteNonQueryAsync(command);
        }


        // MapToEntity method to map data from the database to a ConsentGrantEntity object
        private static ConsentGrantEntity MapToEntity(IDataReader reader)
        {
            return new ConsentGrantEntity
            {
                Id = reader.GetInt64(reader.GetOrdinal("Id")),
                ConsentId = reader.GetString(reader.GetOrdinal("ConsentId")),
                RequestId = reader.GetString(reader.GetOrdinal("RequestId")),
                PatientAbhaAddress = reader.GetString(reader.GetOrdinal("PatientAbhaAddress")),
                HipId = reader.GetString(reader.GetOrdinal("HipId")),
                HiuId = reader.GetString(reader.GetOrdinal("HiuId")),
                Status = reader.GetString(reader.GetOrdinal("Status")),
                PurposeCode = reader.GetString(reader.GetOrdinal("PurposeCode")),
                PurposeText = reader.GetString(reader.GetOrdinal("PurposeText")),
                PurposeRefUri = reader.GetString(reader.GetOrdinal("PurposeRefUri")),
                HiTypesJson = reader.GetString(reader.GetOrdinal("HiTypesJson")),
                AccessMode = reader.GetString(reader.GetOrdinal("AccessMode")),
                PermissionFromUtc = reader.GetDateTime(reader.GetOrdinal("PermissionFromUtc")),
                PermissionToUtc = reader.GetDateTime(reader.GetOrdinal("PermissionToUtc")),
                DataEraseAtUtc = reader.IsDBNull(reader.GetOrdinal("DataEraseAtUtc")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("DataEraseAtUtc")),
                FrequencyUnit = reader.GetString(reader.GetOrdinal("FrequencyUnit")),
                FrequencyValue = reader.GetInt32(reader.GetOrdinal("FrequencyValue")),
                FrequencyRepeats = reader.GetInt32(reader.GetOrdinal("FrequencyRepeats")),
                Signature = reader.IsDBNull(reader.GetOrdinal("Signature")) ? null : reader.GetString(reader.GetOrdinal("Signature")),
                CreatedAtUtc = reader.GetDateTime(reader.GetOrdinal("CreatedAtUtc")),
                UpdatedAtUtc = reader.IsDBNull(reader.GetOrdinal("UpdatedAtUtc")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("UpdatedAtUtc")),
                RevokedAtUtc = reader.IsDBNull(reader.GetOrdinal("RevokedAtUtc")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("RevokedAtUtc")),
                RequestPayload = reader.IsDBNull(reader.GetOrdinal("RequestPayload")) ? null : reader.GetString(reader.GetOrdinal("RequestPayload")),
                ResponsePayload = reader.IsDBNull(reader.GetOrdinal("ResponsePayload")) ? null : reader.GetString(reader.GetOrdinal("ResponsePayload"))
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
}
