using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Services.Interfaces
{
    public interface IHealthDataService
    {
        // Main Function Based on HI Type that function is going to return data
        Task<PatientHealthDataModel> PrepareHealthDataMain(string strHITypes, string abhaAddress, DateTime fromDate, DateTime toDate);
    }
}
