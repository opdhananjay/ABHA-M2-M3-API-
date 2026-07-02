using System.Diagnostics;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using WEBABDMM2API.Data.Repositories.Interfaces;
using WEBABDMM2API.Logging;
using WEBABDMM2API.Models.Configuration;
using WEBABDMM2API.Models.Entities;
using WEBABDMM2API.Models.Request;
using WEBABDMM2API.Models.Response;
using WEBABDMM2API.Services.Interfaces;

namespace WEBABDMM2API.Services.Implementations;

/// <summary>
/// Handles ABDM Gateway authorization (session tokens, OpenID config, certificates).
///
/// Token flow (three-tier):
///   1. In-memory cache (fastest — avoids I/O entirely)
///   2. Database (survives restarts, shared across instances)
///   3. ABDM Gateway API (last resort — network call)
///
/// Refresh-token handling:
///   • When the access token is expired but the refresh token is still valid,
///     the service re-authenticates (ABDM v3 sessions endpoint) and stores
///     the new pair.  The old DB row is deactivated.
///
/// Thread safety:
///   • A SemaphoreSlim(1,1) serialises token acquisition so that concurrent
///     requests don't trigger multiple ABDM calls.
///
/// OWASP / WASA:
///   • Secrets never logged — only request-IDs and expiry durations.
///   • ABDM headers (REQUEST-ID, TIMESTAMP, X-CM-ID) are injected by
///     <see cref="WEBABDMM2API.Middleware.AbdmHeaderHandler"/>.
/// </summary>
public sealed class AuthorizationService : IAuthorizationService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly AbdmGatewaySettings _settings;
    private readonly ISessionTokenRepository _sessionTokenRepository;
    private readonly IOpenIdConfigurationRepository _openIdConfigRepository;
    private readonly IKeycloakCertificateRepository _keycloakCertRepository;
    private readonly IAppLogger _logger;
    private readonly SemaphoreSlim _tokenLock = new(1, 1);

    // In-memory cache (first-level)
    private SessionTokenResponse? _cachedToken;
    private DateTime _accessTokenExpiresAtUtc = DateTime.MinValue;
    private DateTime _refreshTokenExpiresAtUtc = DateTime.MinValue;

    private OpenIdConfigurationResponse? _cachedOpenIdConfig;
    private KeycloakCertificateResponse? _cachedKeycloakCerts;

    private static readonly JsonSerializerOptions s_jsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public AuthorizationService(
        IHttpClientFactory httpClientFactory,
        IOptions<AbdmGatewaySettings> settings,
        ISessionTokenRepository sessionTokenRepository,
        IOpenIdConfigurationRepository openIdConfigRepository,
        IKeycloakCertificateRepository keycloakCertRepository,
        IAppLogger logger)
    {
        _httpClientFactory = httpClientFactory;
        _settings = settings.Value;
        _sessionTokenRepository = sessionTokenRepository;
        _openIdConfigRepository = openIdConfigRepository;
        _keycloakCertRepository = keycloakCertRepository;
        _logger = logger;
    }

    // ───────────────────────────────────────────────────────────────────────
    //  GetAccessTokenForAbdmCallAsync  (convenience for other services)
    // ───────────────────────────────────────────────────────────────────────

    public async Task<string> GetAccessTokenForAbdmCallAsync()
    {
        var tokenResponse = await GetSessionTokenAsync();
        if (!tokenResponse.Success || tokenResponse.Data is not SessionTokenResponse token)
        {
            throw new InvalidOperationException("Failed to retrieve ABDM access token.");
        }
        return token.AccessToken;
    }

    // ───────────────────────────────────────────────────────────────────────
    //  GetSessionTokenAsync  (three-tier: memory → DB → ABDM API)
    // ───────────────────────────────────────────────────────────────────────

    public async Task<ApiResponse<object>> GetSessionTokenAsync()
    {
        await _tokenLock.WaitAsync();

        try
        {
            var bufferSeconds = _settings.TokenCacheBufferSeconds;

            // Tier 1: Memory
            if (_cachedToken is not null &&
                _accessTokenExpiresAtUtc > DateTime.UtcNow.AddSeconds(bufferSeconds))
            {
                _logger.LogDebug("Returning ABDM session token from memory.");

                return new ApiResponse<object>(
                    true,
                    200,
                    "Token fetched from memory cache.",
                    _cachedToken
                );
            }

            // Tier 2: DB
            var dbToken = await _sessionTokenRepository.GetLatestActiveTokenAsync();

            if (dbToken is not null &&
                dbToken.AccessTokenExpiresAtUtc > DateTime.UtcNow.AddSeconds(bufferSeconds))
            {
                var restored = MapEntityToResponse(dbToken);

                SetMemoryCache(
                    restored,
                    dbToken.AccessTokenExpiresAtUtc,
                    dbToken.RefreshTokenExpiresAtUtc
                );

                return new ApiResponse<object>(
                    true,
                    200,
                    "Token fetched from database.",
                    restored
                );
            }

            // Tier 3: ABDM
            var freshToken = await RequestSessionTokenFromAbdmAsync();

            await _sessionTokenRepository.DeactivateAllTokensAsync();

            var now = DateTime.UtcNow;

            var entity = new SessionTokenEntity
            {
                AccessToken = freshToken.AccessToken,
                RefreshToken = freshToken.RefreshToken,
                TokenType = freshToken.TokenType,
                ExpiresIn = freshToken.ExpiresIn,
                RefreshExpiresIn = freshToken.RefreshExpiresIn,
                AccessTokenExpiresAtUtc = now.AddSeconds(freshToken.ExpiresIn),
                RefreshTokenExpiresAtUtc = now.AddSeconds(freshToken.RefreshExpiresIn),
                CreatedAtUtc = now,
                IsActive = true
            };

            await _sessionTokenRepository.InsertTokenAsync(entity);

            SetMemoryCache(
                freshToken,
                entity.AccessTokenExpiresAtUtc,
                entity.RefreshTokenExpiresAtUtc
            );

            return new ApiResponse<object>(
                true,
                200,
                "Token fetched from ABDM successfully.",
                freshToken
            );
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed to fetch ABDM session token"
            );

            return new ApiResponse<object>(
                false,
                500,
                "Failed to fetch session token.",
                ex.Message
            );
        }
        finally
        {
            _tokenLock.Release();
        }
    }
    // ───────────────────────────────────────────────────────────────────────
    //  GetOpenIdConfigurationAsync  (memory → DB → ABDM API)
    // ───────────────────────────────────────────────────────────────────────

    public async Task<OpenIdConfigurationResponse> GetOpenIdConfigurationAsync()
    {
        // Tier 1: in-memory
        if (_cachedOpenIdConfig is not null)
        {
            _logger.LogDebug("Returning OpenID configuration from in-memory cache.");
            return _cachedOpenIdConfig;
        }

        // Tier 2: database
        var dbConfig = await _openIdConfigRepository.GetLatestActiveAsync();
        if (dbConfig is not null)
        {
            _logger.LogInformation("Restored OpenID configuration from DB.");
            _cachedOpenIdConfig = new OpenIdConfigurationResponse { JwksUri = dbConfig.JwksUri };
            return _cachedOpenIdConfig;
        }

        // Tier 3: ABDM API
        _logger.LogInformation("Requesting OpenID configuration from ABDM Gateway.");

        var client = _httpClientFactory.CreateClient("AbdmGateway");
        var requestId = Guid.NewGuid().ToString();

        _logger.LogAbdmRequest(_settings.Endpoints.OpenIdConfiguration, requestId);

        var stopwatch = Stopwatch.StartNew();
        var response = await client.GetAsync(_settings.Endpoints.OpenIdConfiguration);
        stopwatch.Stop();

        _logger.LogAbdmResponse(
            _settings.Endpoints.OpenIdConfiguration, requestId,
            (int)response.StatusCode, stopwatch.ElapsedMilliseconds);

        response.EnsureSuccessStatusCode();

        var responseBody = await response.Content.ReadAsStringAsync();
        var openIdResponse = JsonSerializer.Deserialize<OpenIdConfigurationResponse>(responseBody, s_jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize OpenID configuration response from ABDM.");

        _logger.LogInformation(
            "OpenID configuration received | JwksUri: {JwksUri} | RequestId: {RequestId}",
            openIdResponse.JwksUri, requestId);

        // Persist to DB
        await _openIdConfigRepository.DeactivateAllAsync();
        await _openIdConfigRepository.InsertAsync(new OpenIdConfigurationEntity
        {
            JwksUri = openIdResponse.JwksUri,
            CreatedAtUtc = DateTime.UtcNow,
            IsActive = true
        });

        _cachedOpenIdConfig = openIdResponse;
        return openIdResponse;
    }

    // ───────────────────────────────────────────────────────────────────────
    //  GetKeycloakCertificateAsync  (memory → DB → ABDM API)
    // ───────────────────────────────────────────────────────────────────────

    public async Task<KeycloakCertificateResponse> GetKeycloakCertificateAsync()
    {
        // Tier 1: in-memory
        if (_cachedKeycloakCerts is not null)
        {
            _logger.LogDebug("Returning Keycloak certificates from in-memory cache.");
            return _cachedKeycloakCerts;
        }

        // Tier 2: database
        var dbCert = await _keycloakCertRepository.GetLatestActiveAsync();
        if (dbCert is not null)
        {
            _logger.LogInformation("Restored Keycloak certificates from DB.");
            var restored = JsonSerializer.Deserialize<KeycloakCertificateResponse>(dbCert.KeysJson, s_jsonOptions)
                ?? new KeycloakCertificateResponse();
            _cachedKeycloakCerts = restored;
            return restored;
        }

        // Tier 3: ABDM API
        _logger.LogInformation("Requesting Keycloak certificates from ABDM Gateway.");

        var client = _httpClientFactory.CreateClient("AbdmGateway");
        var requestId = Guid.NewGuid().ToString();

        _logger.LogAbdmRequest(_settings.Endpoints.KeycloakCertificate, requestId);

        var stopwatch = Stopwatch.StartNew();
        var response = await client.GetAsync(_settings.Endpoints.KeycloakCertificate);
        stopwatch.Stop();

        _logger.LogAbdmResponse(
            _settings.Endpoints.KeycloakCertificate, requestId,
            (int)response.StatusCode, stopwatch.ElapsedMilliseconds);

        response.EnsureSuccessStatusCode();

        var responseBody = await response.Content.ReadAsStringAsync();
        var certResponse = JsonSerializer.Deserialize<KeycloakCertificateResponse>(responseBody, s_jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize Keycloak certificate response from ABDM.");

        _logger.LogInformation(
            "Keycloak certificates received | KeyCount: {KeyCount} | RequestId: {RequestId}",
            certResponse.Keys.Count, requestId);

        // Persist to DB (store full JSON for flexibility)
        await _keycloakCertRepository.DeactivateAllAsync();
        await _keycloakCertRepository.InsertAsync(new KeycloakCertificateEntity
        {
            KeysJson = responseBody,
            CreatedAtUtc = DateTime.UtcNow,
            IsActive = true
        });

        _cachedKeycloakCerts = certResponse;
        return certResponse;
    }

    // ═══════════════════════════════════════════════════════════════════════
    //  Private helpers
    // ═══════════════════════════════════════════════════════════════════════

    /// <summary>
    /// Calls the ABDM /api/hiecm/gateway/v3/sessions endpoint.
    /// Common headers (REQUEST-ID, TIMESTAMP, X-CM-ID) are injected
    /// automatically by <see cref="WEBABDMM2API.Middleware.AbdmHeaderHandler"/>.
    /// </summary>
    private async Task<SessionTokenResponse> RequestSessionTokenFromAbdmAsync()
    {
        var client = _httpClientFactory.CreateClient("AbdmGateway");

        var requestBody = new SessionTokenRequest
        {
            ClientId = _settings.ClientId,
            ClientSecret = _settings.ClientSecret,
            GrantType = _settings.GrantType
        };

        var json = JsonSerializer.Serialize(requestBody, s_jsonOptions);
        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var requestId = Guid.NewGuid().ToString();
        _logger.LogAbdmRequest(_settings.Endpoints.SessionToken, requestId);

        var stopwatch = Stopwatch.StartNew();
        var response = await client.PostAsync(_settings.Endpoints.SessionToken, content);
        stopwatch.Stop();

        _logger.LogAbdmResponse(
            _settings.Endpoints.SessionToken, requestId,
            (int)response.StatusCode, stopwatch.ElapsedMilliseconds);

        response.EnsureSuccessStatusCode();

        var responseBody = await response.Content.ReadAsStringAsync();
        var tokenResponse = JsonSerializer.Deserialize<SessionTokenResponse>(responseBody, s_jsonOptions)
            ?? throw new InvalidOperationException("Failed to deserialize session token response from ABDM.");

        _logger.LogInformation(
            "ABDM session token acquired | ExpiresIn: {ExpiresIn}s | RefreshExpiresIn: {RefreshExpiresIn}s | RequestId: {RequestId}",
            tokenResponse.ExpiresIn, tokenResponse.RefreshExpiresIn, requestId);

        return tokenResponse;
    }

    private void SetMemoryCache(SessionTokenResponse token, DateTime accessExpiry, DateTime refreshExpiry)
    {
        _cachedToken = token;
        _accessTokenExpiresAtUtc = accessExpiry;
        _refreshTokenExpiresAtUtc = refreshExpiry;
    }

    private static SessionTokenResponse MapEntityToResponse(SessionTokenEntity entity)
    {
        return new SessionTokenResponse
        {
            AccessToken = entity.AccessToken,
            RefreshToken = entity.RefreshToken,
            TokenType = entity.TokenType,
            ExpiresIn = entity.ExpiresIn,
            RefreshExpiresIn = entity.RefreshExpiresIn
        };
    }
}
