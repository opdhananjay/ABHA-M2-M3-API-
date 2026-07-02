using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace WEBABDMM2API.Models.Request;

/// <summary>
/// Data push request for 6.3.5 - HIP calling data push URL to HIU
/// API: POST /api-hiu/data/notification
/// This request contains encrypted health information records for the HIU.
/// </summary>
public sealed class HealthDataPushRequest
{
    [JsonPropertyName("pageNumber")]
    [Required]
    public int PageNumber { get; set; }

    [JsonPropertyName("pageCount")]
    [Required]
    public int PageCount { get; set; }

    [JsonPropertyName("transactionId")]
    [Required]
    public string TransactionId { get; set; } = string.Empty;

    [JsonPropertyName("entries")]
    [Required]
    public List<HealthDataPushEntry> Entries { get; set; } = [];

    [JsonPropertyName("keyMaterial")]
    [Required]
    public KeyMaterial? KeyMaterial { get; set; }
}

/// <summary>
/// Individual encrypted health data entry in the push request.
/// </summary>
public sealed class HealthDataPushEntry
{
    [JsonPropertyName("content")]
    [Required]
    public string Content { get; set; } = string.Empty; // Encrypted FHIR bundle content

    [JsonPropertyName("media")]
    [Required]
    public string Media { get; set; } = "application/fhir+json"; // Media type (always FHIR JSON)

    [JsonPropertyName("checksum")]
    [Required]
    public string Checksum { get; set; } = string.Empty; // SHA-256 checksum of content

    [JsonPropertyName("careContextReference")]
    [Required]
    public string CareContextReference { get; set; } = string.Empty; // Reference to care context
}

/// <summary>
/// Response from HIU for data push request (202 Accepted).
/// </summary>
public sealed class HealthDataPushResponse
{
    [JsonPropertyName("transactionId")]
    public string TransactionId { get; set; } = string.Empty;

    [JsonPropertyName("response")]
    public ResponseDetail? Response { get; set; }
}

public sealed class ResponseDetail
{
    [JsonPropertyName("requestId")]
    public string RequestId { get; set; } = string.Empty;
}
