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

    [Fact]
    public void GenerateBatch_produces_exactly_one_masked_url_per_recipient()
    {
        var batch = MaskedUrlGenerator.GenerateBatch(
            "https://example.com/payload.exe",
            new[] { "alice@example.com", "bob@example.com", "carol@example.com" });

        Assert.Equal(3, batch.Links.Count);
        Assert.All(batch.Links, link =>
        {
            var uri = new Uri(link.MaskedUrl);
            Assert.Equal("https", uri.Scheme);
            Assert.Equal(MaskedUrlGenerator.DefaultMaskHost, uri.Host);
            Assert.Equal("https://example.com/payload.exe", QueryParam(link.MaskedUrl, "encoded_url"));
        });
    }

    [Fact]
    public void GenerateBatch_gives_every_link_a_distinct_per_link_token_within_and_across_batches()
    {
        var recipients = Enumerable.Range(0, 200).Select(i => $"user{i}@example.com");

        var first = MaskedUrlGenerator.GenerateBatch("https://example.com/payload.exe", recipients);
        var second = MaskedUrlGenerator.GenerateBatch("https://example.com/payload.exe", recipients);

        var tokens = first.Links.Concat(second.Links)
            .Select(link => QueryParam(link.MaskedUrl, "auth_token"))
            .ToList();
        Assert.Equal(400, tokens.Count);
        Assert.All(tokens, token => Assert.False(string.IsNullOrWhiteSpace(token), "Missing Per-link token"));
        Assert.Equal(tokens.Count, tokens.Distinct().Count());

        var urls = first.Links.Concat(second.Links).Select(link => link.MaskedUrl).ToList();
        Assert.Equal(urls.Count, urls.Distinct().Count());
    }

    [Fact]
    public void GenerateBatch_rejects_bad_recipient_rows_per_recipient_with_a_plain_language_message()
    {
        var batch = MaskedUrlGenerator.GenerateBatch(
            "https://example.com/payload.exe",
            new[] { "alice@example.com", "not an email", "", "bob@@example.com" });

        Assert.Single(batch.Links);
        Assert.Equal("alice@example.com", batch.Links[0].Recipient);

        Assert.Equal(2, batch.Rejected.Count);
        Assert.Equal(new[] { "not an email", "bob@@example.com" }, batch.Rejected.Select(r => r.Recipient));
        Assert.All(batch.Rejected, rejected =>
        {
            Assert.Contains("email address", rejected.Message);
            Assert.DoesNotContain("Exception", rejected.Message);
        });
    }

    [Fact]
    public void GenerateBatch_exports_one_masked_url_per_line_in_batch_order()
    {
        var batch = MaskedUrlGenerator.GenerateBatch(
            "https://example.com/payload.exe",
            new[] { "alice@example.com", "bad row", "bob@example.com" });

        string[] lines = batch.ToPlainList().Split('\n');

        Assert.Equal(2, lines.Length);
        Assert.Equal(batch.Links[0].MaskedUrl, lines[0]);
        Assert.Equal(batch.Links[1].MaskedUrl, lines[1]);
    }

    [Fact]
    public void GenerateBatch_honors_the_saved_mask_host_and_falls_back_to_stock_when_empty()
    {
        var overridden = MaskedUrlGenerator.GenerateBatch(
            "https://example.com/a", new[] { "a@example.com" }, "syskeys.xyz");
        Assert.Equal("syskeys.xyz", new Uri(overridden.Links[0].MaskedUrl).Host);

        var fallback = MaskedUrlGenerator.GenerateBatch(
            "https://example.com/a", new[] { "a@example.com" }, "");
        Assert.Equal(MaskedUrlGenerator.DefaultMaskHost, new Uri(fallback.Links[0].MaskedUrl).Host);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not a url")]
    public void GenerateBatch_rejects_a_bad_original_url_with_a_plain_language_message(string input)
    {
        var ex = Assert.Throws<ArgumentException>(() =>
            MaskedUrlGenerator.GenerateBatch(input, new[] { "a@example.com" }));

        Assert.Contains("Original URL", ex.Message);
        Assert.DoesNotContain("Exception", ex.Message);
    }

    [Fact]
    public void GenerateBatch_rejects_malformed_mask_hosts()
    {
        Assert.Throws<ArgumentException>(() =>
            MaskedUrlGenerator.GenerateBatch("https://example.com/a", new[] { "a@example.com" }, "user@syskeys.xyz"));
    }

    [Fact]
    public void GenerateBatch_treats_null_rows_like_blank_rows()
    {
        var batch = MaskedUrlGenerator.GenerateBatch(
            "https://example.com/payload.exe",
            new string?[] { null, "alice@example.com", "  " }!);

        Assert.Single(batch.Links);
        Assert.Empty(batch.Rejected);
    }

    private static string QueryParam(string url, string name)
    {
        var query = System.Web.HttpUtility.ParseQueryString(new Uri(url).Query);
        return query[name] ?? string.Empty;
    }
}
