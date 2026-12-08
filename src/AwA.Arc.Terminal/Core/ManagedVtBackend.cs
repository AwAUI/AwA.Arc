using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AwA.Arc.Terminal;

/// <summary>
/// Pure-managed VT100/ANSI/xterm terminal state machine implementing <see cref="ITerminalBackend"/>.
/// Supports primary/alternate buffers, scrollback history, SGR 16/256/24-bit TrueColor, cursor styles,
/// OSC 0/2 titles, OSC 8 hyperlinks, OSC 133 prompt markers, CJK wide glyphs, selection, and search.
/// </summary>
public sealed class ManagedVtBackend : ITerminalBackend
{
    private enum ParserState : byte { Ground, Escape, EscapeIntermediate, CsiParam, Osc, OscEscape }

    private sealed class MutableRow
    {
        public ulong RowId;
        public int Version;
        public ulong[] Cells;
        public List<ResolvedStyle> Styles;
        public Dictionary<ResolvedStyle, int> StyleLookup;
        public Dictionary<int, List<int>>? Graphemes;
        public RowFlags Flags;
        public RowSnapshot? CachedSnapshot;

        public MutableRow(ulong rowId, int cols)
        {
            RowId = rowId;
            Cells = new ulong[cols];
            Styles = [ResolvedStyle.Default];
            StyleLookup = new Dictionary<ResolvedStyle, int> { [ResolvedStyle.Default] = 0 };
        }

        public int InternStyle(in ResolvedStyle style)
        {
            if (StyleLookup.TryGetValue(style, out int idx)) return idx;
            idx = Styles.Count;
            Styles.Add(style);
            StyleLookup[style] = idx;
            return idx;
        }

        public void Touch()
        {
            Version++;
            CachedSnapshot = null;
        }

        public void ClearRange(int startCol, int endCol, in ResolvedStyle eraseStyle)
        {
            int styleIdx = InternStyle(eraseStyle);
            ulong blank = TCell.Pack(0, CellWidth.Narrow, false, styleIdx, SemanticContent.Output, eraseStyle.HyperlinkId > 0);
            int s = Math.Clamp(startCol, 0, Cells.Length);
            int e = Math.Clamp(endCol, 0, Cells.Length);
            for (int c = s; c < e; c++)
            {
                Cells[c] = blank;
                Graphemes?.Remove(c);
            }
            Touch();
        }

        public void Resize(int newCols)
        {
            if (Cells.Length == newCols) return;
            var next = new ulong[newCols];
            int copy = Math.Min(Cells.Length, newCols);
            Array.Copy(Cells, next, copy);
            Cells = next;
            Touch();
        }

        public RowSnapshot ToSnapshot()
        {
            if (CachedSnapshot is not null) return CachedSnapshot;
            var cellsCopy = new ulong[Cells.Length];
            Array.Copy(Cells, cellsCopy, Cells.Length);
            var stylesCopy = Styles.ToArray();
            Dictionary<int, int[]>? gCopy = null;
            if (Graphemes is { Count: > 0 })
            {
                gCopy = new Dictionary<int, int[]>(Graphemes.Count);
                foreach (var kv in Graphemes) gCopy[kv.Key] = kv.Value.ToArray();
            }

            ulong hash = ComputeHash(cellsCopy, stylesCopy, Flags);
            CachedSnapshot = new RowSnapshot
            {
                RowId = RowId,
                Version = Version,
                ContentHash = hash,
                Cells = cellsCopy,
                Styles = stylesCopy,
                Graphemes = gCopy,
                Flags = Flags,
            };
            return CachedSnapshot;
        }

        private static ulong ComputeHash(ulong[] cells, ResolvedStyle[] styles, RowFlags flags)
        {
            ulong h = 14695981039346656037UL ^ (ulong)flags;
            for (int i = 0; i < cells.Length; i++)
            {
                h ^= cells[i];
                h *= 1099511628211UL;
            }
            for (int i = 0; i < styles.Length; i++)
            {
                var st = styles[i];
                h ^= st.Foreground.Raw ^ ((ulong)st.Background.Raw << 32);
                h *= 1099511628211UL;
                h ^= ((ulong)st.Flags) | ((ulong)st.Underline << 8) | ((ulong)st.HyperlinkId << 16);
                h *= 1099511628211UL;
            }
            return h;
        }
    }

    private sealed class ScreenBuffer
    {
        public readonly List<MutableRow> Scrollback = new();
        public readonly List<MutableRow> Active = new();
        public int CursorCol;
        public int CursorRow;
        public int SavedCol;
        public int SavedRow;
        public ResolvedStyle SavedStyle = ResolvedStyle.Default;
        public int ScrollTop;
        public int ScrollBottom;
        public bool WrapPending;
        public long ViewportOffset;
        public bool PinnedToBottom = true;
    }

    private readonly int _maxScrollback;
    private readonly Decoder _utf8Decoder = Encoding.UTF8.GetDecoder();
    private readonly List<string> _links = new();
    private readonly Dictionary<string, int> _linkLookup = new(StringComparer.Ordinal);
    private readonly StringBuilder _csiBuffer = new();
    private readonly StringBuilder _oscBuffer = new();

    private ScreenBuffer _primary = new();
    private ScreenBuffer _alternate = new();
    private ScreenBuffer _current;

    private ulong _nextRowId = 1;
    private long _generation = 1;
    private int _columns;
    private int _rows;
    private ParserState _state = ParserState.Ground;
    private char _escIntermediate;
    private ResolvedStyle _style = ResolvedStyle.Default;
    private SemanticContent _semantic = SemanticContent.Output;
    private bool _cursorVisible = true;
    private bool _cursorBlinking = true;
    private CursorStyle _cursorStyle = CursorStyle.Block;
    private bool _autoWrap = true;
    private bool _originMode;
    private bool _disposed;

