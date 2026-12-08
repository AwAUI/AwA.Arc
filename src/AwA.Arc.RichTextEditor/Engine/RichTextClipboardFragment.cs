using System;
using System.Collections.Generic;
using System.Collections.Immutable;

namespace AwA.Arc.RichTextEditor;

/// <summary>
/// Rich clipboard payload capturing structured blocks alongside plain text, Markdown, and HTML representations
/// for lossless copy/cut/paste within and across editors.
/// </summary>
public sealed class RichTextClipboardFragment
{
    public RichTextClipboardFragment(IEnumerable<RichTextBlock> blocks)
    {
        ArgumentNullException.ThrowIfNull(blocks);
        ImmutableArray<RichTextBlock> arr = [.. blocks];
        Blocks = arr.IsDefaultOrEmpty ? ImmutableArray<RichTextBlock>.Empty : arr;
        var doc = new RichTextDocument(Blocks);
        PlainText = Blocks.IsDefaultOrEmpty ? string.Empty : doc.PlainText;
        Markdown = Blocks.IsDefaultOrEmpty ? string.Empty : RichTextMarkdownConverter.ToMarkdown(doc);
        Html = Blocks.IsDefaultOrEmpty ? string.Empty : RichTextHtmlConverter.ToHtml(doc);
    }

    public ImmutableArray<RichTextBlock> Blocks { get; }
    public string PlainText { get; }
    public string Markdown { get; }
    public string Html { get; }
    public bool IsEmpty => Blocks.IsDefaultOrEmpty;

    public static RichTextClipboardFragment Empty { get; } = new(Array.Empty<RichTextBlock>());

    public static RichTextClipboardFragment FromMarkdown(string? markdown) =>
        new(RichTextMarkdownConverter.FromMarkdown(markdown).Blocks);

    public static RichTextClipboardFragment FromHtml(string? html) =>
        new(RichTextHtmlConverter.FromHtml(html).Blocks);

    public static RichTextClipboardFragment FromPlainText(string? text) =>
        new(RichTextDocument.FromPlainText(text).Blocks);
}
