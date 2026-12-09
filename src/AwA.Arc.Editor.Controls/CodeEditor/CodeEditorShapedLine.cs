using System.Buffers;
using System.Text;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwA.Arc.Editor;
using TokenFontStyle = AwA.Arc.Editor.Tokens.FontStyle;

namespace AwA.Arc;

/// <summary>
/// One view line ready to draw on AwAUI <see cref="DrawingContext"/>, with exact 1-based column ↔ x mapping:
/// <list type="bullet">
/// <item><b>Fast path</b> (printable ASCII + tabs, plain font style): direct <see cref="FontFace"/> ASCII glyph table
/// lookup into batched <see cref="GlyphRun"/> calls — zero shaping and zero <see cref="TextLayout"/> allocation.</item>
/// <item><b>Fallback path</b> (CJK, Emoji, RTL, combining marks, or Bold/Italic/Underline/Strikethrough tokens):
/// chunked <see cref="ParagraphBuilder"/> / <see cref="TextLayout"/> with real advances and hit-testing.</item>
/// </list>
/// </summary>
internal sealed class CodeEditorShapedLine : IDisposable
{
    private static readonly SearchValues<char> s_fastPathChars = SearchValues.Create(
        "\t !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~");

    private readonly CodeEditorTextCache _cache;
    private readonly CodeEditorTextMetrics _metrics;
    private readonly int _contentLength;
    private readonly int[]? _offsetToIndex;
    private readonly Piece[] _pieces;
    private readonly CodeEditorLineColors? _colors;

    internal CodeEditorShapedLine(CodeEditorTextCache cache, string content, int tabSize, CodeEditorLineColors? colors = null)
    {
        _cache = cache;
        _metrics = cache.Metrics;
        _contentLength = content.Length;
        _colors = colors;
        IsFastPath = _metrics.SupportsFastPath && IsFastPathText(content) && colors is not { HasFontStyle: true };
        if (IsFastPath)
        {
            (Text, _offsetToIndex) = ExpandAsciiTabs(content, tabSize);
            _pieces = CreateGridPieces(Text.Length, _metrics.CharWidth);
        }
        else
        {
            (Text, _offsetToIndex, _pieces) = ExpandFallback(content, tabSize, _metrics.CharWidth);
        }
    }

    internal string Text { get; }
    internal bool IsFastPath { get; }
    internal int PieceCount => _pieces.Length;
    internal double Width => GetX(_contentLength + 1);

    internal double GetX(int column)
    {
        var index = ToIndex(Math.Clamp(column - 1, 0, _contentLength));
        if (IsFastPath || Text.Length == 0)
        {
            return index * _metrics.CharWidth;
        }
        var piece = _pieces[FindPieceByIndex(index)];
        var layout = piece.Layout ?? GetLayout(piece, _cache.DefaultForeground);
        var local = Math.Clamp(index - piece.Start, 0, piece.Length);
        return piece.Origin + layout.GetCaretRect(new AwAUI.Text.TextPosition(local)).X;
    }

    internal int GetColumn(double x)
    {
        int index;
        if (IsFastPath || Text.Length == 0)
        {
            index = (int)Math.Round(Math.Max(0, x) / _metrics.CharWidth);
        }
        else
        {
            var piece = _pieces[FindPieceByX(x)];
            var layout = piece.Layout ?? GetLayout(piece, _cache.DefaultForeground);
            var hit = layout.HitTest(new Point((float)Math.Max(0, x - piece.Origin), (float)(_metrics.LineHeight * 0.5)));
            index = piece.Start + hit.Offset;
        }
        return ToOffset(Math.Clamp(index, 0, Text.Length)) + 1;
    }

