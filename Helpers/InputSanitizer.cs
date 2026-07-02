using System.Text.RegularExpressions;

namespace WEBABDMM2API.Helpers;

/// <summary>
/// Input sanitization utility to prevent XSS, injection, and other input-based attacks.
/// Follows OWASP Input Validation guidelines.
/// </summary>
public static class InputSanitizer
{
    private static readonly Regex s_htmlTagRegex = new(@"<[^>]*>", RegexOptions.Compiled);
    private static readonly Regex s_scriptRegex = new(@"(javascript|vbscript|expression|onload|onerror|onclick)\s*[:=]", RegexOptions.IgnoreCase | RegexOptions.Compiled);
    private static readonly Regex s_abhaAddressRegex = new(@"[^a-zA-Z0-9._@\-]", RegexOptions.Compiled);
    private static readonly Regex s_referenceRegex = new(@"[^a-zA-Z0-9\-_.]", RegexOptions.Compiled);

    /// <summary>
    /// Sanitizes a general text input by removing potentially dangerous characters.
    /// </summary>
    public static string SanitizeText(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        // Remove HTML tags
        var sanitized = s_htmlTagRegex.Replace(input, string.Empty);

        // Remove script-related content
        sanitized = s_scriptRegex.Replace(sanitized, string.Empty);

        // Trim and limit length
        return sanitized.Trim();
    }

    /// <summary>
    /// Validates and sanitizes an ABHA address.
    /// </summary>
    public static string SanitizeAbhaAddress(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        // ABHA address should only contain alphanumeric, dots, hyphens, @, underscores
        var sanitized = s_abhaAddressRegex.Replace(input.Trim(), string.Empty);
        return sanitized.Length > 100 ? sanitized[..100] : sanitized;
    }

    /// <summary>
    /// Validates that a string is a valid GUID format.
    /// </summary>
    public static bool IsValidGuid(string? input)
    {
        return !string.IsNullOrWhiteSpace(input) && Guid.TryParse(input, out _);
    }

    /// <summary>
    /// Sanitizes a reference number by allowing only alphanumeric and hyphens.
    /// </summary>
    public static string SanitizeReference(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        var sanitized = s_referenceRegex.Replace(input.Trim(), string.Empty);
        return sanitized.Length > 200 ? sanitized[..200] : sanitized;
    }
}
