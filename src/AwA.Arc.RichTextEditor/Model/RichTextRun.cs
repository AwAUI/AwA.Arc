using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Text;

namespace AwA.Arc.RichTextEditor;

/// <summary>
/// An immutable styled run of text within a <see cref="RichTextBlock"/>.
/// Adjacent runs with identical formatting are automatically coalesced by <see cref="Normalize"/>.
/// </summary>
public sealed record RichTextRun(
    string Text,
    RichTextMarks Marks = RichTextMarks.None,
    string? LinkUrl = null,
    string? TextColor = null,
    string? BackgroundColor = null)
{
    /// <summary>Convenience alias for <see cref="TextColor"/>.</summary>
    public string? Color
    {
        get => TextColor;
        init => TextColor = value;
    }

    public int Length => Text.Length;

    /// <summary>Returns true when both runs share identical inline marks, link URL, and colors.</summary>
    public bool HasSameStyle(RichTextRun other) =>
        Marks == other.Marks &&
        string.Equals(LinkUrl, other.LinkUrl, StringComparison.Ordinal) &&
        string.Equals(TextColor, other.TextColor, StringComparison.Ordinal) &&
        string.Equals(BackgroundColor, other.BackgroundColor, StringComparison.Ordinal);

    /// <summary>Returns a copy of this run with empty strings normalized to null for optional style metadata.</summary>
    public RichTextRun Canonicalize()
    {
        string? link = string.IsNullOrWhiteSpace(LinkUrl) ? null : LinkUrl.Trim();
        string? fg = string.IsNullOrWhiteSpace(TextColor) ? null : TextColor.Trim();
        string? bg = string.IsNullOrWhiteSpace(BackgroundColor) ? null : BackgroundColor.Trim();
        var marks = Marks;
        if ((marks & (RichTextMarks.Superscript | RichTextMarks.Subscript)) == (RichTextMarks.Superscript | RichTextMarks.Subscript))
        {
            marks &= ~RichTextMarks.Subscript;
        }

        if (marks == Marks &&
            string.Equals(link, LinkUrl, StringComparison.Ordinal) &&
            string.Equals(fg, TextColor, StringComparison.Ordinal) &&
            string.Equals(bg, BackgroundColor, StringComparison.Ordinal))
        {
            return this;
        }

        return new RichTextRun(Text, marks, link, fg, bg);
    }

    /// <summary>
    /// Drops empty runs and merges adjacent runs that have identical formatting into a normalized <see cref="ImmutableArray{T}"/>.
    /// </summary>
    public static ImmutableArray<RichTextRun> Normalize(IEnumerable<RichTextRun>? runs)
    {
        if (runs is null)
        {
            return ImmutableArray<RichTextRun>.Empty;
        }

        var builder = ImmutableArray.CreateBuilder<RichTextRun>();
        foreach (var raw in runs)
        {
            if (raw is null || string.IsNullOrEmpty(raw.Text))
            {
                continue;
            }

            var run = raw.Canonicalize();
            if (builder.Count > 0 && builder[^1].HasSameStyle(run))
            {
                var prev = builder[^1];
                builder[^1] = prev with { Text = prev.Text + run.Text };
            }
            else
            {
                builder.Add(run);
            }
        }

        return builder.ToImmutable();
    }

    /// <summary>Extracts the plain text concatenation of a run sequence.</summary>
    public static string GetPlainText(ImmutableArray<RichTextRun> runs)
    {
        if (runs.IsDefaultOrEmpty)
        {
            return string.Empty;
        }
        if (runs.Length == 1)
        {
            return runs[0].Text;
        }

        int total = 0;
        for (int i = 0; i < runs.Length; i++)
        {
            total += runs[i].Text.Length;
        }

        var sb = new StringBuilder(total);
        for (int i = 0; i < runs.Length; i++)
        {
            sb.Append(runs[i].Text);
        }
        return sb.ToString();
    }

    /// <summary>Slices a run array by UTF-16 character range [<paramref name="start"/>, <paramref name="end"/>).</summary>
    public static ImmutableArray<RichTextRun> Slice(ImmutableArray<RichTextRun> runs, int start, int end)
    {
        if (runs.IsDefaultOrEmpty || start >= end)
        {
            return ImmutableArray<RichTextRun>.Empty;
        }

        var builder = ImmutableArray.CreateBuilder<RichTextRun>();
        int cursor = 0;
        for (int i = 0; i < runs.Length; i++)
        {
            var run = runs[i];
            int runStart = cursor;
            int runEnd = cursor + run.Text.Length;
            cursor = runEnd;

            if (runEnd <= start)
            {
                continue;
            }
            if (runStart >= end)
            {
                break;
            }

            int localStart = Math.Max(0, start - runStart);
            int localEnd = Math.Min(run.Text.Length, end - runStart);
            if (localEnd > localStart)
            {
                string sub = localStart == 0 && localEnd == run.Text.Length
                    ? run.Text
                    : run.Text.Substring(localStart, localEnd - localStart);
                builder.Add(run with { Text = sub });
            }
        }

        return Normalize(builder);
    }

    /// <summary>Replaces character range [<paramref name="start"/>, <paramref name="end"/>) with <paramref name="replacement"/> runs.</summary>
    public static ImmutableArray<RichTextRun> ReplaceRange(
        ImmutableArray<RichTextRun> runs,
        int start,
        int end,
        IEnumerable<RichTextRun>? replacement)
    {
        int totalLength = 0;
        if (!runs.IsDefaultOrEmpty)
        {
            for (int i = 0; i < runs.Length; i++)
            {
                totalLength += runs[i].Text.Length;
            }
        }

        int clampedStart = Math.Clamp(start, 0, totalLength);
        int clampedEnd = Math.Clamp(end, clampedStart, totalLength);

        var combined = new List<RichTextRun>();
        if (clampedStart > 0)
        {
            combined.AddRange(Slice(runs, 0, clampedStart));
        }
        if (replacement is not null)
        {
            combined.AddRange(replacement);
        }
        if (clampedEnd < totalLength)
        {
            combined.AddRange(Slice(runs, clampedEnd, totalLength));
        }
        return Normalize(combined);
    }

    /// <summary>Transforms every run overlapping [<paramref name="start"/>, <paramref name="end"/>).</summary>
    public static ImmutableArray<RichTextRun> TransformRange(
        ImmutableArray<RichTextRun> runs,
        int start,
        int end,
        Func<RichTextRun, RichTextRun> transform)
    {
        if (runs.IsDefaultOrEmpty || start >= end)
        {
            return runs.IsDefault ? ImmutableArray<RichTextRun>.Empty : runs;
        }

        var middle = Slice(runs, start, end);
        var updated = new List<RichTextRun>(middle.Length);
        for (int i = 0; i < middle.Length; i++)
        {
            updated.Add(transform(middle[i]));
        }
        return ReplaceRange(runs, start, end, updated);
    }
}
