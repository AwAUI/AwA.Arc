using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;

namespace AwA.Arc.RichTextEditor;

/// <summary>
/// Immutable block-based rich text document. Always contains at least one block.
/// </summary>
public sealed class RichTextDocument
{
    public static readonly RichTextDocument Empty = new([RichTextBlock.EmptyParagraph()]);

    public RichTextDocument(IEnumerable<RichTextBlock>? blocks)
    {
        var builder = ImmutableArray.CreateBuilder<RichTextBlock>();
        if (blocks is not null)
        {
            foreach (var b in blocks)
            {
                if (b is not null)
                {
                    builder.Add(b);
                }
            }
        }

        if (builder.Count == 0)
        {
            builder.Add(RichTextBlock.EmptyParagraph());
        }

        Blocks = builder.ToImmutable();
    }

    public ImmutableArray<RichTextBlock> Blocks { get; }

    public int BlockCount => Blocks.Length;

    /// <summary>Returns all blocks concatenated as plain text separated by newlines.</summary>
    public string PlainText
    {
        get
        {
            if (Blocks.Length == 1)
            {
                return Blocks[0].PlainText;
            }
            var sb = new StringBuilder();
            for (int i = 0; i < Blocks.Length; i++)
            {
                if (i > 0) sb.Append('\n');
                sb.Append(Blocks[i].PlainText);
            }
            return sb.ToString();
        }
    }

    /// <summary>Counts whitespace-delimited words across all blocks.</summary>
    public int WordCount
    {
        get
        {
            int words = 0;
            for (int i = 0; i < Blocks.Length; i++)
            {
                string text = Blocks[i].PlainText;
                bool inWord = false;
                for (int j = 0; j < text.Length; j++)
                {
                    if (char.IsWhiteSpace(text[j]))
                    {
                        inWord = false;
                    }
                    else if (!inWord)
                    {
                        inWord = true;
                        words++;
                    }
                }
            }
            return words;
        }
    }

    /// <summary>Counts total characters across all block text.</summary>
    public int CharacterCount
    {
        get
        {
            int count = 0;
            for (int i = 0; i < Blocks.Length; i++)
            {
                count += Blocks[i].PlainText.Length;
            }
            return count;
        }
    }

    public static RichTextDocument Create(params RichTextBlock[] blocks) => new(blocks);

    public static RichTextDocument FromPlainText(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return new RichTextDocument([RichTextBlock.EmptyParagraph()]);
        }

        string normalized = text.Replace("\r\n", "\n", StringComparison.Ordinal).Replace('\r', '\n');
        string[] lines = normalized.Split('\n');
        var blocks = new List<RichTextBlock>(lines.Length);
        for (int i = 0; i < lines.Length; i++)
        {
            blocks.Add(RichTextBlock.CreateParagraph(lines[i]));
        }
        return new RichTextDocument(blocks);
    }

    public static RichTextDocument FromMarkdown(string? markdown) =>
        RichTextMarkdownConverter.FromMarkdown(markdown);

    public static RichTextDocument FromHtml(string? html) =>
        RichTextHtmlConverter.FromHtml(html);

    public static RichTextDocument FromJson(string json) =>
        RichTextJsonConverter.FromJson(json);

    public string ToMarkdown() => RichTextMarkdownConverter.ToMarkdown(this);

    public string ToHtml() => RichTextHtmlConverter.ToHtml(this);

    public string ToJson(bool indented = false) => RichTextJsonConverter.ToJson(this, indented);

    public RichTextDocument WithBlocks(IEnumerable<RichTextBlock> blocks) => new(blocks);

    public bool ContentEquals(RichTextDocument? other)
    {
        if (other is null) return false;
        if (ReferenceEquals(this, other)) return true;
        if (Blocks.Length != other.Blocks.Length) return false;
        for (int i = 0; i < Blocks.Length; i++)
        {
            if (!Blocks[i].ContentEquals(other.Blocks[i])) return false;
        }
        return true;
    }
}
