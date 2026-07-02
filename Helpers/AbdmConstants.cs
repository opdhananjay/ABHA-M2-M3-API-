namespace WEBABDMM2API.Helpers;

/// <summary>
/// Central constants for ABDM middleware operations.
/// </summary>
public static class AbdmConstants
{
    // Callback types for audit logging
    public const string CallbackLinkToken = "HIP_LINK_TOKEN";
    public const string CallbackCareContextLink = "HIP_CARE_CONTEXT_LINK";
    public const string CallbackNotifyCareContext = "HIP_NOTIFY_CARE_CONTEXT";
    public const string CallbackSmsNotification = "HIP_SMS_NOTIFICATION";
    public const string CallbackDiscovery = "USER_DISCOVERY";
    public const string CallbackOnDiscover = "USER_ON_DISCOVER";
    public const string CallbackOnInit = "USER_ON_INIT";
    public const string CallbackLinkInit = "USER_LINK_INIT";
    public const string CallbackLinkConfirm = "USER_LINK_CONFIRM";
    public const string CallbackOnConfirm = "USER_ON_CONFIRM";
    public const string CallbackConsentNotify = "DATA_CONSENT_NOTIFY";
    public const string CallbackConsentOnNotify = "CONSENT_HIP_ON_NOTIFY";
    public const string CallbackHealthInfoRequest = "DATA_HEALTH_INFO_REQUEST";
    public const string CallbackProfileShare = "SCAN_PROFILE_SHARE";
    public const string CallbackProfileOnShare = "SCAN_PROFILE_ON_SHARE";

    // Status values
    public const string StatusSuccess = "SUCCESS";
    public const string StatusFailed = "FAILED";
    public const string StatusPending = "PENDING";

    // HTTP header keys for ABDM communication
    public const string HeaderRequestId = "REQUEST-ID";
    public const string HeaderTimestamp = "TIMESTAMP";
    public const string HeaderXCmId = "X-CM-ID";
    public const string HeaderAuthorization = "Authorization";
    public const string HeaderXHipId = "X-HIP-ID";

    // Link token validity duration (configurable via settings in production)
    public static readonly TimeSpan DefaultLinkTokenValidity = TimeSpan.FromMinutes(30);
}
