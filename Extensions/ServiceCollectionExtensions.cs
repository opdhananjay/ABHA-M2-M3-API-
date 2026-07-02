using WEBABDMM2API.Data;
using WEBABDMM2API.Data.Interfaces;
using WEBABDMM2API.Data.Repositories.Implementations;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Logging;
using WEBABDMM2API.Middleware;
using WEBABDMM2API.Models.Configuration;
using WEBABDMM2API.Services.Implementations;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Extensions;

/// <summary>
/// Extension methods for IServiceCollection to register all application dependencies.
/// </summary>
public static class ServiceCollectionExtensions
{
    /// <summary>
    /// Registers all ABDM middleware services, repositories, and infrastructure.
    /// </summary>
    public static IServiceCollection AddAbdmMiddlewareServices(this IServiceCollection services, IConfiguration configuration)
    {
        // Bind configuration sections
        services.Configure<AbdmGatewaySettings>(configuration.GetSection(AbdmGatewaySettings.SectionName));
        services.Configure<DatabaseSettings>(configuration.GetSection(DatabaseSettings.SectionName));
        services.Configure<PatientDatabaseSettings>(configuration.GetSection(PatientDatabaseSettings.SectionName));

        // Register AbdmGatewaySettings as singleton for direct injection (required by HiuConsentService)
        var abdmSettings = configuration.GetSection(AbdmGatewaySettings.SectionName).Get<AbdmGatewaySettings>() ?? new AbdmGatewaySettings();
        services.AddSingleton(abdmSettings);

        // Register the delegating handler that injects REQUEST-ID, TIMESTAMP, X-CM-ID
        services.AddTransient<AbdmHeaderHandler>();

        // Register HTTP client for ABDM Gateway with common header handler
        services.AddHttpClient("AbdmGateway", client =>
        {
            client.BaseAddress = new Uri(abdmSettings.BaseUrl ?? "https://dev.abdm.gov.in");
            client.Timeout = TimeSpan.FromSeconds(abdmSettings.TimeoutSeconds);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
        })
        .AddHttpMessageHandler<AbdmHeaderHandler>();

        // Register data layer
        services.AddSingleton<IDbConnectionFactory, DbConnectionFactory>();
        // Register patient database connection factory (for accessing AIDEVDBNEW patient records)
        services.AddSingleton<PatientDbConnectionFactory>();

        // Register repositories (scoped — one per request)
        services.AddScoped<IWorkflowTransactionRepository, WorkflowTransactionRepository>();
        services.AddScoped<ICallbackLogRepository, CallbackLogRepository>();
        services.AddScoped<ISessionTokenRepository, SessionTokenRepository>();
        services.AddScoped<IOpenIdConfigurationRepository, OpenIdConfigurationRepository>();
        services.AddScoped<IKeycloakCertificateRepository, KeycloakCertificateRepository>();
        services.AddScoped<IHealthInformationRequestRepository, HealthInformationRequestRepository>();
        services.AddScoped<IHealthDataRepository, HealthDataRepository>();  // To Prepare Health Data
        services.AddScoped<IHiuConsentRepository, HiuConsentRepository>();  // M3 HIU Consent

        // Register services
        // AuthorizationService must be Singleton to maintain in-memory token cache across requests
        services.AddScoped<IAuthorizationService, AuthorizationService>();
        services.AddScoped<IBridgeConfigurationService, BridgeConfigurationService>();
        services.AddScoped<IHipInitiateService, HipInitiateService>();
        services.AddScoped<IUserInitiateService, UserInitiateService>();
        services.AddScoped<IDataFlowService, DataFlowService>();
        services.AddScoped<IScanAndProfileShareService, ScanAndProfileShareService>();
        services.AddScoped<ILinkAndShareDocumentService, LinkAndShareDocumentService>();
        // Add the repository to the dependency injection container
        services.AddScoped<ILinkedCareContextRepository, LinkedCareContextRepository>();
        services.AddScoped<IUserInitiateCallbackService, UserInitiateCallbackService>();
        services.AddScoped<IUserInitiatedTransactionRepository, UserInitiatedTransactionRepository>();
        services.AddScoped<IConsentGrantRepository, ConsentGrantRepository>();
        services.AddScoped<IConsentGrantService, ConsentGrantService>();
        services.AddScoped<IFhirBundleService, FhirBundleService>();
        services.AddScoped<IHealthDataService, HealthDataService>();
        services.AddScoped<IEncryptionService, EncryptionService>();
        services.AddScoped<IHealthDataPushService, HealthDataPushService>();
        services.AddScoped<IHealthInformationNotifyService, HealthInformationNotifyService>();
        services.AddScoped<IHiuConsentService, HiuConsentService>();  // M3 HIU Consent Service
        // Register logging
        services.AddSingleton<IAppLogger, AppLogger>();


        return services;
    }
}
