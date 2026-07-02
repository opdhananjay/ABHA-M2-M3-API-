namespace WEBABDMM2API.Models.Entities
{
    public class PatientHealthDataModel
    {
        public PatientEntity? Patient { get; set; }

        public List<DiagnosticReportEntity> DiagnosticReports { get; set; } = [];

        //public List<MedicationRequestEntity> Prescriptions { get; set; } = [];

        //public List<EncounterEntity> Encounters { get; set; } = [];

        //public List<DocumentReferenceEntity> Documents { get; set; } = [];

        //public List<ObservationEntity> Observations { get; set; } = [];

        //public List<ImmunizationEntity> Immunizations { get; set; } = [];

        //public List<DiagnosticImageEntity> DiagnosticImages { get; set; } = [];
    }
}
