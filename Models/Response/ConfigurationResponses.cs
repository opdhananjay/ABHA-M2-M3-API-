using System.Text.Json;

namespace WEBABDMM2API.Models.Response;

/// <summary>
/// Response for bridge configuration operations.
/// </summary>
public sealed class BridgeConfigurationResponse
{
    public string? BridgeId { get; set; } = string.Empty;
    public string? Url { get; set; } = string.Empty;
    public string? Status { get; set; } = string.Empty;
}

/// <summary>
/// Response for finding services by bridge ID.
/// </summary>
//public sealed class BridgeServicesResponse
//{
//    public string BridgeId { get; set; } = string.Empty;
//    public List<BridgeServiceDetail> Services { get; set; } = [];
//}

public sealed class BridgeByServicesIdResponse
{
    public int Id { get; set; }

    public string BridgeId { get; set; } = string.Empty;

    public string ServiceId { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public bool IsHip { get; set; }

    public bool? IsHiu { get; set; }

    public bool? IsPhr { get; set; }

    public JsonElement? Endpoints { get; set; }

    public bool Active { get; set; }

    public string RegisterTime { get; set; }

    public string DateCreated { get; set; }

    public string DateModified { get; set; }
}

public sealed class BridgeServiceDetail
{
    public string ServiceId { get; set; } = string.Empty;
    public string ServiceName { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public bool Active { get; set; }
}

public sealed class ServicesByBridgeIdResponse
{
    public BridgeDetail Bridge { get; set; } = new();

    public List<ServiceDetail> Services { get; set; } = new();
}

public sealed class BridgeDetail
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Url { get; set; } = string.Empty;

    public bool Active { get; set; }

    public bool Blocklisted { get; set; }
}

public sealed class ServiceDetail
{
    public string Id { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public List<string> Types { get; set; } = new();

    public ServiceEndpoints Endpoints { get; set; } = new();

    public bool Active { get; set; }
}

public sealed class ServiceEndpoints
{
    public List<object> HipEndpoints { get; set; } = new();

    public List<object> HiuEndpoints { get; set; } = new();

    public List<object> HealthLockerEndpoints { get; set; } = new();
}