using Serilog.Core;
using System.Text.Json;
using System.Text.Json.Serialization;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Logging;
using WEBABDMM2API.Models.Entities;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Services.Implementations
{
    public class HealthDataService: IHealthDataService
    {
        // fetch all data of patinetn and pass to fhir bundle service so there we can prepare data 

        // FOR Summary : 
        //     - LABRESULTHD  => LAB
        //     - DDTRANHD => PRESCRIPTION
        //     - DDADVICE => RX(MEDINICE).
        // FOR DETAILS:    
        //    - LABRESULTHD  , LABRESULTDT , LABTESTMAST
        //    - DDTRANHD , DD
        //    - DDADVICE => DOSAGE , FREQ , MEDICE , (OP)
        //    - TREAMENTSHEETDT => DOSAGE , FREQ , MEDICE , (IP)

        private readonly IAppLogger _logger;
        private readonly IHealthDataRepository _healthDataRepository;
        public HealthDataService(
             IAppLogger logger,
             IHealthDataRepository healthDataRepository)
        {
            _logger = logger;
            _healthDataRepository = healthDataRepository;
        }

        // Main Function Based on HI Type that function is going to return data 
        public async Task<PatientHealthDataModel> PrepareHealthDataMain(string strHITypes,string abhaAddress, DateTime fromDate, DateTime toDate)
        {
            //DiagnosticReport
            //Prescription
            //OPConsultation
            //DischargeSummary
            //HealthDocumentRecord
            //WellnessRecord
            //ImmunizationRecord
            //DiagnosticImage
            //PatientProfile

            List<string> hiTypes = JsonSerializer.Deserialize<List<string>>(strHITypes) ?? []; // Extracting  

            var result = new PatientHealthDataModel();

            result.Patient = await _healthDataRepository.GetPatinetDetailsRepoDetails(abhaAddress);

            if(result.Patient != null)
            {
                result.DiagnosticReports = await _healthDataRepository.GetDiagnosticLabReportsRepoAsync(result.Patient.PatientId, fromDate,toDate);
            }
            
            return result;
        }




    }
}
