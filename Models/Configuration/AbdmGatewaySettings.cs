namespace WEBABDMM2API.Models.Configuration;

/// <summary>
/// Strongly-typed settings for the ABDM Gateway connection.
/// All endpoint URLs are configurable via appsettings.json.
/// </summary>
public sealed class AbdmGatewaySettings
{
    public const string SectionName = "AbdmGateway";

    public string BaseUrl { get; set; } = string.Empty;
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string GrantType { get; set; } = "client_credentials";
    public string XCmId { get; set; } = string.Empty;
    public string XHipId { get; set; } = string.Empty;
    public string XHiuId { get; set; } = string.Empty;
    public string CallbackBaseUrl { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 30;
    public int TokenCacheBufferSeconds { get; set; } = 60;

    public AbdmEndpoints Endpoints { get; set; } = new();
}

/// <summary>
/// Individual ABDM API endpoint paths (relative to BaseUrl).
/// </summary>
public sealed class AbdmEndpoints
{
    // Authorization
    public string SessionToken { get; set; } = string.Empty;
    public string OpenIdConfiguration { get; set; } = string.Empty;
    public string KeycloakCertificate { get; set; } = string.Empty;

    // Configuration
    public string UpdateBridgeUrl { get; set; } = string.Empty;
    public string FindBridgeByServiceId { get; set; } = string.Empty;
    public string FindServicesByBridgeId { get; set; } = string.Empty;

    // HIP Initiate
    public string LinkTokenGeneration { get; set; } = string.Empty;
    public string LinkCareContext { get; set; } = string.Empty;
    public string GetAllPatientLinks { get; set; } = string.Empty;
    public string NotifyCareContextUpdate { get; set; } = string.Empty;
    public string SmsNotification { get; set; } = string.Empty;

    // User Initiate
    public string PatientDiscovery { get; set; } = string.Empty;
    public string DiscoveryResponse { get; set; } = string.Empty;
    public string LinkInit { get; set; } = string.Empty;
    public string LinkInitResponse { get; set; } = string.Empty;
    public string LinkConfirm { get; set; } = string.Empty;
    public string LinkConfirmResponse { get; set; } = string.Empty;

    // Data Flow
    public string ConsentOnNotify { get; set; } = string.Empty;
    public string ConsentNotify { get; set; } = string.Empty;
    public string HealthInformationRequest { get; set; } = string.Empty;
    public string DataPush { get; set; } = string.Empty;
    public string HealthInformationNotify { get; set; } = string.Empty;
    public string HealthInfoOnRequest { get; set; } = string.Empty;

    // Scan and Profile Share
    public string ProfileShare { get; set; } = string.Empty;
    public string ProfileOnShare { get; set; } = string.Empty;

    // HIU Initiate 
    public string ConsentInitUrl { get; set; } = string.Empty;
    public string ConsentOnNotifyHIU { get; set; } = string.Empty;
}
