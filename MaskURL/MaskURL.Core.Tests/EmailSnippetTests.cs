using System.Net;
using System.Text.RegularExpressions;
using MaskURL.Core;

namespace MaskURL.Core.Tests;

public class EmailSnippetTests
{
    [Fact]
    public void ToEmailSnippet_html_anchor_href_equals_the_rows_masked_url()
    {
        var batch = MaskedUrlGenerator.GenerateBatch(
            "https://example.com/payload.exe",
            new[] { "alice@example.com", "bob@example.com" });

        Assert.Equal(2, batch.Links.Count);
        foreach (var link in batch.Links)
        {
            var snippet = link.ToEmailSnippet();

            Assert.Equal(link.MaskedUrl, AnchorHref(snippet.Html));
        }
    }

    [Fact]
    public void ToEmailSnippet_plain_text_fallback_carries_the_identical_masked_href()
    {
        var link = SingleLink();

        var snippet = link.ToEmailSnippet();

        Assert.Equal(link.MaskedUrl, snippet.PlainText);
    }

    [Fact]
    public void ToEmailSnippet_default_display_text_is_innocuous_and_fills_the_anchor()
    {
        var link = SingleLink();

        var snippet = link.ToEmailSnippet();

        Assert.Equal(EmailSnippet.DefaultDisplayText, AnchorText(snippet.Html));
        Assert.False(string.IsNullOrWhiteSpace(EmailSnippet.DefaultDisplayText));

        // Innocuous: the label claims nothing about the destination.
        Assert.DoesNotContain("://", EmailSnippet.DefaultDisplayText);
        Assert.DoesNotContain(new Uri(link.MaskedUrl).Host, EmailSnippet.DefaultDisplayText);
        Assert.DoesNotContain("@", EmailSnippet.DefaultDisplayText);
    }

    [Fact]
    public void ToEmailSnippet_uses_the_operator_supplied_display_text_in_place_of_the_default()
    {
        var link = SingleLink();

        var snippet = link.ToEmailSnippet("Important security notice");

        Assert.Equal("Important security notice", AnchorText(snippet.Html));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void ToEmailSnippet_treats_blank_display_text_as_the_default(string? displayText)
    {
        var link = SingleLink();

        Assert.Equal(EmailSnippet.DefaultDisplayText, AnchorText(link.ToEmailSnippet(displayText).Html));
    }

    [Fact]
    public void ToEmailSnippet_escapes_html_metacharacters_so_the_snippet_stays_well_formed()
    {
        var link = SingleLink();

        const string displayText = "Q3 report <final> & \"approved\"";
        var snippet = link.ToEmailSnippet(displayText);

        // The operator's label round-trips through the parser unchanged...
        Assert.Equal(displayText, AnchorText(snippet.Html));
        // ...and the snippet is a single well-formed anchor with no stray tags in its body.
        Assert.Matches("^<a href=\"[^\"]*\">[^<]*</a>$", snippet.Html);

        // The href still parses back to the row's Masked URL after entity decoding.
        Assert.Equal(link.MaskedUrl, AnchorHref(snippet.Html));
    }

    private static BatchLink SingleLink() =>
        MaskedUrlGenerator.GenerateBatch(
            "https://example.com/payload.exe",
            new[] { "alice@example.com" }).Links[0];

    private static string AnchorHref(string html)
    {
        var match = Regex.Match(html, "href=\"([^\"]*)\"");
        Assert.True(match.Success, $"HTML snippet carries no anchor href: {html}");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }

    private static string AnchorText(string html)
    {
        var match = Regex.Match(html, "<a[^>]*>([^<]*)</a>");
        Assert.True(match.Success, $"HTML snippet carries no anchor text: {html}");
        return WebUtility.HtmlDecode(match.Groups[1].Value);
    }
}