    // Selection in absolute row space (0 = oldest scrollback row)
    private bool _hasSelection;
    private bool _rectSelection;
    private long _selStartRow;
    private int _selStartCol;
    private long _selEndRow;
    private int _selEndCol;

    // Search state
    private string _searchNeedle = string.Empty;
    private readonly List<(long AbsRow, int StartCol, int EndCol)> _searchMatches = new();
    private int _selectedMatchIndex = -1;

    public ManagedVtBackend(int columns = 80, int rows = 24, int maxScrollback = 4000)
    {
        _columns = Math.Max(2, columns);
        _rows = Math.Max(1, rows);
        _maxScrollback = Math.Max(0, maxScrollback);
        _current = _primary;
        InitScreen(_primary);
        InitScreen(_alternate);
    }

    public int Columns => _columns;
    public int Rows => _rows;
    public string Title { get; private set; } = string.Empty;
    public bool BracketedPasteMode { get; private set; }
    public bool ApplicationCursorKeys { get; private set; }
    public bool IsAlternateScreen => ReferenceEquals(_current, _alternate);
    public TerminalPalette Palette { get; set; } = TerminalPalette.DefaultDark;

    public event EventHandler? FrameChanged;
    public event EventHandler? Bell;
    public event EventHandler<string>? TitleChanged;
    public event EventHandler<byte[]>? OutputReady;

    private void InitScreen(ScreenBuffer buf)
    {
        buf.Scrollback.Clear();
        buf.Active.Clear();
        for (int r = 0; r < _rows; r++)
        {
            buf.Active.Add(NewRow());
        }
        buf.CursorCol = 0;
        buf.CursorRow = 0;
        buf.ScrollTop = 0;
        buf.ScrollBottom = _rows - 1;
        buf.WrapPending = false;
        buf.ViewportOffset = 0;
        buf.PinnedToBottom = true;
    }

    private MutableRow NewRow() => new(_nextRowId++, _columns);

    public void Feed(string text)
    {
        if (string.IsNullOrEmpty(text)) return;
        Feed(Encoding.UTF8.GetBytes(text));
    }

