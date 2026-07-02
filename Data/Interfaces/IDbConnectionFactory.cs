using System.Data;

namespace WEBABDMM2API.Data.Interfaces;

/// <summary>
/// Factory for creating ADO.NET database connections.
/// Abstracts connection creation for testability and consistent configuration.
/// </summary>
public interface IDbConnectionFactory
{
    IDbConnection CreateConnection();
}