    internal void Draw(DrawingContext dc, Color defaultForeground, double originX, double top, double visibleLeft, double visibleRight)
    {
        if (Text.Length == 0) return;

        var margin = _pieces.Length > 1 && !IsFastPath ? CodeEditorTextCache.ChunkLength * _metrics.CharWidth : 0;
        foreach (var piece in _pieces)
        {
            if (piece.End < visibleLeft - margin || piece.Origin > visibleRight + margin)
            {
                continue;
            }

            if (IsFastPath)
            {
                var runs = GetGlyphRuns(piece, defaultForeground);
                var baseX = (float)(originX + piece.Origin);
                var baseY = (float)(top + _metrics.Baseline);
                for (var i = 0; i < runs.Count; i++)
                {
                    var (colorId, run) = runs[i];
                    var color = _cache.ResolveColor(colorId, defaultForeground);
                    dc.DrawGlyphRun(run, new Point(baseX, baseY), color);
                }
            }
            else
            {
                var layout = GetLayout(piece, defaultForeground);
                var yOff = (float)(top + Math.Max(0, (_metrics.LineHeight - layout.Height) * 0.5));
                layout.Paint(dc, new Point((float)(originX + piece.Origin), yOff));
            }
        }
    }

    [ThreadStatic]
    private static List<ushort>? t_glyphScratch;
    [ThreadStatic]
    private static List<Point>? t_posScratch;

    private List<(int ColorId, GlyphRun Run)> GetGlyphRuns(Piece piece, Color defaultForeground)
    {
        if (piece.GlyphRuns is not null) return piece.GlyphRuns;

        var face = _metrics.Face!;
        var table = _metrics.AsciiGlyphs!;
        var charW = (float)_metrics.CharWidth;
        var fontSize = (float)_metrics.FontSize;
        var runs = new List<(int ColorId, GlyphRun Run)>(4);

        var start = piece.Start;
        var end = piece.Start + piece.Length;
        var glyphs = t_glyphScratch ??= new List<ushort>(128);
        var positions = t_posScratch ??= new List<Point>(128);
        glyphs.Clear();
        positions.Clear();

        var currentColor = -1;
        void Flush()
        {
            if (glyphs.Count == 0) return;
            runs.Add((currentColor, new GlyphRun(face, fontSize, glyphs.ToArray(), positions.ToArray())));
            glyphs.Clear();
            positions.Clear();
        }

        // O(L) single-pointer sweep over both _offsetToIndex (tabs) and _colors (tokens)
        var tokenIdx = 0;
        var tokenCount = _colors?.Count ?? 0;
        var tokenEnd = tokenCount > 0 ? _colors!.GetEndOffset(0) : int.MaxValue;
        var tokenColor = tokenCount > 0 ? _colors!.GetForeground(0) : 1;
        var map = _offsetToIndex;
        var offsetCursor = map is null ? start : ToOffset(start);

        for (var i = start; i < end; i++)
        {
            var ch = Text[i];
            if (map is not null)
            {
                while (offsetCursor + 1 < map.Length && map[offsetCursor + 1] <= i)
                {
                    offsetCursor++;
                }
            }
            else
            {
                offsetCursor = i;
            }

            if (ch == ' ') continue;

            while (tokenIdx + 1 < tokenCount && offsetCursor >= tokenEnd)
            {
                tokenIdx++;
                tokenEnd = _colors!.GetEndOffset(tokenIdx);
                tokenColor = _colors.GetForeground(tokenIdx);
            }
            var colorId = tokenColor;
            if (colorId != currentColor)
            {
                Flush();
                currentColor = colorId;
            }
            var gid = ch < table.Length ? table[ch] : (ushort)0;
            if (gid != 0)
            {
                glyphs.Add(gid);
                positions.Add(new Point((i - start) * charW, 0));
            }
        }
        Flush();

        piece.GlyphRuns = runs;
        return runs;
    }

