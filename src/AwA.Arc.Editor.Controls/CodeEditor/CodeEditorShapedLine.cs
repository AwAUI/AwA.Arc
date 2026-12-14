using System.Buffers;
using System.Runtime.CompilerServices;
using System.Text;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Text;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Model;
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
    private Piece[] _pieces;
    private readonly CodeEditorLineColors? _colors;

    private readonly LineTextSource _gridSource;
    private readonly string? _expanded;
    private readonly List<TabStop>? _tabs;
    private readonly record struct TabStop(int Offset, int Extra)
    {
        public int End => Offset + 1 + Extra;
    }
    private int DisplayLength => _expanded?.Length ?? _gridSource.Length + (_tabs?[^1].Extra ?? 0);

    internal CodeEditorShapedLine(CodeEditorTextCache cache, LineTextSource source, int tabSize, CodeEditorLineColors? colors = null)
    {
        _cache = cache;
        _metrics = cache.Metrics;
        _contentLength = source.Length;
        _colors = colors;
        if (source.IsSegmented)
        {
            _gridSource = source;
            int tab = Math.Max(1, tabSize);
            if (_metrics.SupportsFastPath && colors is not { HasFontStyle: true } && TryScanGrid(source, tab, out var tabs))
            {
                _tabs = tabs;
                IsFastPath = true;
                _pieces = [];
            }
            else
            {
                _tabs = ScanFallbackTabs(source, tab);
                _pieces = CreateFallbackPieces();
            }
            return;
        }
        var content = source.ToString();
        IsFastPath = _metrics.SupportsFastPath && IsFastPathText(content) && colors is not { HasFontStyle: true };
        if (IsFastPath)
        {
            (_expanded, _offsetToIndex) = ExpandAsciiTabs(content, tabSize);
            _pieces = Text.Length > CodeEditorTextCache.LongLineLength
                ? [] : [new Piece(0, Text.Length, 0, Text.Length * _metrics.CharWidth)];
        }
        else
        {
            (_expanded, _offsetToIndex, _pieces) = ExpandFallback(content, tabSize, _metrics.CharWidth);
        }
    }

    internal string Text => _expanded ?? (_tabs is null ? _gridSource.ToString() :
        string.Create(DisplayLength, this, static (dest, line) => line.CopyExpanded(0, dest)));
    internal bool IsFastPath { get; }
    internal bool IsOwnedByCache { get; set; }
    internal int PieceCount => IsFastPath && DisplayLength > CodeEditorTextCache.LongLineLength
        ? (DisplayLength - 1) / CodeEditorTextCache.ChunkLength + 1 : _pieces.Length;
    internal int MaterializedPieceCount => _pieces.Length;
    internal double Width => GetX(_contentLength + 1);

    // Use the same conservative overscan as Draw. Hit testing only the two
    // viewport edges would miss some logical offsets in bidirectional text.
    internal (int Start, int End) VisibleOffsets(double left, double right)
    {
        if (IsFastPath || DisplayLength == 0) return (0, 0);
        double margin = CodeEditorTextCache.ChunkLength * _metrics.CharWidth;
        var first = _pieces[FindPieceByX(left - margin)];
        var last = _pieces[FindPieceByX(right + margin)];
        return (ToOffset(first.Start), ToOffset(last.Start + last.Length));
    }

    internal double GetX(int column)
    {
        var index = ToIndex(Math.Clamp(column - 1, 0, _contentLength));
        if (IsFastPath || DisplayLength == 0)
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
        if (IsFastPath || DisplayLength == 0)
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
        return ToOffset(Math.Clamp(index, 0, DisplayLength)) + 1;
    }

    internal void Draw(DrawingContext dc, Color defaultForeground, double originX, double top, double visibleLeft, double visibleRight)
    {
        if (DisplayLength == 0) return;

        if (IsFastPath && DisplayLength > CodeEditorTextCache.LongLineLength)
            EnsureGridWindow(visibleLeft, visibleRight);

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

        int chunkStart = _tabs is null ? start : ToOffset(start);
        ReadOnlySpan<char> chunk = _expanded is null ? _gridSource.Read(chunkStart) : _expanded.AsSpan(start);
        for (var i = start; i < end; i++)
        {
            int index = _tabs is null ? i : ToOffset(i);
            if (index - chunkStart == chunk.Length)
            {
                chunk = _gridSource.Read(index);
                chunkStart = index;
            }
            var ch = chunk[index - chunkStart];
            if (map is not null)
            {
                while (offsetCursor + 1 < map.Length && map[offsetCursor + 1] <= i)
                {
                    offsetCursor++;
                }
            }
            else
            {
                offsetCursor = index;
            }

            if (ch is ' ' or '\t') continue;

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
        ReadOnlySpan<char> contiguous = _expanded is not null ? _expanded.AsSpan(pStart) :
            _tabs is null ? _gridSource.Read(pStart) : default;
        char[]? rented = null;
        try
        {
            Span<char> scratch = contiguous.Length >= piece.Length ? default : piece.Length <= CodeEditorTextCache.ChunkLength
                ? stackalloc char[piece.Length] : (rented = ArrayPool<char>.Shared.Rent(piece.Length)).AsSpan(0, piece.Length);
            if (!scratch.IsEmpty) CopyExpanded(pStart, scratch);
            AddStyledText(pb, baseStyle, defaultForeground, pStart, pEnd,
                scratch.IsEmpty ? contiguous[..piece.Length] : scratch);
        }
        finally
        {
            if (rented is not null) ArrayPool<char>.Shared.Return(rented);
        }

        var layout = pb.Build();
        layout.Layout(float.PositiveInfinity);
        piece.Layout = layout;
        piece.LayoutForeground = defaultForeground;
        return layout;
    }

    private void AddStyledText(ParagraphBuilder pb, TextStyle baseStyle, Color defaultForeground,
        int pStart, int pEnd, ReadOnlySpan<char> pieceText)
    {
        if (_colors is null || _colors.Count == 0)
        {
            pb.PushStyle(baseStyle);
            pb.AddText(pieceText);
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
                        LineHeight = baseStyle.LineHeight,
                        Color = color,
                        FontWeight = (fs & TokenFontStyle.Bold) != 0 ? FontWeight.Bold : FontWeight.Normal,
                        FontStyle = (fs & TokenFontStyle.Italic) != 0 ? FontStyle.Italic : FontStyle.Normal,
                        Decoration = deco,
                    });
                }
                pb.AddText(pieceText.Slice(cursor - pStart, tokenEndIdx - cursor));
                pb.Pop();
                cursor = tokenEndIdx;
            }
            if (cursor < pEnd)
            {
                pb.PushStyle(baseStyle);
                pb.AddText(pieceText[(cursor - pStart)..]);
                pb.Pop();
            }
        }
    }

    private int ToIndex(int contentOffset)
    {
        if (_tabs is not null)
        {
            int previous = PreviousTab(contentOffset, expanded: false);
            return contentOffset + (previous < 0 ? 0 : _tabs[previous].Extra);
        }
        return _offsetToIndex is null ? contentOffset : _offsetToIndex[Math.Clamp(contentOffset, 0, _offsetToIndex.Length - 1)];
    }

    private int PreviousTab(int offset, bool expanded)
    {
        int lo = 0, hi = _tabs!.Count;
        while (lo < hi)
        {
            int mid = (lo + hi) >>> 1;
            var tab = _tabs[mid];
            if (expanded ? tab.End <= offset : tab.Offset < offset) lo = mid + 1;
            else hi = mid;
        }
        return lo - 1;
    }

    private int ToOffset(int expandedIndex)
    {
        if (_tabs is not null)
        {
            int previous = PreviousTab(expandedIndex, expanded: true);
            int offset = expandedIndex - (previous < 0 ? 0 : _tabs[previous].Extra);
            return previous + 1 == _tabs.Count ? offset : Math.Min(offset, _tabs[previous + 1].Offset);
        }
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

    private static bool TryScanGrid(LineTextSource source, int tabSize, out List<TabStop>? tabs)
    {
        tabs = null;
        int extra = 0;
        for (int pos = 0; pos < source.Length;)
        {
            var span = source.Read(pos);
            int special = span.IndexOfAnyExceptInRange(' ', '~');
            if (special < 0) { pos += span.Length; continue; }
            if (span[special] != '\t') return false;
            pos += special;
            extra += tabSize - (pos + extra) % tabSize - 1;
            (tabs ??= []).Add(new TabStop(pos, extra));
            pos++;
        }
        return true;
    }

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

    // Grid hit testing uses character offsets directly. Only drawing needs
    // actual glyph runs, and scrolling must not retain the entire line.
    private void EnsureGridWindow(double visibleLeft, double visibleRight)
    {
        const int block = 128;
        double charWidth = _metrics.CharWidth;
        int lastBlock = (DisplayLength - 1) / block;
        int first = (int)Math.Clamp(Math.Floor((visibleLeft / charWidth - 1) / block), 0, lastBlock);
        int last = (int)Math.Clamp(Math.Floor((visibleRight / charWidth + 1) / block), first, lastBlock);
        if (_pieces.Length == last - first + 1 && _pieces[0].Start == first * block) return;

        var pieces = new Piece[last - first + 1];
        int previous = _pieces.Length > 0 ? _pieces[0].Start / block : 0;
        for (int i = first; i <= last; i++)
        {
            int start = i * block;
            int len = Math.Min(block, DisplayLength - start);
            pieces[i - first] = (uint)(i - previous) < (uint)_pieces.Length
                ? _pieces[i - previous] : new Piece(start, len, start * charWidth, (start + len) * charWidth);
        }
        _pieces = pieces;
    }

    // Even the first keystroke on a segmented line can visit hundreds of
    // thousands of code units. Avoid tier-zero loops in the long-line path.
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static List<TabStop>? ScanFallbackTabs(LineTextSource source, int tabSize)
    {
        // A vectorized count skips the column walk entirely on tab-free lines
        // and avoids growing several large arrays on dense tabular text.
        int count = 0;
        for (int pos = 0; pos < source.Length;)
        {
            var span = source.Read(pos);
            count += span.Count('\t');
            pos += span.Length;
        }
        if (count == 0) return null;
        var tabs = new List<TabStop>(count);
        int visual = 0, extra = 0;
        for (int pos = 0; pos < source.Length;)
        {
            var span = source.Read(pos);
            foreach (char ch in span)
            {
                if (ch == '\t')
                {
                    int spaces = tabSize - visual % tabSize;
                    visual += spaces;
                    extra += spaces - 1;
                    tabs.Add(new TabStop(pos, extra));
                    if (tabs.Count == count) return tabs;
                }
                else visual += IsWideChar(ch) ? 2 : 1;
                pos++;
            }
        }
        return tabs;
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private void CopyExpanded(int start, Span<char> destination)
    {
        if (_tabs is null)
        {
            _gridSource.CopyTo(start, destination);
            return;
        }
        int previous = PreviousTab(start, expanded: true);
        int next = previous + 1;
        int offset = start - (previous < 0 ? 0 : _tabs[previous].Extra);
        if (next < _tabs.Count) offset = Math.Min(offset, _tabs[next].Offset);
        // Advance within a physical span across tabs. Re-seeking the piece
        // tree once per tab is expensive for dense, tab-separated text.
        ReadOnlySpan<char> part = default;
        while (!destination.IsEmpty)
        {
            if (part.IsEmpty) part = _gridSource.Read(offset);
            int count = Math.Min(part.Length, destination.Length);
            if (next < _tabs.Count) count = Math.Min(count, _tabs[next].Offset - offset);
            part[..count].CopyTo(destination);
            offset += count;
            start += count;
            part = part[count..];
            destination = destination[count..];
            if (part.IsEmpty || next == _tabs.Count || offset != _tabs[next].Offset) continue;
            var tab = _tabs[next++];
            int spaces = Math.Min(tab.End - start, destination.Length);
            destination[..spaces].Fill(' ');
            destination = destination[spaces..];
            start += spaces;
            offset++;
            part = part[1..];
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private Piece[] CreateFallbackPieces()
    {
        const int block = CodeEditorTextCache.ChunkLength;
        int length = DisplayLength;
        var pieces = new List<Piece>((length - 1) / block + 1);
        Span<char> window = stackalloc char[block + 2];
        int start = 0, visual = 0;
        while (start < length)
        {
            int remaining = length - start;
            int size = Math.Min(remaining, window.Length);
            ReadOnlySpan<char> contiguous = _tabs is null ? _gridSource.Read(start) : default;
            if (contiguous.Length < size) CopyExpanded(start, window[..size]);
            ReadOnlySpan<char> part = contiguous.Length >= size ? contiguous[..size] : window[..size];
            int take = Math.Min(remaining, block);
            // Include a complete code point of lookahead. A ZWJ sequence,
            // combining mark or flag may extend past the nominal boundary.
            if (take < remaining && !AwAUI.Unicode.TextSegmenter.IsGraphemeBoundary(part, take))
            {
                take = AwAUI.Unicode.TextSegmenter.GetPreviousGraphemeBoundary(part, take);
                if (take == 0) take = LongClusterLength(start, remaining);
            }
            int origin = visual;
            for (int i = 0; i < take; i++)
                visual += IsWideChar(i < part.Length ? part[i] : _gridSource[ToOffset(start + i)]) ? 2 : 1;
            pieces.Add(new Piece(start, take, origin * _metrics.CharWidth, visual * _metrics.CharWidth));
            start += take;
        }
        return [.. pieces];
    }

    private int LongClusterLength(int start, int remaining)
    {
        for (int size = Math.Min(remaining, CodeEditorTextCache.ChunkLength * 2); ; size = (int)Math.Min(remaining, 2L * size))
        {
            var rented = ArrayPool<char>.Shared.Rent(size);
            try
            {
                var span = rented.AsSpan(0, size);
                CopyExpanded(start, span);
                int end = AwAUI.Unicode.TextSegmenter.GetNextGraphemeBoundary(span, 0);
                if (size == remaining || end < size - 1) return end;
            }
            finally { ArrayPool<char>.Shared.Return(rented); }
        }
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
