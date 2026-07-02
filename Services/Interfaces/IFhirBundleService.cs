using WEBABDMM2API.Models.Entities;

namespace WEBABDMM2API.Services.Interfaces
{
    public interface IFhirBundleService
    {
        Task<FhirBundle> prepareFhirBundleJson(PatientHealthDataModel patientHealthDataModel);
    }
}
