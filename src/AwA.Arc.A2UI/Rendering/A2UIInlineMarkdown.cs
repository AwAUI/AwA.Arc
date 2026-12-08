using System;
using System.Collections.Generic;
using System.Text;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.A2UI;

/// <summary>
/// The "simple Markdown" of the basic catalog's Text component: a leading <c>#</c> to <c>###</c> makes a heading;
/// <c>**bold**</c>, <c>*italic*</c> and <c>`code`</c> inline. Everything else is plain text; no links, no HTML.
/// </summary>
public static class A2UIInlineMarkdown
{
    public readonly record struct InlineSegment(string Text, bool Bold, bool Italic, bool Code);

    public readonly record struct ParsedInlineMarkdown(int HeadingLevel, IReadOnlyList<InlineSegment> Segments);

    /// <summary>Parses inline Markdown into heading level (0..3) and formatted runs.</summary>
    public static ParsedInlineMarkdown Parse(string? text)
    {
        text ??= string.Empty;
        int level = 0;
        while (level < text.Length && level < 3 && text[level] == '#')
        {
            level++;
        }

        if (level > 0 && level < text.Length && text[level] == ' ')
        {
            text = text[(level + 1)..];
        }
        else
        {
            level = 0;
        }

        var segments = new List<InlineSegment>();
        if (text.IndexOfAny(['*', '`']) < 0)
        {
            segments.Add(new InlineSegment(text, false, false, false));
            return new ParsedInlineMarkdown(level, segments);
        }

        int i = 0;
        var plain = new StringBuilder();
        while (i < text.Length)
        {
            if (TryMarker(text, i, "**", out int boldEnd))
            {
                Flush(segments, plain);
                segments.Add(new InlineSegment(text[(i + 2)..boldEnd], Bold: true, Italic: false, Code: false));
                i = boldEnd + 2;
                continue;
            }

            if (TryMarker(text, i, "*", out int italicEnd))
            {
                Flush(segments, plain);
                segments.Add(new InlineSegment(text[(i + 1)..italicEnd], Bold: false, Italic: true, Code: false));
                i = italicEnd + 1;
                continue;
            }

            if (TryMarker(text, i, "`", out int codeEnd))
            {
                Flush(segments, plain);
                segments.Add(new InlineSegment(text[(i + 1)..codeEnd], Bold: false, Italic: false, Code: true));
                i = codeEnd + 1;
                continue;
            }

            plain.Append(text[i]);
            i++;
        }

        Flush(segments, plain);
        return new ParsedInlineMarkdown(level, segments);
    }

    /// <summary>Builds an AwAUI <see cref="Node"/> rendering the inline Markdown text.</summary>
    public static Node BuildNode(string? text, string? variant = null)
    {
        var parsed = Parse(text);
        bool caption = string.Equals(variant, "caption", StringComparison.Ordinal);

        string sizeClass = parsed.HeadingLevel switch
        {
            1 => "text-xl font-semibold tracking-tight",
            2 => "text-lg font-semibold",
            3 => "text-base font-semibold",
            _ => caption ? "text-xs opacity-75" : "text-sm",
        };

        var children = new NodeList(parsed.Segments.Count);
        foreach (var seg in parsed.Segments)
        {
            if (seg.Code)
            {
                children.Add(new Span
                {
                    Class = "rounded bg-surface-muted px-1 py-0.5 font-mono text-[0.9em]",
                    Children = [new UIText(seg.Text)],
                });
            }
            else if (seg.Bold)
            {
                children.Add(new Span
                {
                    Class = "font-semibold",
                    Children = [new UIText(seg.Text)],
                });
            }
            else if (seg.Italic)
            {
                children.Add(new Span
                {
                    Class = "italic",
                    Children = [new UIText(seg.Text)],
                });
            }
            else
            {
                children.Add(new UIText(seg.Text));
            }
        }

        var container = new Div
        {
            Class = sizeClass + " break-words",
            Children = children,
        };
        container.Attributes["data-slot"] = "a2ui-text";
        if (parsed.HeadingLevel > 0)
        {
            container.Attributes["data-heading"] = parsed.HeadingLevel.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
        return container;
    }

    private static bool TryMarker(string text, int at, string marker, out int end)
    {
        end = -1;
        if (string.CompareOrdinal(text, at, marker, 0, marker.Length) != 0 || at + marker.Length >= text.Length)
        {
            return false;
        }

        if (marker == "*" && text[at + 1] == '*')
        {
            return false;
        }

        end = text.IndexOf(marker, at + marker.Length, StringComparison.Ordinal);
        return end > at + marker.Length;
    }

    private static void Flush(List<InlineSegment> segments, StringBuilder plain)
    {
        if (plain.Length > 0)
        {
            segments.Add(new InlineSegment(plain.ToString(), false, false, false));
            plain.Clear();
        }
    }
}
