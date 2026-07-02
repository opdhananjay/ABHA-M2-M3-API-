using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using WEBABDMM2API.Data.Interfaces;
using WEBABDMM2API.Models.Configuration;

namespace WEBABDMM2API.Data;

/// <summary>
/// Creates SQL Server connections to the external patient data database (AIDEVDBNEW).
/// This factory is used for accessing patient records, lab results, and other clinical data
/// that exists in a separate database from the main ABDM middleware database.
/// </summary>
public sealed class PatientDbConnectionFactory : IDbConnectionFactory
{
    private readonly PatientDatabaseSettings _settings;

    public PatientDbConnectionFactory(IOptions<PatientDatabaseSettings> settings)
    {
        ArgumentNullException.ThrowIfNull(settings?.Value);
        _settings = settings.Value;

        if (string.IsNullOrWhiteSpace(_settings.ConnectionString))
        {
            throw new InvalidOperationException("Patient database connection string is not configured.");
        }
    }

    public IDbConnection CreateConnection()
    {
        var connection = new SqlConnection(_settings.ConnectionString);
        return connection;
    }
}
