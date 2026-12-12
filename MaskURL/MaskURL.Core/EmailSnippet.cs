namespace MaskURL.Core;

/// <summary>
/// A ready-to-paste email body for one Link batch row: an HTML anchor whose deceptive
/// display text wraps the Masked URL's href, plus a plain-text fallback carrying the
/// identical href for clients that strip HTML.
/// </summary>
public sealed record EmailSnippet(string Html, string PlainText)
{
    /// <summary>Innocuous default display text: claims nothing about the destination.</summary>
    public const string DefaultDisplayText = "Click here";

    /// <summary>Builds the snippet pair for one Masked URL and its resolved display text.</summary>
    internal static EmailSnippet Create(string maskedUrl, string displayText) =>
        new($"<a href=\"{EscapeAttribute(maskedUrl)}\">{EscapeText(displayText)}</a>", maskedUrl);

    private static string EscapeAttribute(string value) =>
        EscapeText(value).Replace("\"", "&quot;");

    private static string EscapeText(string value) =>
        value.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
}
