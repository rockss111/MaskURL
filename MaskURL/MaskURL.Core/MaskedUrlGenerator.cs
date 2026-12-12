using System.Security.Cryptography;
using System.Text.RegularExpressions;

namespace MaskURL.Core;

/// <summary>
/// Builds Masked URLs per ADR 0001: https scheme, visible host is the Mask host,
/// the Original URL travels percent-encoded in the Encoded destination parameter,
/// cosmetic Trust parameters dress the link, and every link carries a fresh
/// Per-link token. No userinfo (`@`) segment is ever emitted.
/// </summary>
public static class MaskedUrlGenerator
{
    /// <summary>Stock appearance-only mask host used when no operator-saved Mask host overrides it (ADR 0002).</summary>
    public const string DefaultMaskHost = "apis.google.com";

    public static string Generate(string originalUrl) => Generate(originalUrl, DefaultMaskHost);

    public static string Generate(string originalUrl, string maskHost)
    {
        originalUrl = originalUrl?.Trim() ?? string.Empty;
        if (!IsAbsoluteHttpUrl(originalUrl))
        {
            throw new ArgumentException(
                "Enter a valid Original URL that starts with http:// or https://.",
                nameof(originalUrl));
        }

        ValidateMaskHost(maskHost);
        maskHost = string.IsNullOrWhiteSpace(maskHost) ? DefaultMaskHost : maskHost.Trim();

        string perLinkToken = RandomHex(16);
        return $"https://{maskHost}/{RandomHex(8)}"
            + $"?encoded_url={Uri.EscapeDataString(originalUrl)}"
            + $"&session_id=sess_{RandomHex(8)}"
            + $"&auth_token={perLinkToken}"
            + $"&cookie_id=ck_{RandomHex(6)}"
            + "&status=verified";
    }

    /// <summary>
    /// Validates a Mask host as it would be saved: empty means “fall back to stock templates”;
    /// otherwise a bare hostname — no scheme, no path, and no `@`.
    /// </summary>
    public static void ValidateMaskHost(string? maskHost)
    {
        if (!string.IsNullOrWhiteSpace(maskHost) && !HostNamePattern.IsMatch(maskHost.Trim()))
        {
            throw new ArgumentException(
                "Enter a bare Mask host like syskeys.xyz — no https:// prefix, no path, and no @.",
                nameof(maskHost));
        }
    }

    private static bool IsAbsoluteHttpUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
        !string.IsNullOrEmpty(uri.Host);

    private static readonly Regex HostNamePattern =
        new("^[A-Za-z0-9]([A-Za-z0-9.-]*[A-Za-z0-9])?$", RegexOptions.Compiled);

    private static string RandomHex(int byteCount) =>
        Convert.ToHexString(RandomNumberGenerator.GetBytes(byteCount)).ToLowerInvariant();
}