    private TextLayout GetLayout(Piece piece, Color defaultForeground)
    {
        if (piece.Layout is not null && piece.LayoutForeground == defaultForeground)
        {
            return piece.Layout;
        }

        var lineHeight = LineHeight.Pixels((float)_metrics.LineHeight);
        var baseStyle = new TextStyle
        {
            FontFamilies = _metrics.FontFamilies,
            FontSize = (float)_metrics.FontSize,
            LineHeight = lineHeight,
            Color = defaultForeground,
        };
        var pb = new ParagraphBuilder(new ParagraphStyle
        {
            TextStyle = baseStyle,
            TextAlign = TextAlign.Left,
            LineHeight = lineHeight,
            WhiteSpace = WhiteSpace.Pre,
        }, _metrics.Engine);

        var pStart = piece.Start;
        var pEnd = piece.Start + piece.Length;
        if (_colors is null || _colors.Count == 0)
        {
            pb.PushStyle(baseStyle);
            pb.AddText(Text.AsSpan(pStart, piece.Length));
            pb.Pop();
        }
        else
        {
            var cursor = pStart;
            for (var t = 0; t < _colors.Count && cursor < pEnd; t++)
            {
                var tokenEndIdx = Math.Min(pEnd, ToIndex(Math.Min(_contentLength, _colors.GetEndOffset(t))));
                if (tokenEndIdx <= cursor) continue;

                var color = _cache.ResolveColor(_colors.GetForeground(t), defaultForeground);
                var fs = _colors.GetFontStyle(t);
                if (color == defaultForeground && fs == TokenFontStyle.None)
                {
                    pb.PushStyle(baseStyle);
                }
                else
                {
                    var deco = TextDecorationLine.None;
                    if ((fs & TokenFontStyle.Underline) != 0) deco |= TextDecorationLine.Underline;
                    if ((fs & TokenFontStyle.Strikethrough) != 0) deco |= TextDecorationLine.LineThrough;

                    pb.PushStyle(new TextStyle
                    {
                        FontFamilies = _metrics.FontFamilies,
                        FontSize = (float)_metrics.FontSize,
                        LineHeight = lineHeight,
                        Color = color,
                        FontWeight = (fs & TokenFontStyle.Bold) != 0 ? FontWeight.Bold : FontWeight.Normal,
                        FontStyle = (fs & TokenFontStyle.Italic) != 0 ? FontStyle.Italic : FontStyle.Normal,
                        Decoration = deco,
                    });
                }
                pb.AddText(Text.AsSpan(cursor, tokenEndIdx - cursor));
                pb.Pop();
                cursor = tokenEndIdx;
            }
            if (cursor < pEnd)
            {
                pb.PushStyle(baseStyle);
                pb.AddText(Text.AsSpan(cursor, pEnd - cursor));
                pb.Pop();
            }
        }

        var layout = pb.Build();
        layout.Layout(float.PositiveInfinity);
        piece.Layout = layout;
        piece.LayoutForeground = defaultForeground;
        return layout;
    }

    private int ToIndex(int contentOffset) =>
        _offsetToIndex is null ? contentOffset : _offsetToIndex[Math.Clamp(contentOffset, 0, _offsetToIndex.Length - 1)];

    private int ToOffset(int expandedIndex)
    {
        if (_offsetToIndex is null) return Math.Clamp(expandedIndex, 0, _contentLength);
        var lo = 0;
        var hi = _offsetToIndex.Length - 1;
        while (lo < hi)
        {
            var mid = (lo + hi + 1) >>> 1;
            if (_offsetToIndex[mid] <= expandedIndex) lo = mid;
            else hi = mid - 1;
        }
        return lo;
    }

    private int FindPieceByIndex(int index)
    {
        for (var i = 0; i < _pieces.Length; i++)
        {
            if (index < _pieces[i].Start + _pieces[i].Length || i == _pieces.Length - 1) return i;
        }
        return 0;
    }

    private int FindPieceByX(double x)
    {
        for (var i = 0; i < _pieces.Length; i++)
        {
            if (x < _pieces[i].End || i == _pieces.Length - 1) return i;
        }
        return 0;
    }

    private static bool IsFastPathText(string text) => text.AsSpan().IndexOfAnyExcept(s_fastPathChars) < 0;

