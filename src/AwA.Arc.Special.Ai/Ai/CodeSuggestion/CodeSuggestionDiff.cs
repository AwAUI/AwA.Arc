using System;
using System.Collections.Generic;

namespace AwA.Arc.Special.Ai;

/// <summary>One hunk as it applies to the file: clamped to the file and frozen for one layout pass.</summary>
internal sealed record CodeSuggestionSpan(
    CodeSuggestionHunk Hunk,
    string Id,
    int Start,
    int Remove,
    IReadOnlyList<string> Insert)
{
    /// <summary>The first original line after the removed ones.</summary>
    public int End => Start + Remove;
}

/// <summary>
/// Pure diff logic of <see cref="CodeSuggestion"/> (1:1 port of official <c>TKCode.Arc.CodeSuggestionDiff</c>):
/// splitting files into lines, turning hunks into non-overlapping sorted spans, synthesizing file lines for legacy
/// unanchored hunks, applying accepted spans, counting +/- lines, and resolving language/monogram metadata.
/// </summary>
internal static class CodeSuggestionDiff
{
    /// <summary>The file's lines, split on <c>\n</c> (a <c>\r</c> before it is dropped).</summary>
    public static string[] SplitLines(string? code) =>
        (code ?? string.Empty).Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

    /// <summary>
    /// Normalizes <paramref name="hunks"/> into non-overlapping, file-order spans clamped to <paramref name="lineCount"/>.
    /// Overlapping hunks after the first (or duplicate ids) are dropped.
    /// </summary>
    public static List<CodeSuggestionSpan> Normalize(IEnumerable<CodeSuggestionHunk> hunks, int lineCount)
    {
        var kept = new List<CodeSuggestionSpan>();
        var ids = new HashSet<string>(StringComparer.Ordinal);
        foreach (var hunk in hunks)
        {
            int rawStart = hunk.Start >= 0 ? hunk.Start : 0;
            int start = Math.Clamp(rawStart, 0, lineCount);
            int remove = Math.Clamp(hunk.EffectiveRemove, 0, lineCount - start);
            string id = string.IsNullOrEmpty(hunk.Id) ? "#" + kept.Count : hunk.Id;
            var span = new CodeSuggestionSpan(hunk, id, start, remove, hunk.Insert);
            if (!ids.Add(id) || ExistsOverlap(kept, span))
            {
                continue;
            }
            kept.Add(span);
        }
        kept.Sort(static (a, b) => a.Start.CompareTo(b.Start));
        return kept;
    }

    /// <summary>
    /// Builds a synthetic original line array and anchored spans for legacy hunks that specify
    /// <see cref="CodeSuggestionHunk.RemovedLines"/> / <see cref="CodeSuggestionHunk.AddedLines"/> without a full
    /// <see cref="CodeSuggestion.Code"/> file.
    /// </summary>
    public static (string[] Lines, List<CodeSuggestionSpan> Spans) SynthesizeFromLegacyHunks(IReadOnlyList<CodeSuggestionHunk> hunks)
    {
        var lines = new List<string>(hunks.Count * 4);
        var spans = new List<CodeSuggestionSpan>(hunks.Count);
        var ids = new HashSet<string>(StringComparer.Ordinal);

        for (int i = 0; i < hunks.Count; i++)
        {
            var hunk = hunks[i];
            string id = string.IsNullOrEmpty(hunk.Id) ? "#" + spans.Count : hunk.Id;
            if (!ids.Add(id))
            {
                continue;
            }
            int start = lines.Count;
            var removed = hunk.RemovedLines;
            int removeCount = removed?.Count ?? 0;
            if (removed is not null)
            {
                for (int r = 0; r < removed.Count; r++)
                {
                    lines.Add(removed[r] ?? string.Empty);
                }
            }
            spans.Add(new CodeSuggestionSpan(hunk, id, start, removeCount, hunk.Insert));
        }

        return (lines.ToArray(), spans);
    }

