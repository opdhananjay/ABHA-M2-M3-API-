namespace WEBABDMM2API.Middleware;

/// <summary>
/// Adds OWASP-recommended security headers to every HTTP response.
/// Reference: OWASP Secure Headers Project.
/// </summary>
public sealed class SecurityHeadersMiddleware
{
    private readonly RequestDelegate _next;

    public SecurityHeadersMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        var headers = context.Response.Headers;

        // Prevent MIME type sniffing (OWASP)
        headers["X-Content-Type-Options"] = "nosniff";

        // Prevent clickjacking (OWASP)
        headers["X-Frame-Options"] = "DENY";

        // Enable XSS protection (legacy browsers)
        headers["X-XSS-Protection"] = "1; mode=block";

        // Strict Transport Security (HSTS) — enforce HTTPS
        headers["Strict-Transport-Security"] = "max-age=31536000; includeSubDomains; preload";

        // Referrer Policy — minimize information leakage
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";

        // Content Security Policy — restrict resource loading
        // Allow 'unsafe-inline' for Swagger UI (development only), restrict API endpoints
        var cspPolicy = "'self' 'unsafe-inline' https://cdn.jsdelivr.net https://unpkg.com";
        headers["Content-Security-Policy"] = $"default-src {cspPolicy}; frame-ancestors 'none'";

        // Permissions Policy — disable unnecessary browser features
        headers["Permissions-Policy"] = "camera=(), microphone=(), geolocation=(), payment=()";

        // Prevent caching of sensitive API responses
        headers["Cache-Control"] = "no-store, no-cache, must-revalidate";
        headers["Pragma"] = "no-cache";

        // Remove server identification header
        headers.Remove("Server");
        headers.Remove("X-Powered-By");

        await _next(context);
    }
}
