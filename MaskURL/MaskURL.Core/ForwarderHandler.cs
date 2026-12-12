using System.Web;

namespace MaskURL.Core;

/// <summary>
/// Configuration for the reference Forwarder (ADR 0003): how long the Handoff waits
/// silently before the Payload is delivered, and whether scanner cloaking is on.
/// Cloaking is off by default; scanner ranges are only consulted when it is on.
/// </summary>
public sealed record ForwarderOptions
{
    /// <summary>Silent dwell before the Handoff, in seconds. Zero delivers immediately.</summary>
    public int HandoffDelaySeconds { get; init; } = 30;

    /// <summary>Off by default; when on, requests from configured scanner ranges get decoys.</summary>
    public bool CloakingEnabled { get; init; }

    /// <summary>Bare IPs or CIDR ranges treated as scanners when cloaking is on.</summary>
    public IReadOnlyList<string> ScannerRanges { get; init; } = [];
}

/// <summary>One inbound Forwarder click, as seen by the handler.</summary>
/// <param name="Method">HTTP method of the request.</param>
/// <param name="PathAndQuery">Raw request target: path plus query string, exactly as clicked.</param>
/// <param name="RemoteIpAddress">Client address used for scanner-range matching; may be null.</param>
public sealed record ForwarderRequest(string Method, string PathAndQuery, string? RemoteIpAddress);

/// <summary>
/// The handler's answer to a click. A Handoff is a 302 with a Location and no body:
/// no page ever renders on the clicker's PC (ADR 0003).
/// </summary>
public sealed record ForwarderResponse(
    int StatusCode,
    string? Location = null,
    string? Body = null,
    string ContentType = "text/plain; charset=utf-8");

/// <summary>
/// The reference Forwarder's decision logic (ADR 0003): decode the Encoded destination,
/// wait the configured delay silently, then hand off to the Payload with a redirect and
/// no page body. Scanner cloaking is an optional appendix behind <see cref="ForwarderOptions.CloakingEnabled"/>.
/// Platform-neutral and host-agnostic: the deployment host feeds it requests and maps
/// responses onto the wire.
/// </summary>
public sealed class ForwarderHandler
{
    private const string DecoyBody = "OK";

    private readonly Func<TimeSpan, CancellationToken, Task> _delayWaiter;
    private readonly ScannerRanges _scannerRanges;

    public ForwarderHandler(ForwarderOptions? options = null)
        : this(options ?? new ForwarderOptions(),
            static (delay, cancellationToken) => Task.Delay(delay, cancellationToken))
    {
    }

    /// <param name="options">Forwarder configuration.</param>
    /// <param name="delayWaiter">
    /// Injection seam for deterministic tests: replaces the real silent wait. Production
    /// uses the parameterless constructor, which waits real time.
    /// </param>
    public ForwarderHandler(ForwarderOptions options, Func<TimeSpan, CancellationToken, Task> delayWaiter)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(delayWaiter);
        if (options.HandoffDelaySeconds < 0)
        {
            throw new ArgumentException(
                "Handoff delay cannot be negative — use zero to hand off immediately.", nameof(options));
        }

        Options = options;
        _delayWaiter = delayWaiter;
        // Parsed eagerly so a malformed scanner range fails at startup, not per click.
        _scannerRanges = ScannerRanges.Parse(options.ScannerRanges);
    }

    public ForwarderOptions Options { get; }

    /// <summary>
    /// Handles one click. Throws <see cref="OperationCanceledException"/> if the delay is
    /// cancelled mid-wait, so the host can drop the connection.
    /// </summary>
    public async Task<ForwarderResponse> HandleAsync(ForwarderRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);

        // Cloaking appendix (ADR 0003): scanners get an instant, harmless decoy; the
        // silent dwell stays reserved for the clicker's handoff.
        if (Options.CloakingEnabled && _scannerRanges.Matches(request.RemoteIpAddress))
        {
            return new ForwarderResponse(200, Body: DecoyBody);
        }

        // Only clicks are forwarded; anything else gets a bare rejection, never a redirect.
        if (!string.Equals(request.Method?.Trim(), "GET", StringComparison.OrdinalIgnoreCase))
        {
            return new ForwarderResponse(405, Body: "Only GET requests are forwarded.");
        }

        string? destination = ExtractEncodedDestination(request.PathAndQuery);
        if (destination is null)
        {
            return new ForwarderResponse(400, Body: "Missing or invalid encoded destination parameter (encoded_url or url).");
        }

        await _delayWaiter(TimeSpan.FromSeconds(Options.HandoffDelaySeconds), cancellationToken);

        return new ForwarderResponse(302, Location: destination);
    }

    private static string? ExtractEncodedDestination(string? pathAndQuery)
    {
        if (string.IsNullOrWhiteSpace(pathAndQuery)) return null;

        int queryStart = pathAndQuery!.IndexOf('?');
        if (queryStart < 0) return null;

        var query = HttpUtility.ParseQueryString(pathAndQuery.Substring(queryStart + 1));
        // The reference tool's observed variants name the Encoded destination `url=` or `encoded_url=`.
        string? encoded = (query["encoded_url"] ?? query["url"])?.Trim();
        if (string.IsNullOrWhiteSpace(encoded)) return null;

        // The decoded value becomes a Location header verbatim, so it must be an absolute
        // http(s) URL free of control characters — anything else risks a broken or injected header.
        return IsAbsoluteHttpUrl(encoded) && !encoded.Any(char.IsControl) ? encoded : null;
    }

    private static bool IsAbsoluteHttpUrl(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) &&
        !string.IsNullOrEmpty(uri.Host);
}
