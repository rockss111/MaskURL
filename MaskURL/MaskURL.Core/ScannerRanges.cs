using System.Net;
using System.Net.Sockets;

namespace MaskURL.Core;

/// <summary>
/// The scanner ranges configured for cloaking: bare IP addresses or CIDR prefixes,
/// IPv4 or IPv6. Parsed once at startup so a malformed configuration fails fast with
/// a plain-language message instead of silently never matching.
/// </summary>
public sealed class ScannerRanges
{
    private readonly (byte[] Network, int PrefixLength)[] _entries;

    private ScannerRanges((byte[] Network, int PrefixLength)[] entries) => _entries = entries;

    /// <summary>
    /// Parses entries of the form <c>203.0.113.66</c> or <c>203.0.113.0/24</c>; blank
    /// entries are skipped. Throws <see cref="ArgumentException"/> with a plain-language
    /// message on the first malformed entry.
    /// </summary>
    public static ScannerRanges Parse(IEnumerable<string>? entries)
    {
        var parsed = new List<(byte[] Network, int PrefixLength)>();
        foreach (string? entry in entries ?? [])
        {
            if (string.IsNullOrWhiteSpace(entry)) continue;
            parsed.Add(ParseEntry(entry.Trim()));
        }

        return new ScannerRanges(parsed.ToArray());
    }

    /// <summary>
    /// True when the client address falls inside any configured range. A missing or
    /// unparsable client address never matches, so cloaking can only ever redirect
    /// fewer clicks, never fail one.
    /// </summary>
    public bool Matches(string? ipAddress)
    {
        if (string.IsNullOrWhiteSpace(ipAddress)) return false;
        if (!IPAddress.TryParse(ipAddress.Trim(), out var address)) return false;
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();

        byte[] bytes = address.GetAddressBytes();
        foreach (var (network, prefixLength) in _entries)
        {
            if (WithinPrefix(bytes, network, prefixLength)) return true;
        }

        return false;
    }

    private static (byte[] Network, int PrefixLength) ParseEntry(string entry)
    {
        string addressPart = entry;
        int prefixLength = -1;

        int slash = entry.IndexOf('/');
        if (slash >= 0)
        {
            addressPart = entry[..slash];
            if (!int.TryParse(entry[(slash + 1)..], out prefixLength) || prefixLength < 0)
            {
                throw new ArgumentException(InvalidRangeMessage(entry));
            }
        }

        if (!IPAddress.TryParse(addressPart, out var address))
        {
            throw new ArgumentException(InvalidRangeMessage(entry));
        }

        // Dual-stack listeners report IPv4 clients as IPv4-mapped IPv6; normalize both
        // sides so a configured v4 range still matches.
        if (address.IsIPv4MappedToIPv6) address = address.MapToIPv4();

        int maxPrefix = address.AddressFamily == AddressFamily.InterNetwork ? 32 : 128;
        if (prefixLength < 0) prefixLength = maxPrefix;
        if (prefixLength > maxPrefix)
        {
            throw new ArgumentException(InvalidRangeMessage(entry));
        }

        return (address.GetAddressBytes(), prefixLength);
    }

    private static string InvalidRangeMessage(string entry) =>
        $"“{entry}” is not a valid scanner range — use a bare IP or CIDR like 203.0.113.0/24.";

    private static bool WithinPrefix(byte[] address, byte[] network, int prefixLength)
    {
        if (address.Length != network.Length) return false;

        int fullBytes = prefixLength / 8;
        for (int i = 0; i < fullBytes; i++)
        {
            if (address[i] != network[i]) return false;
        }

        int remainderBits = prefixLength % 8;
        if (remainderBits == 0) return true;

        byte mask = (byte)(0xFF << (8 - remainderBits));
        return (address[fullBytes] & mask) == (network[fullBytes] & mask);
    }
}
