using System;
using System.Buffers;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AwAUI;

namespace AwA.Arc.Pdf;

public readonly record struct PdfSearchOptions(bool MatchCase = false, bool WholeWord = false);

public sealed class PdfSearchMatch
{
    public PdfSearchMatch(int pageIndex, int start, int length, Rect[] rects)
    {
        PageIndex = pageIndex;
        Start = start;
        Length = length;
        Rects = rects;
    }

    public int PageIndex { get; }
    public int Start { get; }
    public int Length { get; }
    public Rect[] Rects { get; }

    public Rect Bounds
    {
        get
        {
            Rect bounds = default;
            for (int i = 0; i < Rects.Length; i++)
            {
                if (i == 0) bounds = Rects[i];
                else
                {
                    float l = MathF.Min(bounds.Left, Rects[i].Left);
                    float t = MathF.Min(bounds.Top, Rects[i].Top);
                    float r = MathF.Max(bounds.Right, Rects[i].Right);
                    float b = MathF.Max(bounds.Bottom, Rects[i].Bottom);
                    bounds = new Rect(l, t, r - l, b - t);
                }
            }
            return bounds;
        }
    }
}

/// <summary>Full-document NFKC/hyphen-aware text searcher operating uniformly over <see cref="PdfPageText"/>.</summary>
public sealed class PdfSearcher
{
    private readonly PdfPageTextCache _pages;
    private readonly int _pageCount;
    private readonly ConditionalWeakTable<PdfPageText, PdfNormalizedText> _folded = new();
    private readonly ConditionalWeakTable<PdfPageText, PdfNormalizedText> _exact = new();

    public PdfSearcher(PdfPageTextCache pages, int pageCount)
    {
        _pages = pages ?? throw new ArgumentNullException(nameof(pages));
        _pageCount = pageCount;
    }

    public static string PrepareQuery(string query, bool matchCase)
    {
        string text = PdfTextNormalizer.Normalize(query ?? string.Empty, matchCase).Text;
        return string.IsNullOrWhiteSpace(text) ? string.Empty : text;
    }

    public static List<(int Start, int Length)> Find(string normalizedText, string preparedQuery, bool wholeWord)
    {
        var found = new List<(int, int)>();
        if (preparedQuery.Length == 0) return found;
        int at = 0;
        while (at <= normalizedText.Length - preparedQuery.Length)
        {
            int hit = normalizedText.IndexOf(preparedQuery, at, StringComparison.Ordinal);
            if (hit < 0) break;
            if (!wholeWord || IsWholeWord(normalizedText, hit, preparedQuery.Length))
            {
                found.Add((hit, preparedQuery.Length));
                at = hit + preparedQuery.Length;
            }
            else
            {
                at = hit + 1;
            }
        }
        return found;
    }

    internal static List<(int Start, int Length)> FindOriginal(PdfNormalizedText normalized, string preparedQuery, bool wholeWord)
    {
        var found = Find(normalized.Text, preparedQuery, wholeWord);
        var ranges = new List<(int Start, int Length)>(found.Count);
        foreach (var (start, length) in found)
        {
            var range = normalized.ToOriginal(start, length);
            if (ranges.Count == 0 || ranges[^1] != range)
            {
                ranges.Add(range);
            }
        }
        return ranges;
    }

    public PdfSearchMatch[] FindOnPage(int pageIndex, PdfPageText page, string preparedQuery, PdfSearchOptions options)
    {
        if (preparedQuery.Length == 0) return [];
        var normalized = options.MatchCase
            ? _exact.GetValue(page, static p => PdfTextNormalizer.Normalize(p.Text, matchCase: true))
            : _folded.GetValue(page, static p => PdfTextNormalizer.Normalize(p.Text, matchCase: false));

        var ranges = FindOriginal(normalized, preparedQuery, options.WholeWord);
        var results = new PdfSearchMatch[ranges.Count];
        for (int i = 0; i < ranges.Count; i++)
        {
            var (start, length) = ranges[i];
            var rects = page.GetRects(start, length);
            var arr = new Rect[rects.Count];
            for (int r = 0; r < rects.Count; r++) arr[r] = rects[r];
            results[i] = new PdfSearchMatch(pageIndex, start, length, arr);
        }
        return results;
    }

    public async Task<IReadOnlyList<PdfSearchMatch>> SearchAllAsync(
        string query,
        PdfSearchOptions options = default,
        CancellationToken cancellationToken = default)
    {
        string prepared = PrepareQuery(query, options.MatchCase);
        if (prepared.Length == 0) return [];
        var all = new List<PdfSearchMatch>();
        for (int p = 0; p < _pageCount; p++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var pageText = await _pages.GetAsync(p, cancellationToken).ConfigureAwait(false);
            var pageMatches = FindOnPage(p, pageText, prepared, options);
            all.AddRange(pageMatches);
        }
        return all;
    }

    private static bool IsWholeWord(string text, int start, int length)
    {
        var first = PdfTextCharacters.RuneAt(text, start);
        if (!PdfTextCharacters.IsCjk(first.Value) && start > 0 && TryRuneBefore(text, start, out var before)
            && PdfTextCharacters.IsWordCharacter(before) && !PdfTextCharacters.IsCjk(before.Value) && PdfTextCharacters.IsWordCharacter(first))
        {
            return false;
        }
        int end = start + length;
        if (end >= text.Length || !TryRuneBefore(text, end, out var last) || PdfTextCharacters.IsCjk(last.Value) || !PdfTextCharacters.IsWordCharacter(last))
        {
            return true;
        }
        var after = PdfTextCharacters.RuneAt(text, end);
        return !PdfTextCharacters.IsWordCharacter(after) || PdfTextCharacters.IsCjk(after.Value);
    }

    private static bool TryRuneBefore(string text, int index, out Rune rune)
        => Rune.DecodeLastFromUtf16(text.AsSpan(0, index), out rune, out _) == OperationStatus.Done;
}
