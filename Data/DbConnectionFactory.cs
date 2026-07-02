using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using WEBABDMM2API.Data.Interfaces;
using WEBABDMM2API.Models.Configuration;

namespace WEBABDMM2API.Data;

/// <summary>
/// Creates SQL Server connections using ADO.NET with configured connection string.
/// Implements IDisposable pattern is NOT needed here — callers own connection lifetime.
/// </summary>
public sealed class DbConnectionFactory : IDbConnectionFactory
{
    private readonly DatabaseSettings _settings;

    public DbConnectionFactory(IOptions<DatabaseSettings> settings)
    {
        ArgumentNullException.ThrowIfNull(settings?.Value);
        _settings = settings.Value;

        if (string.IsNullOrWhiteSpace(_settings.ConnectionString))
        {
            throw new InvalidOperationException("Database connection string is not configured.");
        }
    }

    public IDbConnection CreateConnection()
    {
        var connection = new SqlConnection(_settings.ConnectionString);
        return connection;
    }
}