    /// <summary>Whether two spans touch the same lines.</summary>
    public static bool Overlaps(CodeSuggestionSpan a, CodeSuggestionSpan b)
    {
        if (a.Start == b.Start)
        {
            return true;
        }
        if (Math.Max(a.Start, b.Start) < Math.Min(a.End, b.End))
        {
            return true;
        }
        return (a.Remove == 0 && b.Start < a.Start && a.Start < b.End)
            || (b.Remove == 0 && a.Start < b.Start && b.Start < a.End);
    }

    private static bool ExistsOverlap(List<CodeSuggestionSpan> kept, CodeSuggestionSpan candidate)
    {
        for (int i = 0; i < kept.Count; i++)
        {
            if (Overlaps(kept[i], candidate))
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>The file with the spans <paramref name="applies"/> picks replaced by their new lines.</summary>
    public static string Apply(IReadOnlyList<string> lines, IReadOnlyList<CodeSuggestionSpan> spans, Func<CodeSuggestionSpan, bool> applies) =>
        string.Join('\n', ApplyLines(lines, spans, applies, null));

    /// <summary>
    /// The lines of the file with the spans <paramref name="applies"/> picks applied; <paramref name="firstInserted"/>,
    /// when given, receives for each span the index of its first new line in the result.
    /// </summary>
    public static List<string> ApplyLines(
        IReadOnlyList<string> lines,
        IReadOnlyList<CodeSuggestionSpan> spans,
        Func<CodeSuggestionSpan, bool> applies,
        int[]? firstInserted)
    {
        var result = new List<string>(lines.Count + 8);
        int cursor = 0;
        for (int i = 0; i < spans.Count; i++)
        {
            var span = spans[i];
            for (; cursor < span.Start && cursor < lines.Count; cursor++)
            {
                result.Add(lines[cursor]);
            }
            if (firstInserted is not null)
            {
                firstInserted[i] = result.Count;
            }
            if (applies(span))
            {
                for (int k = 0; k < span.Insert.Count; k++)
                {
                    result.Add(span.Insert[k] ?? string.Empty);
                }
                cursor = span.End;
            }
        }
        for (; cursor < lines.Count; cursor++)
        {
            result.Add(lines[cursor]);
        }
        return result;
    }

    /// <summary>Lines added and removed by the spans <paramref name="counts"/> picks.</summary>
    public static (int Added, int Removed) Count(IReadOnlyList<CodeSuggestionSpan> spans, Func<CodeSuggestionSpan, bool> counts)
    {
        int added = 0;
        int removed = 0;
        for (int i = 0; i < spans.Count; i++)
        {
            var span = spans[i];
            if (counts(span))
            {
                added += span.Insert.Count;
                removed += span.Remove;
            }
        }
        return (added, removed);
    }

    /// <summary>The language the highlighter gets for a file name: its extension (<c>fetch-invoice.ts</c> → <c>ts</c>).</summary>
    public static string LanguageOf(string? fileName)
    {
        if (string.IsNullOrEmpty(fileName))
        {
            return string.Empty;
        }
        int dot = fileName.LastIndexOf('.');
        return dot < 0 || dot == fileName.Length - 1 ? string.Empty : fileName[(dot + 1)..].ToLowerInvariant();
    }

    /// <summary>The letters of the language mark for a file name: <c>TS</c>, <c>JS</c>, <c>C#</c>, <c>PY</c>; empty without an extension.</summary>
    public static string MonogramOf(string? fileName)
    {
        string language = LanguageOf(fileName);
        return language switch
        {
            "" => string.Empty,
            "tsx" or "mts" or "cts" => "TS",
            "jsx" or "mjs" or "cjs" => "JS",
            "csx" or "cs" => "C#",
            _ => language.Length <= 2 ? language.ToUpperInvariant() : language[..2].ToUpperInvariant(),
        };
    }
}
