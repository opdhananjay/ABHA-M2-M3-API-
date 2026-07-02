using System.Text.Json.Serialization;

namespace WEBABDMM2API.Models.Response;

/// <summary>
/// Response for HIP notify consent callback.
/// Status: 202 Accepted
/// </summary>
public sealed class ConsentHipNotifyResponse
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = "202 Accepted";

    [JsonPropertyName("message")]
    public string Message { get; set; } = "Consent notification received successfully";
}

/// <summary>
/// Response for HIP on-notify consent response.
/// Status: 202 Accepted
/// </summary>
public sealed class ConsentHipOnNotifyResponse
{
    [JsonPropertyName("status")]
    public string Status { get; set; } = "202 Accepted";

    [JsonPropertyName("message")]
    public string Message { get; set; } = "Consent response acknowledged successfully";
}
