namespace WEBABDMM2API.Models.Response;

/// <summary>
/// Callback response for link token generation.
/// </summary>
public sealed class LinkTokenCallbackResponse
{
    public string AbhaAddress { get; set; } = string.Empty;

    public string? LinkToken { get; set; }

    public LinkTokenError? Error { get; set; }

    public LinkTokenResponseDetails Response { get; set; } = new();
}

public sealed class LinkTokenResponseDetails
{
    public string RequestId { get; set; } = string.Empty;
}

public sealed class LinkTokenError
{
    public string Code { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}

/// <summary>
/// Callback response for linking care context.
/// </summary>
public sealed class CareContextCallbackResponse
{
    public string AbhaAddress { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public CareContextResponseDetails Response { get; set; } = new();

    public CareContextErrorResponse? Error { get; set; }
}

public sealed class CareContextResponseDetails
{
    public string RequestId { get; set; } = string.Empty;
}

public sealed class CareContextErrorResponse
{
    public string Code { get; set; } = string.Empty;

    public string Message { get; set; } = string.Empty;
}
/// <summary>
/// Callback response for care context update notification.
/// </summary>
public sealed class NotifyCareContextCallbackResponse
{
    public string? RequestId { get; set; } = string.Empty;
    public string? Timestamp { get; set; } = string.Empty;
    public CareContextErrorResponse? Error { get; set; }
    public NotifyAcknowledgement? Acknowledgement { get; set; }
    public CareContextResponseDetails? Response { get; set; }
}

public sealed class NotifyAcknowledgement
{
    public string Status { get; set; } = string.Empty;
}

/// <summary>
/// Callback response for SMS notification.
/// </summary>
public sealed class SmsNotificationCallbackResponse
{
    public string Status { get; set; }
        = string.Empty;

    public SmsNotificationErrorResponse? Error { get; set; }

    public SmsNotificationResponseDetails Response { get; set; }
        = new();
}

public sealed class SmsNotificationResponseDetails
{
    public string RequestId { get; set; }
        = string.Empty;
}

public sealed class SmsNotificationErrorResponse
{
    public string Code { get; set; }
        = string.Empty;

    public string Message { get; set; }
        = string.Empty;
}




/// <summary>
/// Response for get all patient links.
/// </summary>
public sealed class PatientLinksResponse
{
    public string RequestId { get; set; } = string.Empty;
    public string Timestamp { get; set; } = string.Empty;
    public PatientLinksResult? Patient { get; set; }
}

public sealed class PatientLinksResult
{
    public string Id { get; set; } = string.Empty;
    public List<LinkDetail> Links { get; set; } = [];
}

public sealed class LinkDetail
{
    public string HipId { get; set; } = string.Empty;
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Display { get; set; } = string.Empty;
    public List<LinkedCareContext> CareContexts { get; set; } = [];
}

public sealed class LinkedCareContext
{
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Display { get; set; } = string.Empty;
}
