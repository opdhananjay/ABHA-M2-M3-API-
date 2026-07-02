namespace WEBABDMM2API.Models.Configuration;

/// <summary>
/// Database connection settings bound from appsettings.json.
/// </summary>
public sealed class DatabaseSettings
{
    public const string SectionName = "Database";

    public string ConnectionString { get; set; } = string.Empty;
    public int CommandTimeoutSeconds { get; set; } = 30;
}
