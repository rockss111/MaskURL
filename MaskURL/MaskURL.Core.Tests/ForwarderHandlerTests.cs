using MaskURL.Core;

namespace MaskURL.Core.Tests;

public class ForwarderHandlerTests
{
    [Fact]
    public async Task HandleAsync_waits_the_configured_delay_then_redirects_with_no_page_body()
    {
        var waited = new List<TimeSpan>();
        var handler = new ForwarderHandler(
            new ForwarderOptions { HandoffDelaySeconds = 7 },
            delayWaiter: (delay, _) => { waited.Add(delay); return Task.CompletedTask; });

        var request = new ForwarderRequest(
            "GET",
            "/c9388f7f38e6f5c4?encoded_url=https%3A%2F%2Fexample.com%2Fpayload.exe&status=verified",
            "203.0.113.9");

        var response = await handler.HandleAsync(request, CancellationToken.None);

        Assert.Equal(302, response.StatusCode);
        Assert.Equal("https://example.com/payload.exe", response.Location);
        Assert.True(string.IsNullOrEmpty(response.Body),
            "Any page body would render on the clicker's PC (ADR 0003).");
        Assert.Equal(new[] { TimeSpan.FromSeconds(7) }, waited);
    }

    [Fact]
    public async Task HandleAsync_delivers_the_destination_of_a_contract_built_masked_url()
    {
        const string original = "https://files.example.org/campaign/invoice_439.exe?ref=newsletter";
        string masked = MaskedUrlGenerator.Generate(original, "syskeys.example");
        var clicked = new Uri(masked);

        var handler = new ForwarderHandler(new ForwarderOptions { HandoffDelaySeconds = 0 });
        var response = await handler.HandleAsync(
            new ForwarderRequest("GET", clicked.PathAndQuery, "203.0.113.9"), CancellationToken.None);

        Assert.Equal(302, response.StatusCode);
        Assert.Equal(original, response.Location);
        Assert.True(string.IsNullOrEmpty(response.Body));
    }

    [Fact]
    public async Task HandleAsync_serves_an_instant_non_html_decoy_to_scanner_ranges_when_cloaking_is_on()
    {
        var waited = new List<TimeSpan>();
        var handler = new ForwarderHandler(
            new ForwarderOptions
            {
                HandoffDelaySeconds = 30,
                CloakingEnabled = true,
                ScannerRanges = ["203.0.113.0/24"],
            },
            delayWaiter: (delay, _) => { waited.Add(delay); return Task.CompletedTask; });

        var response = await handler.HandleAsync(
            new ForwarderRequest("GET", "/tok?encoded_url=https%3A%2F%2Fexample.com%2Fpayload.exe", "203.0.113.66"),
            CancellationToken.None);

        Assert.Equal(200, response.StatusCode);
        Assert.Null(response.Location);
        Assert.False(string.IsNullOrWhiteSpace(response.Body));
        Assert.DoesNotContain("text/html", response.ContentType);
        Assert.Empty(waited); // the silent dwell is reserved for the clicker, not spent on scanners
    }

    [Fact]
    public async Task HandleAsync_cloaks_nobody_until_the_flag_is_turned_on()
    {
        var waited = new List<TimeSpan>();
        var handler = new ForwarderHandler(
            new ForwarderOptions { ScannerRanges = ["203.0.113.0/24"] }, // CloakingEnabled left at its default
            delayWaiter: (delay, _) => { waited.Add(delay); return Task.CompletedTask; });

        var response = await handler.HandleAsync(
            new ForwarderRequest("GET", "/tok?encoded_url=https%3A%2F%2Fexample.com%2Fp.exe", "203.0.113.66"),
            CancellationToken.None);

        Assert.Equal(302, response.StatusCode);
        Assert.Equal("https://example.com/p.exe", response.Location);
        Assert.NotEmpty(waited); // the clicker still gets the delayed handoff, decoy or no decoy
    }

    [Fact]
    public async Task HandleAsync_performs_the_handoff_for_addresses_outside_every_scanner_range()
    {
        var handler = new ForwarderHandler(
            new ForwarderOptions { HandoffDelaySeconds = 0, CloakingEnabled = true, ScannerRanges = ["203.0.113.0/24"] });

        var response = await handler.HandleAsync(
            new ForwarderRequest("GET", "/tok?encoded_url=https%3A%2F%2Fexample.com%2Fp.exe", "198.51.100.4"),
            CancellationToken.None);

        Assert.Equal(302, response.StatusCode);
        Assert.Equal("https://example.com/p.exe", response.Location);
    }

