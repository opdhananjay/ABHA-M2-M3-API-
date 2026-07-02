namespace WEBABDMM2API.Models.Entities
{
    public sealed class PatientEntity
    {
        public string PatientId { get; set; } = string.Empty; // MRNO 
        public string PatientName { get; set; } = string.Empty;
        public string AbhaAddress { get; set; } = string.Empty;
        public string? AbhaNumber { get; set; }
        public string? MobileNumber { get; set; }
        public string? Gender { get; set; }
        public string? DateOfBirth { get; set; }
        public int? YearOfBirth { get; set; }
    }
}
