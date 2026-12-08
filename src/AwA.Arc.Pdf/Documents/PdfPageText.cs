using System;
using System.Collections.Generic;
using AwAUI;

namespace AwA.Arc.Pdf;

/// <summary>
/// Extracted text of one PDF page with per-UTF-16-unit bounding rectangles in page coordinates (origin top-left).
/// Enables uniform search, hit-testing, word selection, and multi-line highlight geometry across backends.
/// </summary>
public sealed class PdfPageText
{
    private readonly Rect[] _boxes;
    private IReadOnlyList<Rect>? _lines;

    public PdfPageText(string text, Rect[] charBoxes)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(charBoxes);
        if (text.Length != charBoxes.Length)
        {
            throw new ArgumentException("There must be one box per UTF-16 unit of the text.", nameof(charBoxes));
        }

        Text = text;
        _boxes = charBoxes;
    }

    public string Text { get; }
    public IReadOnlyList<Rect> CharBoxes => _boxes;

    public int HitTest(Point pointInPage)
    {
        int best = -1;
        double bestDist = double.PositiveInfinity;
        for (int i = 0; i < _boxes.Length; i++)
        {
            var box = _boxes[i];
            if (IsEmpty(box)) continue;
            double dx = Math.Max(Math.Max(box.Left - pointInPage.X, 0), pointInPage.X - box.Right);
            double dy = Math.Max(Math.Max(box.Top - pointInPage.Y, 0), pointInPage.Y - box.Bottom);
            double dist = dx * dx + dy * dy;
            if (dist < bestDist)
            {
                bestDist = dist;
                best = i;
            }
        }
        return best;
    }

    public IReadOnlyList<Rect> GetRects(int start, int length)
    {
        int from = Math.Clamp(start, 0, _boxes.Length);
        int to = (int)Math.Clamp((long)from + Math.Max(length, 0), from, _boxes.Length);
        var rects = new List<Rect>();
        Rect? line = null;
        for (int i = from; i < to; i++)
        {
            if (Text[i] is '\n' or '\r')
            {
                Flush(rects, ref line);
                continue;
            }
            var box = _boxes[i];
            if (IsEmpty(box)) continue;
            if (line is { } cur && !ContinuesLine(cur, box))
            {
                Flush(rects, ref line);
            }
            line = line is { } open ? Union(open, box) : box;
        }
        Flush(rects, ref line);
        return rects;
    }

    public bool IsOverText(Point pointInPage)
    {
        var lines = _lines ??= GetRects(0, _boxes.Length);
        for (int i = 0; i < lines.Count; i++)
        {
            var r = lines[i];
            if (pointInPage.X >= r.Left - 1f && pointInPage.X <= r.Right + 1f &&
                pointInPage.Y >= r.Top - 1f && pointInPage.Y <= r.Bottom + 1f)
            {
                return true;
            }
        }
        return false;
    }

    public int CaretAt(Point pointInPage)
    {
        int hit = HitTest(pointInPage);
        if (hit < 0) return 0;
        float midX = _boxes[hit].Left + _boxes[hit].Width * 0.5f;
        if (pointInPage.X <= midX) return hit;
        return hit + 1 < Text.Length && char.IsSurrogatePair(Text[hit], Text[hit + 1]) ? hit + 2 : hit + 1;
    }

    public (int Start, int End) WordAt(int index)
    {
        if (Text.Length == 0) return (0, 0);
        int at = Math.Clamp(index, 0, Text.Length - 1);
        if (char.IsLowSurrogate(Text[at]) && at > 0) at--;
        var kind = PdfTextCharacters.KindAt(Text, at);
        int start = at;
        int end = at + PdfTextCharacters.LengthAt(Text, at);
        if (kind == PdfCharacterKind.Other) return (start, end);

        while (start > 0)
        {
            int prev = char.IsLowSurrogate(Text[start - 1]) && start > 1 ? start - 2 : start - 1;
            if (PdfTextCharacters.KindAt(Text, prev) != kind) break;
            start = prev;
        }
        while (end < Text.Length && PdfTextCharacters.KindAt(Text, end) == kind)
        {
            end += PdfTextCharacters.LengthAt(Text, end);
        }
        return (start, end);
    }

    private static bool IsEmpty(Rect r) => r.Width <= 0f || r.Height <= 0f;

    private static bool ContinuesLine(Rect line, Rect next)
    {
        float overlap = MathF.Min(line.Bottom, next.Bottom) - MathF.Max(line.Top, next.Top);
        float minH = MathF.Min(line.Height, next.Height);
        if (overlap < minH * 0.5f) return false;
        if (next.Left + 2f < line.Left) return false;
        if (next.Left - line.Right > MathF.Max(line.Height, next.Height) * 2.5f) return false;
        return true;
    }

    private static Rect Union(Rect a, Rect b)
    {
        float left = MathF.Min(a.Left, b.Left);
        float top = MathF.Min(a.Top, b.Top);
        float right = MathF.Max(a.Right, b.Right);
        float bottom = MathF.Max(a.Bottom, b.Bottom);
        return new Rect(left, top, right - left, bottom - top);
    }

    private static void Flush(List<Rect> rects, ref Rect? line)
    {
        if (line is { } rect)
        {
            rects.Add(rect);
            line = null;
        }
    }
}