    private static (string Expanded, int[]? Map) ExpandAsciiTabs(string content, int tabSize)
    {
        if (!content.Contains('\t')) return (content, null);

        var tab = Math.Max(1, tabSize);
        var sb = new StringBuilder(content.Length + 16);
        var map = new int[content.Length + 1];
        for (var i = 0; i < content.Length; i++)
        {
            map[i] = sb.Length;
            if (content[i] == '\t')
            {
                var spaces = tab - (sb.Length % tab);
                sb.Append(' ', spaces);
            }
            else
            {
                sb.Append(content[i]);
            }
        }
        map[content.Length] = sb.Length;
        return (sb.ToString(), map);
    }

    private static Piece[] CreateGridPieces(int length, double charWidth)
    {
        if (length <= CodeEditorTextCache.LongLineLength)
        {
            return [new Piece(0, length, 0, length * charWidth)];
        }
        var count = (length + CodeEditorTextCache.ChunkLength - 1) / CodeEditorTextCache.ChunkLength;
        var pieces = new Piece[count];
        for (var i = 0; i < count; i++)
        {
            var start = i * CodeEditorTextCache.ChunkLength;
            var len = Math.Min(CodeEditorTextCache.ChunkLength, length - start);
            pieces[i] = new Piece(start, len, start * charWidth, (start + len) * charWidth);
        }
        return pieces;
    }

    private static (string Expanded, int[]? Map, Piece[] Pieces) ExpandFallback(string content, int tabSize, double charWidth)
    {
        var tab = Math.Max(1, tabSize);
        string expanded;
        int[]? map;
        if (!content.Contains('\t'))
        {
            expanded = content;
            map = null;
        }
        else
        {
            var sb = new StringBuilder(content.Length + 16);
            map = new int[content.Length + 1];
            var visCol = 0;
            for (var i = 0; i < content.Length; i++)
            {
                map[i] = sb.Length;
                var ch = content[i];
                if (ch == '\t')
                {
                    var spaces = tab - (visCol % tab);
                    sb.Append(' ', spaces);
                    visCol += spaces;
                }
                else
                {
                    sb.Append(ch);
                    visCol += IsWideChar(ch) ? 2 : 1;
                }
            }
            map[content.Length] = sb.Length;
            expanded = sb.ToString();
        }

        if (expanded.Length <= CodeEditorTextCache.LongLineLength)
        {
            return (expanded, map, [new Piece(0, expanded.Length, 0, Math.Max(expanded.Length * charWidth * 2, 1))]);
        }

        var pieces = new List<Piece>();
        var pos = 0;
        var vis = 0;
        while (pos < expanded.Length)
        {
            var start = pos;
            var startVis = vis;
            var targetEnd = Math.Min(expanded.Length, pos + CodeEditorTextCache.ChunkLength);
            if (targetEnd < expanded.Length && char.IsHighSurrogate(expanded[targetEnd - 1]))
            {
                targetEnd++;
            }
            for (var k = start; k < targetEnd; k++) vis += IsWideChar(expanded[k]) ? 2 : 1;
            pieces.Add(new Piece(start, targetEnd - start, startVis * charWidth, vis * charWidth));
            pos = targetEnd;
        }
        return (expanded, map, [.. pieces]);
    }

    private static bool IsWideChar(char c) => c >= 0x1100 && (
        (c <= 0x115F) || (c >= 0x2E80 && c <= 0xA4CF) || (c >= 0xAC00 && c <= 0xD7A3) ||
        (c >= 0xF900 && c <= 0xFAFF) || (c >= 0xFE10 && c <= 0xFE6F) || (c >= 0xFF00 && c <= 0xFF60));

    public void Dispose()
    {
        foreach (var p in _pieces)
        {
            p.GlyphRuns = null;
            p.Layout = null;
        }
    }

    private sealed class Piece(int start, int length, double origin, double end)
    {
        public int Start { get; } = start;
        public int Length { get; } = length;
        public double Origin { get; } = origin;
        public double End { get; } = end;
        public List<(int ColorId, GlyphRun Run)>? GlyphRuns;
        public TextLayout? Layout;
        public Color LayoutForeground;
    }
}
