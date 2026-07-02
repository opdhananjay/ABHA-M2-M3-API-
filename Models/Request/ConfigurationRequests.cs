using System.ComponentModel.DataAnnotations;

namespace WEBABDMM2API.Models.Request;

/// <summary>
/// Request body to update a bridge URL in ABDM Gateway.
/// </summary>
public sealed class UpdateBridgeUrlRequest
{
    [Required]
    public string Url { get; set; } = string.Empty;
}

/// <summary>
/// Request to find a bridge by service identifier.
/// </summary>
public sealed class FindBridgeByServiceIdRequest
{
    [Required]
    public string ServiceId { get; set; } = string.Empty;
}

/// <summary>
/// Request to find services registered under a bridge.
/// </summary>
public sealed class FindServicesByBridgeIdRequest
{
    [Required]
    public string BridgeId { get; set; } = string.Empty;
}
