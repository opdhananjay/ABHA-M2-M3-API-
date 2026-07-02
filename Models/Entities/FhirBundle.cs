namespace WEBABDMM2API.Models.Entities
{
    public class FhirBundle
    {
        public string ResourceType { get; set; } = "Bundle";
        public string Type { get; set; } = "collection";
        public string Id { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; }
        public List<FhirBundleEntry> Entry { get; set; } = [];
    }
}