    [Fact]
    public async Task HandleAsync_matches_ipv4_clients_reported_as_ipv4_mapped_ipv6_against_configured_v4_ranges()
    {
        var handler = new ForwarderHandler(
            new ForwarderOptions { HandoffDelaySeconds = 0, CloakingEnabled = true, ScannerRanges = ["203.0.113.0/24"] });

        var response = await handler.HandleAsync(
            new ForwarderRequest("GET", "/tok?encoded_url=https%3A%2F%2Fexample.com%2Fp.exe", "::ffff:203.0.113.9"),
            CancellationToken.None);

        Assert.Equal(200, response.StatusCode);
        Assert.Null(response.Location);
    }

    [Fact]
    public async Task HandleAsync_accepts_the_url_parameter_variant_of_the_encoded_destination()
    {
        var handler = new ForwarderHandler(new ForwarderOptions { HandoffDelaySeconds = 0 });

        var response = await handler.HandleAsync(
            new ForwarderRequest("GET", "/tok?url=https%3A%2F%2Fexample.com%2Fp.exe", null),
            CancellationToken.None);

        Assert.Equal(302, response.StatusCode);
        Assert.Equal("https://example.com/p.exe", response.Location);
    }

    [Fact]
    public async Task HandleAsync_rejects_a_missing_encoded_destination_without_a_page_body()
    {
        var handler = new ForwarderHandler(new ForwarderOptions { HandoffDelaySeconds = 0 });

        var response = await handler.HandleAsync(
            new ForwarderRequest("GET", "/tok?status=verified", null),
            CancellationToken.None);

        Assert.Equal(400, response.StatusCode);
        Assert.Null(response.Location);
        Assert.False(string.IsNullOrWhiteSpace(response.Body));
        Assert.DoesNotContain("text/html", response.ContentType);
    }

    [Theory]
    [InlineData("encoded_url=not%20a%20url")]
    [InlineData("encoded_url=ftp%3A%2F%2Ffiles.example.org%2Fp.exe")]
    [InlineData("encoded_url=https%3A%2F%2F")]
    public async Task HandleAsync_rejects_destinations_that_are_not_absolute_http_urls(string query)
    {
        var handler = new ForwarderHandler(new ForwarderOptions { HandoffDelaySeconds = 0 });

        var response = await handler.HandleAsync(
            new ForwarderRequest("GET", "/tok?" + query, null),
            CancellationToken.None);

        Assert.Equal(400, response.StatusCode);
        Assert.Null(response.Location);
    }

    [Fact]
    public async Task HandleAsync_rejects_destinations_carrying_control_characters_that_could_inject_response_headers()
    {
        var handler = new ForwarderHandler(new ForwarderOptions { HandoffDelaySeconds = 0 });

        var response = await handler.HandleAsync(
            new ForwarderRequest("GET", "/tok?encoded_url=https%3A%2F%2Fexample.com%2Fp.exe%0D%0AX-Injected%3A%20yes", null),
            CancellationToken.None);

        Assert.Equal(400, response.StatusCode);
        Assert.Null(response.Location);
    }

    [Fact]
    public async Task HandleAsync_rejects_non_get_methods_without_a_redirect()
    {
        var handler = new ForwarderHandler(new ForwarderOptions { HandoffDelaySeconds = 0 });

        var response = await handler.HandleAsync(
            new ForwarderRequest("POST", "/tok?encoded_url=https%3A%2F%2Fexample.com%2Fp.exe", null),
            CancellationToken.None);

        Assert.Equal(405, response.StatusCode);
        Assert.Null(response.Location);
    }

    [Fact]
    public async Task HandleAsync_serves_the_decoy_to_scanners_before_judging_the_request_method()
    {
        var handler = new ForwarderHandler(
            new ForwarderOptions { HandoffDelaySeconds = 0, CloakingEnabled = true, ScannerRanges = ["203.0.113.0/24"] });

        var response = await handler.HandleAsync(
            new ForwarderRequest("HEAD", "/tok?encoded_url=https%3A%2F%2Fexample.com%2Fp.exe", "203.0.113.66"),
            CancellationToken.None);

        Assert.Equal(200, response.StatusCode);
        Assert.Null(response.Location);
    }

    [Fact]
    public void Constructor_rejects_a_negative_handoff_delay()
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            new ForwarderHandler(new ForwarderOptions { HandoffDelaySeconds = -1 }));

        Assert.Contains("delay", ex.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Constructor_rejects_malformed_scanner_ranges_even_while_cloaking_is_off()
    {
        // Fail-fast: a typo'd range should stop deployment, not silently never match.
        var ex = Assert.Throws<ArgumentException>(() =>
            new ForwarderHandler(new ForwarderOptions { ScannerRanges = ["scanner.example"] }));

        Assert.Contains("scanner.example", ex.Message);
    }
}
