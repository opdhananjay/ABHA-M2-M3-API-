namespace WEBABDMM2API.Models.Entities
{
    public class DiagnosticReportEntity
    {
        // FHIR DiagnosticReport.id
        public string ReportId { get; set; } = string.Empty;

        // Used for subject.reference
        public string PatientId { get; set; } = string.Empty;

        // FHIR code.text
        public string TestName { get; set; } = string.Empty;

        // FHIR status
        public string Status { get; set; } = "final";

        // FHIR issued
        public DateTime IssuedAtUtc { get; set; }

        // FHIR conclusion
        public string? Conclusion { get; set; }

        // Optional - if you want to show actual values
        public string? ResultValue { get; set; }

        // Optional - e.g. mg/dL
        public string? Unit { get; set; }

        // Optional - Normal Range
        public string? ReferenceRange { get; set; }

        // Internal Tracking
        public DateTime CreatedAtUtc { get; set; }
    }
}
