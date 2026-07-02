using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Data.Repositories.Interfaces
{
    public interface IHealthDataRepository
    {
        Task<List<DiagnosticReportEntity>> GetDiagnosticLabReportsRepoAsync(
            string mrNo,
            DateTime fromDate,
            DateTime toDate);
        Task<PatientEntity?> GetPatinetDetailsRepoDetails(string abhaAddress);
    }
}
