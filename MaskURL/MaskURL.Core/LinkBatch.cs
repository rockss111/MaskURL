namespace MaskURL.Core;

/// <summary>One accepted row of a Link batch: the recipient entry and its uniquely tokenized Masked URL.</summary>
public sealed record BatchLink(string Recipient, string MaskedUrl)
{
    /// <summary>The row's ready-to-paste email body: HTML anchor plus plain-text fallback.</summary>
    public EmailSnippet ToEmailSnippet(string? displayText = null)
    {
        string label = string.IsNullOrWhiteSpace(displayText) ? EmailSnippet.DefaultDisplayText : displayText;
        return EmailSnippet.Create(MaskedUrl, label);
    }
}

/// <summary>A rejected batch row: the recipient entry as supplied, plus why it was rejected.</summary>
public sealed record RejectedRecipient(string Recipient, string Message);

/// <summary>
/// The outcome of one batch generation run: one Masked URL per accepted recipient entry,
/// and a plain-language rejection for every bad row (blank rows are skipped, not rejected).
/// </summary>
public sealed record LinkBatch(IReadOnlyList<BatchLink> Links, IReadOnlyList<RejectedRecipient> Rejected)
{
    /// <summary>Plain-list export: the batch's Masked URLs, one per line, in batch order.</summary>
    public string ToPlainList() => string.Join("\n", Links.Select(link => link.MaskedUrl));
}
