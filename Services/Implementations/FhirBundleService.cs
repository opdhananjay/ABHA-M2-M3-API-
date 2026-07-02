using WEBABDMM2API.Logging;
using WEBABDMM2API.Models.Entities;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Services.Implementations
{
    public class FhirBundleService: IFhirBundleService
    {
        // prepare FHIR bundle for 6.3.5 data push or common code for handling FHIR bundles across different workflows

        private readonly IAppLogger _logger;

        public FhirBundleService(IAppLogger logger)
        {
            _logger = logger;
        }

        public async Task<FhirBundle> prepareFhirBundleJson(PatientHealthDataModel patientHealthDataModel)
        {
            try
            {
                // Validate input
                if (patientHealthDataModel is null)
                {
                    _logger.LogError("PatientHealthDataModel is null in prepareFhirBundleJson");
                    throw new ArgumentNullException(nameof(patientHealthDataModel), "PatientHealthDataModel cannot be null");
                }

                if (patientHealthDataModel.Patient is null)
                {
                    _logger.LogError("Patient object is null in PatientHealthDataModel");
                    throw new InvalidOperationException("Patient data is required to prepare FHIR bundle");
                }

                var bundle = new FhirBundle
                {
                    Id = Guid.NewGuid().ToString(),
                    Timestamp = DateTime.UtcNow
                };

                _logger.LogInformation(
                    "Starting FHIR bundle preparation | PatientId: {PatientId} | AbhaAddress: {AbhaAddress}",
                    patientHealthDataModel.Patient.PatientId,
                    patientHealthDataModel.Patient.AbhaAddress);

                // Patient Entry Object 
                var patientResource = new FhirBundleEntry
                {
                    Resource = new
                    {
                        resourceType = "Patient",
                        id = patientHealthDataModel.Patient.PatientId,
                        identifier = new[] 
                        {
                            new
                            {
                                system =  "https://abdm.gov.in",
                                value = patientHealthDataModel.Patient.AbhaAddress
                            }
                        },
                        name = new[]
                        {
                            new
                            {
                                use = "official",
                                text = patientHealthDataModel.Patient.PatientName
                            }
                        },
                        gender = patientHealthDataModel.Patient.Gender,
                        birthDate = patientHealthDataModel.Patient.DateOfBirth,
                        telecom = new[]
                        {
                            new 
                            {
                                system = "phone",
                                value = patientHealthDataModel.Patient.MobileNumber
                            }    
                        }
                    }
                };

                bundle.Entry.Add(patientResource);

                // Add diagnostic reports if available
                if (patientHealthDataModel.DiagnosticReports != null && patientHealthDataModel.DiagnosticReports.Count > 0)
                {
                    _logger.LogInformation(
                        "Adding {DiagnosticReportCount} diagnostic reports to FHIR bundle",
                        patientHealthDataModel.DiagnosticReports.Count);

                    foreach (DiagnosticReportEntity report in patientHealthDataModel.DiagnosticReports)
                    {
                        var LabReports = new FhirBundleEntry
                        {
                            Resource = new
                            {
                                Id = report.ReportId,
                                Status = "final",
                                Code = new FhirCodeableConcept
                                {
                                    Text = report.TestName
                                },
                                Subject = new FhirReference
                                {
                                    Reference = $"Patient/{patientHealthDataModel.Patient.PatientId}"
                                },
                                Issued = report.IssuedAtUtc,
                                Conclusion = report.Conclusion
                            }
                        };

                        bundle.Entry.Add(LabReports);
                    }
                }
                else
                {
                    _logger.LogWarning("No diagnostic reports found in patient health data");
                }

                // =====================================
                // TODO : Prescription
                // =====================================

                // foreach(var prescription in patientHealthDataModel.Prescriptions)
                // {
                //      bundle.Entry.Add(...);
                // }

                // =====================================
                // TODO : OP Consultation
                // =====================================

                // foreach(var encounter in patientHealthDataModel.Encounters)
                // {
                //      bundle.Entry.Add(...);
                // }

                // =====================================
                // TODO : Discharge Summary
                // =====================================

                // foreach(var discharge in patientHealthDataModel.DischargeSummaries)
                // {
                //      bundle.Entry.Add(...);
                // }

                // =====================================
                // TODO : Health Document Record
                // =====================================

                // foreach(var document in patientHealthDataModel.Documents)
                // {
                //      bundle.Entry.Add(...);
                // }

                // =====================================
                // TODO : Wellness Record
                // =====================================

                // =====================================
                // TODO : Immunization Record
                // =====================================

                // =====================================
                // TODO : Diagnostic Image
                // =====================================

                _logger.LogInformation(
                    "FHIR bundle prepared successfully | BundleId: {BundleId} | EntryCount: {EntryCount}",
                    bundle.Id,
                    bundle.Entry.Count);

                return await Task.FromResult(bundle);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error preparing FHIR bundle");
                throw;
            }
        }





    }
}
