namespace WEBABDMM2API.Models.Response;

/// <summary>
/// Callback response for profile share.
/// </summary>
public sealed class ProfileShareCallbackResponse
{
    public string RequestId { get; set; } = string.Empty;
    public string Timestamp { get; set; } = string.Empty;
    public string? Error { get; set; }
    public ProfileShareAcknowledgement? Acknowledgement { get; set; }
}

public sealed class ProfileShareAcknowledgement
{
    public string Status { get; set; } = string.Empty;
    public string AbhaAddress { get; set; } = string.Empty;
}

/// <summary>
/// Callback response for profile on-share.
/// </summary>
public sealed class ProfileOnShareCallbackResponse
{
    public string RequestId { get; set; } = string.Empty;
    public string Timestamp { get; set; } = string.Empty;
    public string? Error { get; set; }
    public ProfileOnShareAcknowledgement? Acknowledgement { get; set; }
}

public sealed class ProfileOnShareAcknowledgement
{
    public string Status { get; set; } = string.Empty;
}
