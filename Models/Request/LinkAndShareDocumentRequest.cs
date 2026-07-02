using System.ComponentModel.DataAnnotations;

namespace WEBABDMM2API.Models.Request;

/// <summary>
/// Main API request to link and share a health document via ABDM.
/// </summary>
public sealed class LinkAndShareDocumentRequest
{
    [Required(ErrorMessage = "ABHA address is required.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "ABHA address must be between 3 and 100 characters.")]
    [RegularExpression(@"^[a-zA-Z0-9._@\-]+$", ErrorMessage = "ABHA address contains invalid characters.")]
    public string AbhaAddress { get; set; } = string.Empty;

    [Required(ErrorMessage = "Patient reference is required.")]
    [StringLength(200, ErrorMessage = "Patient reference must not exceed 200 characters.")]
    public string PatientReference { get; set; } = string.Empty;

    [Required(ErrorMessage = "Patient display name is required.")]
    [StringLength(200, ErrorMessage = "Patient display name must not exceed 200 characters.")]
    public string PatientDisplay { get; set; } = string.Empty;

    [Required(ErrorMessage = "Care context reference is required.")]
    [StringLength(200, ErrorMessage = "Care context reference must not exceed 200 characters.")]
    public string CareContextReference { get; set; } = string.Empty;

    [Required(ErrorMessage = "Care context display is required.")]
    [StringLength(500, ErrorMessage = "Care context display must not exceed 500 characters.")]
    public string CareContextDisplay { get; set; } = string.Empty;

    [Required(ErrorMessage = "HIP ID is required.")]
    [StringLength(100, ErrorMessage = "HIP ID must not exceed 100 characters.")]
    public string HipId { get; set; } = string.Empty;

    [StringLength(2000, ErrorMessage = "Document data must not exceed 2000 characters.")]
    public string? DocumentData { get; set; }
}
