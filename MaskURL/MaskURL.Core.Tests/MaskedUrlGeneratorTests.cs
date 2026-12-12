using MaskURL.Core;

namespace MaskURL.Core.Tests;

public class MaskedUrlGeneratorTests
{
    [Fact]
    public void Generate_emits_https_scheme_with_mask_host_as_visible_host()
    {
        var masked = MaskedUrlGenerator.Generate("https://example.com/payload.exe");

        var uri = new Uri(masked);

        Assert.Equal("https", uri.Scheme);
        Assert.Equal(MaskedUrlGenerator.DefaultMaskHost, uri.Host);
    }

    [Fact]
    public void Generate_round_trips_the_original_url_through_the_encoded_destination_parameter()
    {
        const string original = "https://example.com/pay load.exe?x=1&y=2#frag";

        var masked = MaskedUrlGenerator.Generate(original);

        Assert.False(string.IsNullOrWhiteSpace(QueryParam(masked, "encoded_url")),
            $"Query is missing the Encoded destination parameter: {masked}");
        Assert.Equal(original, QueryParam(masked, "encoded_url"));
    }

    [Fact]
    public void Generate_never_emits_a_userinfo_segment()
    {
        var masked = MaskedUrlGenerator.Generate("https://user:pass@example.com/a@b?x=@1");

        Assert.DoesNotContain("@", masked);
    }

    [Fact]
    public void Generate_dresses_the_link_with_trust_parameters_and_a_fresh_per_link_token()
    {
        var first = MaskedUrlGenerator.Generate("https://example.com/a");
        var second = MaskedUrlGenerator.Generate("https://example.com/a");

        var query = new Uri(first).Query;
        Assert.Contains("session_id=", query);
        Assert.Contains("cookie_id=", query);
        Assert.Contains("status=verified", query);

        string tokenOf(string url) => QueryParam(url, "auth_token");
        Assert.False(string.IsNullOrWhiteSpace(tokenOf(first)), $"Missing Per-link token: {first}");
        Assert.NotEqual(tokenOf(first), tokenOf(second));
    }

    [Fact]
    public void Generate_uses_a_random_path_segment()
    {
        var first = new Uri(MaskedUrlGenerator.Generate("https://example.com/a"));
        var second = new Uri(MaskedUrlGenerator.Generate("https://example.com/a"));

        Assert.NotEqual("/", first.AbsolutePath);
        Assert.NotEmpty(first.AbsolutePath.TrimStart('/'));
        Assert.NotEqual(first.AbsolutePath, second.AbsolutePath);
    }

    [Fact]
    public void Generate_uses_the_given_mask_host_as_visible_host()
    {
        var masked = MaskedUrlGenerator.Generate("https://example.com/a", "syskeys.xyz");

        Assert.Equal("syskeys.xyz", new Uri(masked).Host);
    }

    [Theory]
    [InlineData("user@syskeys.xyz")]
    [InlineData("https://syskeys.xyz/x")]
    public void Generate_rejects_malformed_mask_hosts_end_to_end(string maskHost)
    {
        Assert.Throws<ArgumentException>(
            () => MaskedUrlGenerator.Generate("https://example.com/a", maskHost));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Generate_falls_back_to_stock_templates_when_the_saved_mask_host_is_empty(string savedMaskHost)
    {
        var masked = MaskedUrlGenerator.Generate("https://example.com/a", savedMaskHost);

        Assert.Equal(MaskedUrlGenerator.DefaultMaskHost, new Uri(masked).Host);
    }

    [Fact]
    public void ValidateMaskHost_accepts_bare_hosts_and_empty_means_stock_fallback()
    {
        MaskedUrlGenerator.ValidateMaskHost("syskeys.xyz");
        MaskedUrlGenerator.ValidateMaskHost("");
    }

    [Theory]
    [InlineData("user@syskeys.xyz")]
    [InlineData("https://syskeys.xyz/x")]
    public void ValidateMaskHost_rejects_malformed_hosts_with_a_plain_language_message(string maskHost)
    {
        var ex = Assert.Throws<ArgumentException>(() => MaskedUrlGenerator.ValidateMaskHost(maskHost));

        Assert.Contains("Mask host", ex.Message);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Generate_rejects_empty_original_url_with_a_plain_language_message(string input)
    {
        var ex = Assert.Throws<ArgumentException>(() => MaskedUrlGenerator.Generate(input));

        Assert.Contains("Original URL", ex.Message);
        Assert.DoesNotContain("Exception", ex.Message);
    }

    [Theory]
    [InlineData("not a url")]
    [InlineData("example.com/path")]
    [InlineData("/relative/path")]
    [InlineData("ftp://example.com/file")]
    [InlineData("https://")]
    public void Generate_rejects_malformed_original_url_with_a_plain_language_message(string input)
    {
        var ex = Assert.Throws<ArgumentException>(() => MaskedUrlGenerator.Generate(input));

        Assert.Contains("Original URL", ex.Message);
        Assert.DoesNotContain("Exception", ex.Message);
    }

    private static string QueryParam(string url, string name)
    {
        var query = System.Web.HttpUtility.ParseQueryString(new Uri(url).Query);
        return query[name] ?? string.Empty;
    }
}