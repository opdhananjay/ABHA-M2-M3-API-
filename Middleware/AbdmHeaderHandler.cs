using Microsoft.Extensions.Options;
using System.Text.Json;
using WEBABDMM2API.Helpers;
using WEBABDMM2API.Models.Configuration;

namespace WEBABDMM2API.Middleware;

/// <summary>
/// DelegatingHandler that injects the mandatory ABDM headers on every outgoing
/// request made through the "AbdmGateway" named HttpClient:
///   REQUEST-ID  → unique UUID per request (traceability)
///   TIMESTAMP   → ISO 8601 UTC (non-repudiation)
///   X-CM-ID     → consent manager identifier from configuration
///
/// Individual services add Authorization / X-HIP-ID as needed.
/// </summary>
public sealed class AbdmHeaderHandler : DelegatingHandler
{
    private readonly AbdmGatewaySettings _settings;

    public AbdmHeaderHandler(IOptions<AbdmGatewaySettings> settings)
    {
        _settings = settings.Value;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (!request.Headers.Contains(AbdmConstants.HeaderRequestId))
        {
            request.Headers.Add(AbdmConstants.HeaderRequestId, Guid.NewGuid().ToString());
        }

        if (!request.Headers.Contains(AbdmConstants.HeaderTimestamp))
        {
            //request.Headers.Add(AbdmConstants.HeaderTimestamp, DateTimeOffset.UtcNow.ToString("o"));
            request.Headers.Add(AbdmConstants.HeaderTimestamp,DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"));
        }

        if (!string.IsNullOrEmpty(_settings.XCmId) &&
            !request.Headers.Contains(AbdmConstants.HeaderXCmId))
        {
            request.Headers.Add(AbdmConstants.HeaderXCmId, _settings.XCmId);
        }
        return base.SendAsync(request, cancellationToken);
    }
}