    public void Feed(ReadOnlySpan<byte> utf8Bytes)
    {
        if (_disposed || utf8Bytes.IsEmpty) return;

        char[] chars = new char[Encoding.UTF8.GetMaxCharCount(utf8Bytes.Length)];
        int count = _utf8Decoder.GetChars(utf8Bytes, chars, flush: false);
        for (int i = 0; i < count; i++)
        {
            int cp;
            char ch = chars[i];
            if (char.IsHighSurrogate(ch) && i + 1 < count && char.IsLowSurrogate(chars[i + 1]))
            {
                cp = char.ConvertToUtf32(ch, chars[++i]);
            }
            else
            {
                cp = ch;
            }

            ProcessCodepoint(cp);
        }

        if (_searchNeedle.Length > 0)
        {
            RecomputeSearch();
        }

        _generation++;
        FrameChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Resize(int columns, int rows)
    {
        columns = Math.Max(2, columns);
        rows = Math.Max(1, rows);
        if (columns == _columns && rows == _rows) return;

        _columns = columns;
        _rows = rows;
        ResizeScreen(_primary);
        ResizeScreen(_alternate);
        _generation++;
        FrameChanged?.Invoke(this, EventArgs.Empty);
    }

    private void ResizeScreen(ScreenBuffer buf)
    {
        foreach (var row in buf.Scrollback) row.Resize(_columns);
        foreach (var row in buf.Active) row.Resize(_columns);

        while (buf.Active.Count < _rows)
        {
            buf.Active.Add(NewRow());
        }

        while (buf.Active.Count > _rows)
        {
            if (ReferenceEquals(buf, _primary) && _maxScrollback > 0)
            {
                PushScrollback(buf, buf.Active[0]);
            }
            buf.Active.RemoveAt(0);
            if (buf.CursorRow > 0) buf.CursorRow--;
        }

        buf.CursorCol = Math.Clamp(buf.CursorCol, 0, _columns - 1);
        buf.CursorRow = Math.Clamp(buf.CursorRow, 0, _rows - 1);
        buf.ScrollTop = 0;
        buf.ScrollBottom = _rows - 1;
        buf.WrapPending = false;
        ClampViewport(buf);
    }

    public void Reset()
    {
        _style = ResolvedStyle.Default;
        _semantic = SemanticContent.Output;
        _cursorVisible = true;
        _cursorBlinking = true;
        _cursorStyle = CursorStyle.Block;
        _autoWrap = true;
        _originMode = false;
        BracketedPasteMode = false;
        ApplicationCursorKeys = false;
        _state = ParserState.Ground;
        _csiBuffer.Clear();
        _oscBuffer.Clear();
        _current = _primary;
        InitScreen(_primary);
        InitScreen(_alternate);
        ClearSelection();
        _generation++;
        FrameChanged?.Invoke(this, EventArgs.Empty);
    }

    public void Scroll(ViewportScroll scroll)
    {
        long total = TotalRowsOf(_current);
        long maxOffset = Math.Max(0, total - _rows);
        switch (scroll.Kind)
        {
            case ViewportScrollKind.Top:
                _current.ViewportOffset = 0;
                _current.PinnedToBottom = maxOffset == 0;
                break;
            case ViewportScrollKind.Bottom:
                _current.ViewportOffset = maxOffset;
                _current.PinnedToBottom = true;
                break;
            case ViewportScrollKind.Delta:
                _current.ViewportOffset = Math.Clamp(_current.ViewportOffset + scroll.Amount, 0, maxOffset);
                _current.PinnedToBottom = _current.ViewportOffset >= maxOffset;
                break;
            case ViewportScrollKind.Row:
                _current.ViewportOffset = Math.Clamp(scroll.Amount, 0, maxOffset);
                _current.PinnedToBottom = _current.ViewportOffset >= maxOffset;
                break;
            case ViewportScrollKind.Prompt:
                JumpPrompt(scroll.Amount);
                break;
        }

        _generation++;
        FrameChanged?.Invoke(this, EventArgs.Empty);
    }

    private void JumpPrompt(long delta)
    {
        long total = TotalRowsOf(_current);
        long maxOffset = Math.Max(0, total - _rows);
        long cur = _current.ViewportOffset;
        int dir = delta < 0 ? -1 : 1;
        long remaining = Math.Abs(delta);
        for (long r = cur + dir; r >= 0 && r < total; r += dir)
        {
            if ((GetAbsoluteRow(_current, r).Flags & RowFlags.PromptLine) != 0)
            {
                cur = r;
                if (--remaining == 0) break;
            }
        }
        _current.ViewportOffset = Math.Clamp(cur, 0, maxOffset);
        _current.PinnedToBottom = _current.ViewportOffset >= maxOffset;
    }

    public void Select(SelectionRequest request)
    {
        long total = TotalRowsOf(_current);
        long top = EffectiveViewportOffset(_current);
        switch (request.Kind)
        {
            case SelectionKind.Range:
                _hasSelection = true;
                _rectSelection = request.Rectangle;
                _selStartRow = Math.Clamp(top + request.Start.Row, 0, Math.Max(0, total - 1));
                _selStartCol = Math.Clamp(request.Start.Column, 0, _columns - 1);
                _selEndRow = Math.Clamp(top + request.End.Row, 0, Math.Max(0, total - 1));
                _selEndCol = Math.Clamp(request.End.Column, 0, _columns - 1);
                break;
            case SelectionKind.Word:
            {
                long absRow = Math.Clamp(top + request.Start.Row, 0, Math.Max(0, total - 1));
                var row = GetAbsoluteRow(_current, absRow);
                int col = Math.Clamp(request.Start.Column, 0, _columns - 1);
                int s = col, e = col;
                while (s > 0 && TerminalUnicode.IsWordChar(TCell.Codepoint(row.Cells[s - 1]))) s--;
                while (e + 1 < _columns && TerminalUnicode.IsWordChar(TCell.Codepoint(row.Cells[e + 1]))) e++;
                _hasSelection = true;
                _rectSelection = false;
                _selStartRow = _selEndRow = absRow;
                _selStartCol = s;
                _selEndCol = e;
                break;
            }
            case SelectionKind.Line:
            {
                long absRow = Math.Clamp(top + request.Start.Row, 0, Math.Max(0, total - 1));
                _hasSelection = true;
                _rectSelection = false;
                _selStartRow = _selEndRow = absRow;
                _selStartCol = 0;
                _selEndCol = _columns - 1;
                break;
            }
            case SelectionKind.All:
                _hasSelection = true;
                _rectSelection = false;
                _selStartRow = 0;
                _selStartCol = 0;
                _selEndRow = Math.Max(0, total - 1);
                _selEndCol = _columns - 1;
                break;
            case SelectionKind.CommandOutput:
            {
                long absRow = Math.Clamp(top + request.Start.Row, 0, Math.Max(0, total - 1));
                long start = absRow;
                while (start > 0 && (GetAbsoluteRow(_current, start).Flags & RowFlags.PromptLine) == 0) start--;
                long end = absRow;
                while (end + 1 < total && (GetAbsoluteRow(_current, end + 1).Flags & RowFlags.PromptLine) == 0) end++;
                _hasSelection = true;
                _rectSelection = false;
                _selStartRow = start;
                _selStartCol = 0;
                _selEndRow = end;
                _selEndCol = _columns - 1;
                break;
            }
        }

        _generation++;
        FrameChanged?.Invoke(this, EventArgs.Empty);
    }

    public void ClearSelection()
    {
        if (!_hasSelection) return;
        _hasSelection = false;
        _generation++;
        FrameChanged?.Invoke(this, EventArgs.Empty);
    }

    public string GetSelectedText(TextFormat format = TextFormat.Plain)
    {
        if (!_hasSelection) return string.Empty;
        NormalizeSelection(out long r0, out int c0, out long r1, out int c1);
        var sb = new StringBuilder();
        for (long r = r0; r <= r1; r++)
        {
            var row = GetAbsoluteRow(_current, r);
            int startC = _rectSelection ? Math.Min(c0, c1) : (r == r0 ? c0 : 0);
            int endC = _rectSelection ? Math.Max(c0, c1) : (r == r1 ? c1 : _columns - 1);
            var line = new StringBuilder();
            int lastNonSpace = -1;
            for (int c = startC; c <= endC && c < row.Cells.Length; c++)
            {
                ulong cell = row.Cells[c];
                if (TCell.Width(cell) == CellWidth.SpacerTail) continue;
                uint cp = TCell.Codepoint(cell);
                if (cp == 0 || cp == ' ')
                {
                    line.Append(' ');
                }
                else
                {
                    line.Append(char.ConvertFromUtf32((int)cp));
                    lastNonSpace = line.Length - 1;
                }
            }

            string trimmed = lastNonSpace < 0 ? string.Empty : line.ToString(0, lastNonSpace + 1);
            if (format == TextFormat.Html)
            {
                sb.Append("<span>").Append(System.Net.WebUtility.HtmlEncode(trimmed)).Append("</span>");
            }
            else
            {
                sb.Append(trimmed);
            }

            if (r < r1 && (row.Flags & RowFlags.SoftWrapped) == 0)
            {
                sb.Append('\n');
            }
        }
        return sb.ToString();
    }

    public void Search(string? needle)
    {
        _searchNeedle = needle ?? string.Empty;
        RecomputeSearch();
        _selectedMatchIndex = _searchMatches.Count > 0 ? _searchMatches.Count - 1 : -1;
        _generation++;
        FrameChanged?.Invoke(this, EventArgs.Empty);
    }

    public void NextMatch()
    {
        if (_searchMatches.Count == 0) return;
        _selectedMatchIndex = (_selectedMatchIndex - 1 + _searchMatches.Count) % _searchMatches.Count;
        ScrollToMatch(_searchMatches[_selectedMatchIndex].AbsRow);
    }

    public void PreviousMatch()
    {
        if (_searchMatches.Count == 0) return;
        _selectedMatchIndex = (_selectedMatchIndex + 1) % _searchMatches.Count;
        ScrollToMatch(_searchMatches[_selectedMatchIndex].AbsRow);
    }

    private void ScrollToMatch(long absRow)
    {
        long total = TotalRowsOf(_current);
        long maxOffset = Math.Max(0, total - _rows);
        long offset = EffectiveViewportOffset(_current);
        if (absRow < offset || absRow >= offset + _rows)
        {
            _current.ViewportOffset = Math.Clamp(absRow - _rows / 2, 0, maxOffset);
            _current.PinnedToBottom = _current.ViewportOffset >= maxOffset;
        }
        _generation++;
        FrameChanged?.Invoke(this, EventArgs.Empty);
    }

    public byte[] EncodeKey(TerminalKeyEvent keyEvent)
        => TerminalInputEncoder.EncodeKey(keyEvent, ApplicationCursorKeys);

    public FrameSnapshot CaptureFrame()
    {
        long total = TotalRowsOf(_current);
        long offset = EffectiveViewportOffset(_current);
        var rows = new RowSnapshot[_rows];
        for (int i = 0; i < _rows; i++)
        {
            long absIdx = offset + i;
            rows[i] = absIdx < total ? GetAbsoluteRow(_current, absIdx).ToSnapshot() : NewRow().ToSnapshot();
        }

        // Cursor in viewport coordinates
        long cursorAbsRow = _current.Scrollback.Count + _current.CursorRow;
        int cursorViewRow = (int)(cursorAbsRow - offset);
        bool cursorInView = _cursorVisible && cursorViewRow >= 0 && cursorViewRow < _rows;

        // Selection spans in viewport coordinates
        CellSpan[] selSpans = BuildSelectionSpans(offset);

        // Search highlights in viewport coordinates
        SearchHighlights? search = BuildSearchHighlights(offset);

        return new FrameSnapshot
        {
            Generation = _generation,
            Columns = _columns,
            Rows = rows,
            Cursor = new CursorState(_current.CursorCol, Math.Clamp(cursorViewRow, 0, _rows - 1), cursorInView, _cursorBlinking, _cursorStyle),
            Palette = Palette,
            Scrollbar = new ScrollbarState(total, offset, _rows),
            Selection = selSpans,
            Search = search,
            Links = _links.ToArray(),
        };
    }

    private CellSpan[] BuildSelectionSpans(long viewportOffset)
    {
        if (!_hasSelection) return [];
        NormalizeSelection(out long r0, out int c0, out long r1, out int c1);
        var spans = new List<CellSpan>();
        for (int vr = 0; vr < _rows; vr++)
        {
            long abs = viewportOffset + vr;
            if (abs < r0 || abs > r1) continue;
            int sc = _rectSelection ? Math.Min(c0, c1) : (abs == r0 ? c0 : 0);
            int ec = _rectSelection ? Math.Max(c0, c1) : (abs == r1 ? c1 : _columns - 1);
            spans.Add(new CellSpan(vr, sc, ec));
        }
        return spans.ToArray();
    }

    private SearchHighlights? BuildSearchHighlights(long viewportOffset)
    {
        if (_searchNeedle.Length == 0) return null;
        var matches = new List<CellSpan>();
        var selected = new List<CellSpan>();
        for (int i = 0; i < _searchMatches.Count; i++)
        {
            var m = _searchMatches[i];
            int vr = (int)(m.AbsRow - viewportOffset);
            if (vr < 0 || vr >= _rows) continue;
            var span = new CellSpan(vr, m.StartCol, m.EndCol);
            matches.Add(span);
            if (i == _selectedMatchIndex) selected.Add(span);
        }
        return new SearchHighlights(matches.ToArray(), selected.ToArray(), _searchMatches.Count, _selectedMatchIndex >= 0 ? _selectedMatchIndex : null);
    }

    private void RecomputeSearch()
    {
        _searchMatches.Clear();
        if (string.IsNullOrEmpty(_searchNeedle)) return;
        long total = TotalRowsOf(_current);
        for (long r = 0; r < total; r++)
        {
            string line = GetAbsoluteRow(_current, r).ToSnapshot().GetPlainText();
            int pos = 0;
            while ((pos = line.IndexOf(_searchNeedle, pos, StringComparison.OrdinalIgnoreCase)) >= 0)
            {
                _searchMatches.Add((r, pos, Math.Min(_columns - 1, pos + _searchNeedle.Length - 1)));
                pos += Math.Max(1, _searchNeedle.Length);
            }
        }
    }

    private void NormalizeSelection(out long r0, out int c0, out long r1, out int c1)
    {
        if (_selStartRow < _selEndRow || (_selStartRow == _selEndRow && _selStartCol <= _selEndCol))
        {
            r0 = _selStartRow; c0 = _selStartCol; r1 = _selEndRow; c1 = _selEndCol;
        }
        else
        {
            r0 = _selEndRow; c0 = _selEndCol; r1 = _selStartRow; c1 = _selStartCol;
        }
    }

    private long TotalRowsOf(ScreenBuffer buf) => buf.Scrollback.Count + buf.Active.Count;

    private long EffectiveViewportOffset(ScreenBuffer buf)
    {
        long maxOffset = Math.Max(0, TotalRowsOf(buf) - _rows);
        return buf.PinnedToBottom ? maxOffset : Math.Clamp(buf.ViewportOffset, 0, maxOffset);
    }

    private void ClampViewport(ScreenBuffer buf)
    {
        long maxOffset = Math.Max(0, TotalRowsOf(buf) - _rows);
        buf.ViewportOffset = buf.PinnedToBottom ? maxOffset : Math.Clamp(buf.ViewportOffset, 0, maxOffset);
    }

    private MutableRow GetAbsoluteRow(ScreenBuffer buf, long absIndex)
    {
        if (absIndex < buf.Scrollback.Count) return buf.Scrollback[(int)absIndex];
        int activeIdx = (int)(absIndex - buf.Scrollback.Count);
        return buf.Active[Math.Clamp(activeIdx, 0, buf.Active.Count - 1)];
    }

    private void PushScrollback(ScreenBuffer buf, MutableRow row)
    {
        if (_maxScrollback <= 0) return;
        buf.Scrollback.Add(row);
        if (buf.Scrollback.Count > _maxScrollback)
        {
            buf.Scrollback.RemoveAt(0);
            if (!buf.PinnedToBottom && buf.ViewportOffset > 0) buf.ViewportOffset--;
        }
    }

    // ---- VT100/ANSI/xterm State Machine ----

    private void ProcessCodepoint(int cp)
    {
        switch (_state)
        {
            case ParserState.Ground:
                HandleGround(cp);
                break;
            case ParserState.Escape:
                HandleEscape(cp);
                break;
            case ParserState.EscapeIntermediate:
                _state = ParserState.Ground;
                break;
            case ParserState.CsiParam:
                HandleCsiChar(cp);
                break;
            case ParserState.Osc:
                if (cp == 0x07)
                {
                    ExecuteOsc(_oscBuffer.ToString());
                    _oscBuffer.Clear();
                    _state = ParserState.Ground;
                }
                else if (cp == 0x1B)
                {
                    _state = ParserState.OscEscape;
                }
                else
                {
                    _oscBuffer.Append(char.ConvertFromUtf32(cp));
                }
                break;
            case ParserState.OscEscape:
                if (cp == '\\')
                {
                    ExecuteOsc(_oscBuffer.ToString());
                    _oscBuffer.Clear();
                    _state = ParserState.Ground;
                }
                else
                {
                    _oscBuffer.Append('\x1b');
                    _oscBuffer.Append(char.ConvertFromUtf32(cp));
                    _state = ParserState.Osc;
                }
                break;
        }
    }

    private void HandleGround(int cp)
    {
        switch (cp)
        {
            case 0x07: // BEL
                Bell?.Invoke(this, EventArgs.Empty);
                return;
            case 0x08: // BS
                _current.WrapPending = false;
                if (_current.CursorCol > 0) _current.CursorCol--;
                return;
            case 0x09: // HT
                _current.WrapPending = false;
                _current.CursorCol = Math.Min(_columns - 1, ((_current.CursorCol / 8) + 1) * 8);
                return;
            case 0x0A: // LF
            case 0x0B: // VT
            case 0x0C: // FF
                LineFeed();
                return;
            case 0x0D: // CR
                _current.CursorCol = 0;
                _current.WrapPending = false;
                return;
            case 0x1B: // ESC
                _state = ParserState.Escape;
                _escIntermediate = '\0';
                return;
        }

        if (cp < 0x20 || cp == 0x7F) return;
        PutChar(cp);
    }

    private void HandleEscape(int cp)
    {
        switch (cp)
        {
            case '[':
                _csiBuffer.Clear();
                _state = ParserState.CsiParam;
                return;
            case ']':
                _oscBuffer.Clear();
                _state = ParserState.Osc;
                return;
            case '7': // DECSC
                _current.SavedCol = _current.CursorCol;
                _current.SavedRow = _current.CursorRow;
                _current.SavedStyle = _style;
                _state = ParserState.Ground;
                return;
            case '8': // DECRC
                _current.CursorCol = Math.Clamp(_current.SavedCol, 0, _columns - 1);
                _current.CursorRow = Math.Clamp(_current.SavedRow, 0, _rows - 1);
                _style = _current.SavedStyle;
                _current.WrapPending = false;
                _state = ParserState.Ground;
                return;
            case 'D': // IND
                LineFeed();
                _state = ParserState.Ground;
                return;
            case 'E': // NEL
                _current.CursorCol = 0;
                LineFeed();
                _state = ParserState.Ground;
                return;
            case 'M': // RI
                ReverseIndex();
                _state = ParserState.Ground;
                return;
            case 'c': // RIS
                Reset();
                return;
            case '(':
            case ')':
            case '#':
                _escIntermediate = (char)cp;
                _state = ParserState.EscapeIntermediate;
                return;
            default:
                _state = ParserState.Ground;
                return;
        }
    }

    private void HandleCsiChar(int cp)
    {
        if (cp is >= 0x40 and <= 0x7E)
        {
            ExecuteCsi(_csiBuffer.ToString(), (char)cp);
            _csiBuffer.Clear();
            _state = ParserState.Ground;
            return;
        }
        if (cp == 0x1B)
        {
            _csiBuffer.Clear();
            _state = ParserState.Escape;
            return;
        }
        _csiBuffer.Append((char)cp);
    }

    private void PutChar(int cp)
    {
        if (TerminalUnicode.IsCombining(cp))
        {
            int targetCol = Math.Max(0, _current.CursorCol - 1);
            var r = _current.Active[_current.CursorRow];
            r.Graphemes ??= new Dictionary<int, List<int>>();
            if (!r.Graphemes.TryGetValue(targetCol, out var list))
            {
                list = new List<int>(2);
                r.Graphemes[targetCol] = list;
            }
            list.Add(cp);
            ulong existing = r.Cells[targetCol];
            r.Cells[targetCol] = TCell.Pack(
                TCell.Codepoint(existing),
                TCell.Width(existing),
                grapheme: true,
                TCell.StyleIndex(existing),
                TCell.Semantic(existing),
                TCell.Hyperlink(existing));
            r.Touch();
            return;
        }

        bool wide = TerminalUnicode.IsWide(cp);
        int cellSpan = wide ? 2 : 1;

        if (_current.WrapPending || (wide && _current.CursorCol == _columns - 1))
        {
            if (_autoWrap)
            {
                _current.Active[_current.CursorRow].Flags |= RowFlags.SoftWrapped;
                _current.Active[_current.CursorRow].Touch();
                _current.CursorCol = 0;
                LineFeed();
                _current.Active[_current.CursorRow].Flags |= RowFlags.WrapContinuation;
            }
            else
            {
                _current.CursorCol = Math.Max(0, _columns - cellSpan);
            }
            _current.WrapPending = false;
        }

        var row = _current.Active[_current.CursorRow];
        int styleIdx = row.InternStyle(_style);
        bool hasLink = _style.HyperlinkId > 0;
        if (hasLink) row.Flags |= RowFlags.HasHyperlink;

        row.Cells[_current.CursorCol] = TCell.Pack(
            (uint)cp,
            wide ? CellWidth.Wide : CellWidth.Narrow,
            grapheme: false,
            styleIdx,
            _semantic,
            hasLink);
        row.Graphemes?.Remove(_current.CursorCol);

        if (wide && _current.CursorCol + 1 < _columns)
        {
            row.Cells[_current.CursorCol + 1] = TCell.Pack(0, CellWidth.SpacerTail, false, styleIdx, _semantic, hasLink);
            row.Graphemes?.Remove(_current.CursorCol + 1);
        }
        row.Touch();

        if (_current.CursorCol + cellSpan >= _columns)
        {
            _current.CursorCol = _columns - 1;
            _current.WrapPending = _autoWrap;
        }
        else
        {
            _current.CursorCol += cellSpan;
        }
    }

    private void LineFeed()
    {
        _current.WrapPending = false;
        if (_current.CursorRow == _current.ScrollBottom)
        {
            ScrollUpRegion(_current.ScrollTop, _current.ScrollBottom, 1);
        }
        else if (_current.CursorRow < _rows - 1)
        {
            _current.CursorRow++;
        }
    }

    private void ReverseIndex()
    {
        _current.WrapPending = false;
        if (_current.CursorRow == _current.ScrollTop)
        {
            ScrollDownRegion(_current.ScrollTop, _current.ScrollBottom, 1);
        }
        else if (_current.CursorRow > 0)
        {
            _current.CursorRow--;
        }
    }

    private void ScrollUpRegion(int top, int bottom, int count)
    {
        count = Math.Clamp(count, 1, bottom - top + 1);
        for (int i = 0; i < count; i++)
        {
            var removed = _current.Active[top];
            _current.Active.RemoveAt(top);
            if (top == 0 && ReferenceEquals(_current, _primary))
            {
                PushScrollback(_current, removed);
            }
            _current.Active.Insert(bottom, NewRow());
        }
        ClampViewport(_current);
    }

    private void ScrollDownRegion(int top, int bottom, int count)
    {
        count = Math.Clamp(count, 1, bottom - top + 1);
        for (int i = 0; i < count; i++)
        {
            _current.Active.RemoveAt(bottom);
            _current.Active.Insert(top, NewRow());
        }
    }

    private void ExecuteCsi(string rawParams, char final)
    {
        bool isPrivate = rawParams.StartsWith('?');
        bool hasSpace = rawParams.EndsWith(' ');
        string clean = isPrivate ? rawParams[1..] : rawParams;
        if (hasSpace) clean = clean[..^1];

        if (final == 'm' && !isPrivate)
        {
            ApplySgr(clean);
            return;
        }

        int[] p = ParseInts(clean);
        int P(int idx, int def = 1) => idx < p.Length && p[idx] > 0 ? p[idx] : def;
        int P0(int idx) => idx < p.Length ? p[idx] : 0;

        if (isPrivate)
        {
            if (final is 'h' or 'l')
            {
                bool enable = final == 'h';
                foreach (int mode in p)
                {
                    switch (mode)
                    {
                        case 1: ApplicationCursorKeys = enable; break;
                        case 6: _originMode = enable; _current.CursorCol = 0; _current.CursorRow = enable ? _current.ScrollTop : 0; break;
                        case 7: _autoWrap = enable; break;
                        case 25: _cursorVisible = enable; break;
                        case 1049:
                            if (enable)
                            {
                                _primary.SavedCol = _primary.CursorCol;
                                _primary.SavedRow = _primary.CursorRow;
                                _current = _alternate;
                                InitScreen(_alternate);
                            }
                            else
                            {
                                _current = _primary;
                                _primary.CursorCol = Math.Clamp(_primary.SavedCol, 0, _columns - 1);
                                _primary.CursorRow = Math.Clamp(_primary.SavedRow, 0, _rows - 1);
                            }
                            break;
                        case 2004: BracketedPasteMode = enable; break;
                    }
                }
            }
            return;
        }

        if (hasSpace && final == 'q')
        {
            int shape = P0(0);
            (_cursorStyle, _cursorBlinking) = shape switch
            {
                0 or 1 => (CursorStyle.Block, true),
                2 => (CursorStyle.Block, false),
                3 => (CursorStyle.Underline, true),
                4 => (CursorStyle.Underline, false),
                5 => (CursorStyle.Bar, true),
                6 => (CursorStyle.Bar, false),
                _ => (_cursorStyle, _cursorBlinking),
            };
            return;
        }

        _current.WrapPending = false;
        switch (final)
        {
            case 'A': _current.CursorRow = Math.Max(_current.ScrollTop, _current.CursorRow - P(0)); break;
            case 'B': _current.CursorRow = Math.Min(_current.ScrollBottom, _current.CursorRow + P(0)); break;
            case 'C': _current.CursorCol = Math.Min(_columns - 1, _current.CursorCol + P(0)); break;
            case 'D': _current.CursorCol = Math.Max(0, _current.CursorCol - P(0)); break;
            case 'E': _current.CursorRow = Math.Min(_current.ScrollBottom, _current.CursorRow + P(0)); _current.CursorCol = 0; break;
            case 'F': _current.CursorRow = Math.Max(_current.ScrollTop, _current.CursorRow - P(0)); _current.CursorCol = 0; break;
            case 'G': _current.CursorCol = Math.Clamp(P(0) - 1, 0, _columns - 1); break;
            case 'd': _current.CursorRow = Math.Clamp(P(0) - 1, 0, _rows - 1); break;
            case 'H':
            case 'f':
            {
                int rowOffset = _originMode ? _current.ScrollTop : 0;
                _current.CursorRow = Math.Clamp(rowOffset + P(0) - 1, 0, _rows - 1);
                _current.CursorCol = Math.Clamp(P(1) - 1, 0, _columns - 1);
                break;
            }
            case 'J':
            {
                int mode = P0(0);
                if (mode == 0)
                {
                    _current.Active[_current.CursorRow].ClearRange(_current.CursorCol, _columns, _style);
                    for (int r = _current.CursorRow + 1; r < _rows; r++) _current.Active[r].ClearRange(0, _columns, _style);
                }
                else if (mode == 1)
                {
                    for (int r = 0; r < _current.CursorRow; r++) _current.Active[r].ClearRange(0, _columns, _style);
                    _current.Active[_current.CursorRow].ClearRange(0, _current.CursorCol + 1, _style);
                }
                else if (mode is 2 or 3)
                {
                    for (int r = 0; r < _rows; r++) _current.Active[r].ClearRange(0, _columns, _style);
                    if (mode == 3) _current.Scrollback.Clear();
                }
                break;
            }
            case 'K':
            {
                int mode = P0(0);
                var row = _current.Active[_current.CursorRow];
                if (mode == 0) row.ClearRange(_current.CursorCol, _columns, _style);
                else if (mode == 1) row.ClearRange(0, _current.CursorCol + 1, _style);
                else if (mode == 2) row.ClearRange(0, _columns, _style);
                break;
            }
            case 'X':
                _current.Active[_current.CursorRow].ClearRange(_current.CursorCol, _current.CursorCol + P(0), _style);
                break;
            case 'L':
                ScrollDownRegion(_current.CursorRow, _current.ScrollBottom, P(0));
                break;
            case 'M':
                ScrollUpRegion(_current.CursorRow, _current.ScrollBottom, P(0));
                break;
            case 'S':
                ScrollUpRegion(_current.ScrollTop, _current.ScrollBottom, P(0));
                break;
            case 'T':
                ScrollDownRegion(_current.ScrollTop, _current.ScrollBottom, P(0));
                break;
            case 'r':
            {
                int top = Math.Clamp(P(0, 1) - 1, 0, _rows - 1);
                int bot = Math.Clamp((p.Length >= 2 && p[1] > 0 ? p[1] : _rows) - 1, top, _rows - 1);
                _current.ScrollTop = top;
                _current.ScrollBottom = bot;
                _current.CursorCol = 0;
                _current.CursorRow = _originMode ? top : 0;
                break;
            }
            case 's':
                _current.SavedCol = _current.CursorCol;
                _current.SavedRow = _current.CursorRow;
                break;
            case 'u':
                _current.CursorCol = Math.Clamp(_current.SavedCol, 0, _columns - 1);
                _current.CursorRow = Math.Clamp(_current.SavedRow, 0, _rows - 1);
                break;
            case 'n':
                if (P0(0) == 6)
                {
                    string cpr = $"\x1b[{_current.CursorRow + 1};{_current.CursorCol + 1}R";
                    OutputReady?.Invoke(this, Encoding.ASCII.GetBytes(cpr));
                }
                break;
        }
    }

    private void ApplySgr(string raw)
    {
        if (string.IsNullOrEmpty(raw))
        {
            _style = ResolvedStyle.Default with { HyperlinkId = _style.HyperlinkId };
            return;
        }

        string[] parts = raw.Split(';');
        for (int i = 0; i < parts.Length; i++)
        {
            string token = parts[i];
            if (token.Contains(':'))
            {
                string[] sub = token.Split(':');
                int primary = ParseInt(sub[0], 0);
                if (primary == 4)
                {
                    int subMode = sub.Length > 1 ? ParseInt(sub[1], 1) : 1;
                    _style = _style with
                    {
                        Underline = subMode switch
                        {
                            0 => UnderlineStyle.None,
                            1 => UnderlineStyle.Single,
                            2 => UnderlineStyle.Double,
                            3 => UnderlineStyle.Curly,
                            4 => UnderlineStyle.Dotted,
                            5 => UnderlineStyle.Dashed,
                            _ => UnderlineStyle.Single,
                        },
                    };
                    continue;
                }
                if (primary is 38 or 48 or 58 && sub.Length >= 3)
                {
                    ApplyColonColor(primary, sub);
                    continue;
                }
            }

            int code = ParseInt(token, 0);
            switch (code)
            {
                case 0: _style = ResolvedStyle.Default with { HyperlinkId = _style.HyperlinkId }; break;
                case 1: _style = _style with { Flags = _style.Flags | StyleFlags.Bold }; break;
                case 2: _style = _style with { Flags = _style.Flags | StyleFlags.Faint }; break;
                case 3: _style = _style with { Flags = _style.Flags | StyleFlags.Italic }; break;
                case 4: _style = _style with { Underline = UnderlineStyle.Single }; break;
                case 5 or 6: _style = _style with { Flags = _style.Flags | StyleFlags.Blink }; break;
                case 7: _style = _style with { Flags = _style.Flags | StyleFlags.Inverse }; break;
                case 8: _style = _style with { Flags = _style.Flags | StyleFlags.Invisible }; break;
                case 9: _style = _style with { Flags = _style.Flags | StyleFlags.Strikethrough }; break;
                case 21: _style = _style with { Underline = UnderlineStyle.Double }; break;
                case 22: _style = _style with { Flags = _style.Flags & ~(StyleFlags.Bold | StyleFlags.Faint) }; break;
                case 23: _style = _style with { Flags = _style.Flags & ~StyleFlags.Italic }; break;
                case 24: _style = _style with { Underline = UnderlineStyle.None }; break;
                case 25: _style = _style with { Flags = _style.Flags & ~StyleFlags.Blink }; break;
                case 27: _style = _style with { Flags = _style.Flags & ~StyleFlags.Inverse }; break;
                case 28: _style = _style with { Flags = _style.Flags & ~StyleFlags.Invisible }; break;
                case 29: _style = _style with { Flags = _style.Flags & ~StyleFlags.Strikethrough }; break;
                case >= 30 and <= 37: _style = _style with { Foreground = TerminalColor.Palette((byte)(code - 30)) }; break;
                case 38:
                    if (TryReadExtendedColor(parts, ref i, out var fg)) _style = _style with { Foreground = fg };
                    break;
                case 39: _style = _style with { Foreground = TerminalColor.Default }; break;
                case >= 40 and <= 47: _style = _style with { Background = TerminalColor.Palette((byte)(code - 40)) }; break;
                case 48:
                    if (TryReadExtendedColor(parts, ref i, out var bg)) _style = _style with { Background = bg };
                    break;
                case 49: _style = _style with { Background = TerminalColor.Default }; break;
                case 53: _style = _style with { Flags = _style.Flags | StyleFlags.Overline }; break;
                case 55: _style = _style with { Flags = _style.Flags & ~StyleFlags.Overline }; break;
                case 58:
                    if (TryReadExtendedColor(parts, ref i, out var ul)) _style = _style with { UnderlineColor = ul };
                    break;
                case 59: _style = _style with { UnderlineColor = TerminalColor.Default }; break;
                case >= 90 and <= 97: _style = _style with { Foreground = TerminalColor.Palette((byte)(code - 90 + 8)) }; break;
                case >= 100 and <= 107: _style = _style with { Background = TerminalColor.Palette((byte)(code - 100 + 8)) }; break;
            }
        }
    }

    private void ApplyColonColor(int target, string[] sub)
    {
        int mode = ParseInt(sub[1], -1);
        TerminalColor color = TerminalColor.Default;
        if (mode == 5 && sub.Length >= 3)
        {
            color = TerminalColor.Palette((byte)Math.Clamp(ParseInt(sub[2], 0), 0, 255));
        }
        else if (mode == 2 && sub.Length >= 5)
        {
            int offset = sub.Length >= 6 ? 3 : 2;
            color = TerminalColor.Rgb(
                (byte)Math.Clamp(ParseInt(sub[offset], 0), 0, 255),
                (byte)Math.Clamp(ParseInt(sub[offset + 1], 0), 0, 255),
                (byte)Math.Clamp(ParseInt(sub[offset + 2], 0), 0, 255));
        }

        if (target == 38) _style = _style with { Foreground = color };
        else if (target == 48) _style = _style with { Background = color };
        else if (target == 58) _style = _style with { UnderlineColor = color };
    }

    private static bool TryReadExtendedColor(string[] parts, ref int i, out TerminalColor color)
    {
        color = TerminalColor.Default;
        if (i + 1 >= parts.Length) return false;
        int mode = ParseInt(parts[i + 1], -1);
        if (mode == 5 && i + 2 < parts.Length)
        {
            color = TerminalColor.Palette((byte)Math.Clamp(ParseInt(parts[i + 2], 0), 0, 255));
            i += 2;
            return true;
        }
        if (mode == 2 && i + 4 < parts.Length)
        {
            color = TerminalColor.Rgb(
                (byte)Math.Clamp(ParseInt(parts[i + 2], 0), 0, 255),
                (byte)Math.Clamp(ParseInt(parts[i + 3], 0), 0, 255),
                (byte)Math.Clamp(ParseInt(parts[i + 4], 0), 0, 255));
            i += 4;
            return true;
        }
        return false;
    }

    private void ExecuteOsc(string payload)
    {
        int semi = payload.IndexOf(';');
        if (semi < 0) return;
        string code = payload[..semi];
        string rest = payload[(semi + 1)..];
        switch (code)
        {
            case "0":
            case "2":
                Title = rest;
                TitleChanged?.Invoke(this, rest);
                break;
            case "8":
            {
                int secondSemi = rest.IndexOf(';');
                if (secondSemi < 0) break;
                string url = rest[(secondSemi + 1)..];
                if (string.IsNullOrEmpty(url))
                {
                    _style = _style with { HyperlinkId = 0 };
                }
                else
                {
                    if (!_linkLookup.TryGetValue(url, out int linkId))
                    {
                        _links.Add(url);
                        linkId = _links.Count;
                        _linkLookup[url] = linkId;
                    }
                    _style = _style with { HyperlinkId = linkId };
                }
                break;
            }
            case "133":
                if (rest.StartsWith('A'))
                {
                    _semantic = SemanticContent.Prompt;
                    _current.Active[_current.CursorRow].Flags |= RowFlags.PromptLine;
                    _current.Active[_current.CursorRow].Touch();
                }
                else if (rest.StartsWith('B'))
                {
                    _semantic = SemanticContent.Input;
                }
                else if (rest.StartsWith('C') || rest.StartsWith('D'))
                {
                    _semantic = SemanticContent.Output;
                }
                break;
        }
    }

    private static int[] ParseInts(string s)
    {
        if (string.IsNullOrEmpty(s)) return [];
        string[] parts = s.Split(';');
        var arr = new int[parts.Length];
        for (int i = 0; i < parts.Length; i++) arr[i] = ParseInt(parts[i], 0);
        return arr;
    }

    private static int ParseInt(string s, int fallback)
        => int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out int v) ? v : fallback;

    public void Dispose()
    {
        _disposed = true;
    }
}
