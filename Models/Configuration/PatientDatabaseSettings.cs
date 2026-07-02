namespace WEBABDMM2API.Models.Configuration;

/// <summary>
/// Patient data database connection settings (external database with MSTPATINDX, LABRESULTHD, etc.).
/// Bound from appsettings.json under "PatientDatabase" section.
/// </summary>
public sealed class PatientDatabaseSettings
{
    public const string SectionName = "PatientDatabase";

    public string ConnectionString { get; set; } = string.Empty;
    public int CommandTimeoutSeconds { get; set; } = 30;
}
