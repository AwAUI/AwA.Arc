using System;
using System.Buffers;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Tailwind;
using AwAUI.Text;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Terminal;

public enum TerminalCursorBlink
{
    Off,
    On,
    Program,
}

public enum TerminalUnfocusedCursorStyle
{
    None,
    Hollow,
    Solid,
}

/// <summary>
/// Interactive VT100/ANSI/xterm terminal view component for AwAUI backed by <see cref="ITerminalBackend"/>
/// (defaulting to a built-in pure-managed <see cref="ManagedVtBackend"/>). Supports SGR 16/256/TrueColor,
/// native GPU/AwAUI.Text monospace rendering with ASCII <see cref="GlyphRun"/> batching and full Unicode/CJK shaping,
/// row caching, box-drawing custom glyphs, cursor shapes, decorations, selection, search highlights,
/// keyboard encoding, and IME composition preview.
/// </summary>
public sealed partial class TerminalView : Component
{
    [ThreadStatic]
    private static List<Rect>? t_rectScratch;
    [ThreadStatic]
    private static List<LineSegment>? t_lineScratch;

    internal struct TerminalRenderStats
    {
        public int GlyphRunBatches;
        public int ShapedLayoutDraws;
        public int FallbackGlyphDraws;
    }

    private readonly State<int> _revision = new(0);
    private readonly State<string?> _localImeText = new((string?)null);
    private readonly Ref<Element> _surfaceRef = new();
    private readonly TerminalTextInputClient _textInputClient;
    private readonly TerminalRowCache _rowCache = new();
    private readonly TerminalRowRenderCache _rowRenderCache = new();
    private readonly TerminalGlyphLayoutCache _glyphLayoutCache = new();
    private readonly Dictionary<uint, (int Revision, Bitmap Bitmap)> _imageBitmapCache = new();
    private ManagedVtBackend? _ownedBackend;
    private ITerminalBackend? _subscribedBackend;
    private TerminalTextMetrics? _resolvedTextMetrics;
    private string? _cachedFontFamily;
    private bool _selecting;
    private bool _rectSelecting;
    private ViewportPoint _dragAnchor;
    private ViewportPoint _lastDragPt;
    private TerminalMouseButton _activeMouseButton = TerminalMouseButton.None;
    private ViewportPoint _lastReportedMouseCell = new(-1, -1);
    private float _wheelAccumulatorY;
    private long _lastClickTickMs;
    private ViewportPoint _lastClickCell = new(-1, -1);
    private int _clickCount;
    private int _lastCols = -1;
    private int _lastRows = -1;
    private int _lastReportedCols = -1;
    private int _lastReportedRows = -1;
    private int _lastCursorRow = -1;
    private int _lastCursorCol = -1;
    private Rect _lastMeasuredContentBox;
    private bool? _nativeFocused;
    private int _buildCount;
    private int _paintVersion;
    private readonly Action<DrawingSurfacePaintContext> _drawTerminal;

    internal int BuildCount => _buildCount;
    internal int LastGlyphRunBatchCount { get; private set; }
    internal int LastShapedLayoutDrawCount { get; private set; }
    internal int LastFallbackGlyphDrawCount { get; private set; }
    internal bool UsedRealTextMetrics => _resolvedTextMetrics is not null;
    internal int CachedGlyphLayoutCount => _glyphLayoutCache.Count;

    public TerminalView()
    {
        _drawTerminal = PaintTerminalSurface;
        _textInputClient = new TerminalTextInputClient(this);
    }

    /// <summary>
    /// Native IME <see cref="ITextInputClient"/> bridge wired to the terminal drawing surface so OS
    /// candidate windows track the active cursor cell and forward composition/commit events.
    /// </summary>
    public ITextInputClient TextInputClient => _textInputClient;

    /// <summary>True when an OS IME preedit composition session is active on this terminal.</summary>
    public bool IsImeComposing => _textInputClient.IsComposing;

    public ITerminalBackend? Backend { get; set; }
    public float FontSize { get; set; } = 13f;
    public string FontFamily { get; set; } = "ui-monospace, SFMono-Regular, Menlo, monospace";
    public double LineHeight { get; set; } = 1.25;
    public bool BoldIsBright { get; set; }
    public bool TextBlink { get; set; } = true;
    public bool CustomGlyphs { get; set; } = true;
    public double MinimumContrastRatio { get; set; } = 1.0;
    public TerminalCursorBlink CursorBlink { get; set; } = TerminalCursorBlink.Program;
    public TerminalUnfocusedCursorStyle UnfocusedCursorStyle { get; set; } = TerminalUnfocusedCursorStyle.Hollow;
    public float CursorBarWidth { get; set; } = 2f;
    public Color? CursorTextColor { get; set; }
    public IReadOnlyList<CellSpan>? HoveredLink { get; set; }
    public Color? LinkForeground { get; set; }
    public bool IsFocused { get; set; } = true;
    public string? ImeCompositionText { get; set; }
    public float Width { get; set; } = 720f;
    public float Height { get; set; } = 400f;
    public float Padding { get; set; } = 8f;
    public bool ShowHeader { get; set; }

    /// <summary>
    /// When <see langword="true"/> (default), wraps the terminal in a rounded panel border.
    /// Set to <see langword="false"/> to embed flat and borderless inside IDE panels.
    /// </summary>
    public bool ShowBorder { get; set; } = true;

    /// <summary>
    /// When <see langword="true"/> (or when <see cref="Width"/>/<see cref="Height"/> is <see cref="float.NaN"/> or &lt;= 0),
    /// expands the terminal surface to fill its parent container dynamically.
    /// </summary>
    public bool FillContainer { get; set; }

    /// <summary>
    /// Raised whenever the measured terminal grid dimensions <c>(cols, rows)</c> derived from the surface content box
    /// and real font <see cref="CellMetrics"/> change.
    /// </summary>
    public Action<int, int>? OnViewportSizeChanged { get; set; }

    public Action<byte[]>? OnData { get; set; }
    public Action<string>? OnTitleChanged { get; set; }
    public Action? OnBell { get; set; }
    public Action<string>? OnLinkClick { get; set; }

    /// <summary>Raised when the backend receives OSC 133 shell integration markers (A/B/C/D).</summary>
    public Action<TerminalShellCommandEvent>? OnShellCommand { get; set; }

    /// <summary>Raised when the backend receives an OSC 52 clipboard write or query request.</summary>
    public Action<TerminalClipboardRequest>? OnClipboardRequested { get; set; }

    /// <summary>
    /// Enables built-in clipboard shortcuts using <see cref="PlatformServices.Clipboard"/>
    /// (<c>Cmd+C</c>/<c>Cmd+V</c> on macOS; <c>Ctrl+Shift+C</c>/<c>Ctrl+Shift+V</c> on Windows/Linux).
    /// </summary>
    public bool EnableClipboardShortcuts { get; set; } = true;

    /// <summary>When <see langword="true"/> (default), OSC 52 clipboard write payloads are written to <see cref="PlatformServices.Clipboard"/>.</summary>
    public bool AllowOsc52ClipboardWrite { get; set; } = true;

    /// <summary>
    /// When <see langword="true"/>, protocol replies raised by an externally provided <see cref="Backend"/> via
    /// <see cref="ITerminalBackend.OutputReady"/> are forwarded to <see cref="OnData"/>.
    /// Replies from the internally owned default backend are always forwarded.
    /// </summary>
    public bool ForwardBackendOutput { get; set; }

    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public TerminalRowCache RowCache => _rowCache;

    public ITerminalBackend ActiveBackend => Backend ?? (_ownedBackend ??= new ManagedVtBackend());

    public CellMetrics Metrics => ResolveTextMetrics()?.CellMetrics ?? CellMetrics.FromFont(FontSize, LineHeight);

    protected override void OnUnmount()
    {
        _textInputClient.ClearPreedit();
        _surfaceRef.Current?.ResetTextInputComposition();
        Unsubscribe();
        _rowRenderCache.Clear();
        _glyphLayoutCache.Clear();
        ClearImageBitmapCache();
        _resolvedTextMetrics = null;
        _cachedFontFamily = null;
        _nativeFocused = null;
        _lastCursorRow = -1;
        _lastCursorCol = -1;
        _ownedBackend?.Dispose();
        _ownedBackend = null;
    }

    /// <summary>Focuses the terminal surface so keyboard input routes into <see cref="OnData"/>.</summary>
    public void FocusTerminal()
    {
        _surfaceRef.Current?.Focus();
    }

    /// <summary>Sends a keyboard event through the backend encoder and emits encoded bytes to <see cref="OnData"/>.</summary>
    public byte[] HandleKeyInput(TerminalKeyEvent keyEvent)
    {
        var bytes = ActiveBackend.EncodeKey(keyEvent);
        if (bytes.Length > 0)
        {
            OnData?.Invoke(bytes);
        }
        return bytes;
    }

    /// <summary>Encodes pasted text (respecting bracketed paste mode) and emits bytes to <see cref="OnData"/>.</summary>
    public byte[] PasteText(string text)
    {
        if (string.IsNullOrEmpty(text)) return [];
        var bytes = TerminalInputEncoder.EncodePaste(text, ActiveBackend.BracketedPasteMode);
        if (bytes.Length > 0)
        {
            OnData?.Invoke(bytes);
        }
        return bytes;
    }

    /// <summary>Copies the current terminal selection to the platform clipboard when supported.</summary>
    public async Task<bool> CopySelectionAsync()
    {
        string text = ActiveBackend.GetSelectedText(TextFormat.Plain);
        if (string.IsNullOrEmpty(text)) return false;
        if (Platform.Clipboard is not { IsSupported: true } clipboard) return false;
        return await clipboard.SetTextAsync(text).ConfigureAwait(false);
    }

    /// <summary>Reads plain text from the platform clipboard and sends it through <see cref="PasteText"/>.</summary>
    public async Task<bool> PasteFromClipboardAsync()
    {
        if (Platform.Clipboard is not { IsSupported: true } clipboard) return false;
        string? text = await clipboard.GetTextAsync().ConfigureAwait(false);
        if (string.IsNullOrEmpty(text)) return false;
        PasteText(text);
        return true;
    }

    /// <summary>Updates the active IME preedit composition string.</summary>
    public void UpdateImeComposition(string? preedit)
    {
        _textInputClient.SyncPreedit(preedit);
        _localImeText.Value = preedit;
        InvalidateSurface();
        NotifyImeStateChanged();
    }

    /// <summary>Commits IME text directly into the terminal input stream.</summary>
    public byte[] CommitImeText(string text)
    {
        _textInputClient.SyncPreedit(null);
        _localImeText.Value = null;
        if (string.IsNullOrEmpty(text))
        {
            InvalidateSurface();
            NotifyImeStateChanged();
            return [];
        }
        var bytes = System.Text.Encoding.UTF8.GetBytes(text);
        OnData?.Invoke(bytes);
        _revision.Value = _revision.Peek() + 1;
        NotifyImeStateChanged();
        return bytes;
    }

    private Rect ComputeImeCaretRect(string preedit, int selectionEnd)
    {
        var frame = ActiveBackend.CaptureFrame();
        var metrics = Metrics;
        float pad = Math.Clamp(Padding, 0f, 32f);
        float ox = 0f;
        float oy = 0f;
        if (_surfaceRef.Current is { IsAttached: true } el)
        {
            var box = el.GetBoundingClientRect();
            if (!box.IsFinite || box.Width <= 0f) box = el.BoundingRect;
            if (box.IsFinite)
            {
                ox = box.Left;
                oy = box.Top;
            }
        }

        float cw = MathF.Max(1f, metrics.CellWidth);
        float ch = MathF.Max(1f, metrics.CellHeight);
        float preeditOffsetCells = MeasurePreeditCells(preedit, selectionEnd);
        float x = ox + pad + (frame.Cursor.Column + preeditOffsetCells) * cw;
        float y = oy + pad + frame.Cursor.Row * ch;
        float w = frame.Cursor.Style == CursorStyle.Bar ? MathF.Max(1f, CursorBarWidth) : cw;
        return new Rect(x, y, w, ch);
    }

    private static float MeasurePreeditCells(string text, int length)
    {
        if (string.IsNullOrEmpty(text) || length <= 0) return 0f;
        int end = Math.Clamp(length, 0, text.Length);
        int cells = 0;
        for (int i = 0; i < end; i++)
        {
            int cp;
            if (char.IsHighSurrogate(text[i]) && i + 1 < end && char.IsLowSurrogate(text[i + 1]))
            {
                cp = char.ConvertToUtf32(text[i], text[i + 1]);
                i++;
            }
            else
            {
                cp = text[i];
            }
            cells += cp >= 0x1100 ? 2 : 1;
        }
        return cells;
    }

    /// <summary>
    /// <see cref="ITextInputClient"/> bridge connecting AwAUI's native platform IME
    /// (macOS NSTextInputClient, Windows TSF, Linux IBus/Fcitx, Web Composition) to <see cref="TerminalView"/>.
    /// </summary>
    private sealed class TerminalTextInputClient(TerminalView owner) : ITextInputClient
    {
        private string _preedit = string.Empty;
        private TextInputRange _preeditSelection;

        public bool IsComposing => _preedit.Length > 0;

        public TextInputOptions Options => new(TextInputContentType.Text, multiline: false, autoCorrect: false)
        {
            IsReadOnly = false,
        };

        public int Length => _preedit.Length;

        public TextInputRange Selection
        {
            get => _preeditSelection;
            set
            {
                int s = Math.Clamp(value.Start, 0, _preedit.Length);
                int e = Math.Clamp(value.End, 0, _preedit.Length);
                _preeditSelection = new TextInputRange(s, e);
            }
        }

        public TextInputRange? Composition => _preedit.Length > 0 ? new TextInputRange(0, _preedit.Length) : null;

        public string GetText(TextInputRange range)
        {
            if (_preedit.Length == 0) return string.Empty;
            int s = Math.Clamp(Math.Min(range.Start, range.End), 0, _preedit.Length);
            int e = Math.Clamp(Math.Max(range.Start, range.End), s, _preedit.Length);
            return e > s ? _preedit.Substring(s, e - s) : string.Empty;
        }

        public Rect GetCaretRect() => owner.ComputeImeCaretRect(_preedit, _preeditSelection.End);

        public Rect GetTextBounds(TextInputRange range)
        {
            if (_preedit.Length == 0) return GetCaretRect();
            int s = Math.Clamp(Math.Min(range.Start, range.End), 0, _preedit.Length);
            int e = Math.Clamp(Math.Max(range.Start, range.End), s, _preedit.Length);
            var startRect = owner.ComputeImeCaretRect(_preedit, s);
            var endRect = owner.ComputeImeCaretRect(_preedit, e);
            float width = MathF.Max(startRect.Width, endRect.Left - startRect.Left);
            return new Rect(startRect.Left, startRect.Top, width, startRect.Height);
        }

        public void SetComposition(string text, TextInputRange selection)
        {
            text ??= string.Empty;
            _preedit = text;
            int s = Math.Clamp(selection.Start, 0, text.Length);
            int e = Math.Clamp(selection.End, 0, text.Length);
            _preeditSelection = new TextInputRange(s, e);
            owner._localImeText.Value = text.Length > 0 ? text : null;
            owner.InvalidateSurface();
            owner.NotifyImeStateChanged();
        }

        public void Commit(string text)
        {
            ClearPreedit();
            owner.CommitImeText(text);
        }

        public void ReplaceRange(TextInputRange range, string text)
        {
            text ??= string.Empty;
            if (_preedit.Length == 0)
            {
                if (text.Length > 0)
                {
                    owner.CommitImeText(text);
                }
                return;
            }
            int s = Math.Clamp(Math.Min(range.Start, range.End), 0, _preedit.Length);
            int e = Math.Clamp(Math.Max(range.Start, range.End), s, _preedit.Length);
            string updated = string.Concat(_preedit.AsSpan(0, s), text, _preedit.AsSpan(e));
            int caret = s + text.Length;
            SetComposition(updated, new TextInputRange(caret, caret));
        }

        public void SyncPreedit(string? preedit)
        {
            if (string.IsNullOrEmpty(preedit))
            {
                ClearPreedit();
                return;
            }
            _preedit = preedit;
            _preeditSelection = new TextInputRange(preedit.Length, preedit.Length);
        }

        public void ClearPreedit()
        {
            _preedit = string.Empty;
            _preeditSelection = default;
        }
    }

    private TerminalTextMetrics? ResolveTextMetrics(TextEngine? engineOverride = null)
    {
        var engine = engineOverride ?? (_surfaceRef.Current as DrawingSurfaceElement)?.TextEngine ?? Root?.TextEngine;
        if (engine is null)
        {
            return null;
        }

        float fs = Math.Clamp(FontSize, 8f, 48f);
        double lh = Math.Clamp(LineHeight, 0.9, 2.5);
        if (_resolvedTextMetrics is { } cached
            && ReferenceEquals(cached.Engine, engine)
            && string.Equals(_cachedFontFamily, FontFamily, StringComparison.Ordinal)
            && MathF.Abs(cached.FontSize - fs) < 0.001f
            && Math.Abs(cached.LineHeightRatio - lh) < 0.0001)
        {
            return cached;
        }

        _cachedFontFamily = FontFamily;
        _resolvedTextMetrics = TerminalTextMetrics.GetOrCreate(engine, FontFamily, fs, lh);
        return _resolvedTextMetrics;
    }

    private void SyncSubscription(ITerminalBackend backend)
    {
        if (ReferenceEquals(_subscribedBackend, backend)) return;
        Unsubscribe();
        _subscribedBackend = backend;
        backend.FrameChanged += OnBackendFrameChanged;
        backend.TitleChanged += OnBackendTitleChanged;
        backend.Bell += OnBackendBell;
        backend.OutputReady += OnBackendOutputReady;
        backend.ShellCommandChanged += OnBackendShellCommandChanged;
        backend.ClipboardRequested += OnBackendClipboardRequested;
    }

    private void Unsubscribe()
    {
        if (_subscribedBackend is not null)
        {
            _subscribedBackend.FrameChanged -= OnBackendFrameChanged;
            _subscribedBackend.TitleChanged -= OnBackendTitleChanged;
            _subscribedBackend.Bell -= OnBackendBell;
            _subscribedBackend.OutputReady -= OnBackendOutputReady;
            _subscribedBackend.ShellCommandChanged -= OnBackendShellCommandChanged;
            _subscribedBackend.ClipboardRequested -= OnBackendClipboardRequested;
            _subscribedBackend = null;
        }
    }

    private void OnBackendOutputReady(object? sender, byte[] replyBytes)
    {
        if (replyBytes.Length == 0) return;
        if (ForwardBackendOutput || ReferenceEquals(sender, _ownedBackend))
        {
            OnData?.Invoke(replyBytes);
        }
    }

    private void OnBackendShellCommandChanged(object? sender, TerminalShellCommandEvent e)
    {
        OnShellCommand?.Invoke(e);
    }

    private void OnBackendClipboardRequested(object? sender, TerminalClipboardRequest request)
    {
        OnClipboardRequested?.Invoke(request);
        if (!request.IsQuery && AllowOsc52ClipboardWrite && request.Text is { } text
            && Platform.Clipboard is { IsSupported: true } clipboard)
        {
            _ = clipboard.SetTextAsync(text);
        }
    }

    private void ClearImageBitmapCache()
    {
        foreach (var entry in _imageBitmapCache.Values)
        {
            entry.Bitmap.Dispose();
        }
        _imageBitmapCache.Clear();
    }

    private void OnBackendFrameChanged(object? sender, EventArgs e)
    {
        if (_surfaceRef.Current is DrawingSurfaceElement surf
            && _subscribedBackend is { } b
            && b.Columns == _lastCols
            && b.Rows == _lastRows)
        {
            surf.InvalidatePaint();
            NotifyImeIfCursorMoved(b);
            return;
        }
        _revision.Value = _revision.Peek() + 1;
        if (_subscribedBackend is { } backend)
        {
            NotifyImeIfCursorMoved(backend);
        }
    }

    private void NotifyImeIfCursorMoved(ITerminalBackend backend)
    {
        if (_nativeFocused != true)
            return;

        var cursor = backend.CaptureFrame().Cursor;
        if (cursor.Row == _lastCursorRow && cursor.Column == _lastCursorCol)
            return;

        _lastCursorRow = cursor.Row;
        _lastCursorCol = cursor.Column;
        NotifyImeStateChanged();
    }

    private void NotifyImeStateChanged()
    {
        _surfaceRef.Current?.NotifyTextInputStateChanged();
    }

    private void InvalidateSurface()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement surf)
        {
            surf.InvalidatePaint();
        }
    }

    private void OnSurfaceFocusChanged(bool focused)
    {
        if (_nativeFocused == focused) return;
        _nativeFocused = focused;
        if (!focused)
        {
            if (_textInputClient.IsComposing)
            {
                _textInputClient.ClearPreedit();
                _localImeText.Value = null;
                _surfaceRef.Current?.ResetTextInputComposition();
            }
        }
        else
        {
            NotifyImeStateChanged();
        }
        var focusSeq = ActiveBackend.EncodeFocus(focused);
        if (focusSeq.Length > 0)
        {
            OnData?.Invoke(focusSeq);
        }
        InvalidateSurface();
    }

    private void OnSurfaceContentBoxChanged(Rect contentBox, float _)
    {
        _lastMeasuredContentBox = contentBox;
        var metrics = ResolveTextMetrics()?.CellMetrics ?? CellMetrics.FromFont(FontSize, LineHeight);
        ReportViewportSizeIfChanged(contentBox, metrics);
    }

    private void ReportViewportSizeIfChanged(Rect contentBox, CellMetrics metrics)
    {
        if (contentBox.Width <= 0f || contentBox.Height <= 0f) return;
        float pad = Math.Clamp(Padding, 0f, 32f);
        float innerW = MathF.Max(0f, contentBox.Width - pad * 2f);
        float innerH = MathF.Max(0f, contentBox.Height - pad * 2f);
        int cols = Math.Max(1, (int)MathF.Floor(innerW / MathF.Max(1f, metrics.CellWidth)));
        int rows = Math.Max(1, (int)MathF.Floor(innerH / MathF.Max(1f, metrics.CellHeight)));
        if (cols == _lastReportedCols && rows == _lastReportedRows) return;
        _lastReportedCols = cols;
        _lastReportedRows = rows;
        OnViewportSizeChanged?.Invoke(cols, rows);
    }

    private void PaintTerminalSurface(DrawingSurfacePaintContext ctx)
    {
        var backend = ActiveBackend;
        var textMetrics = ResolveTextMetrics(ctx.TextEngine);
        var metrics = textMetrics?.CellMetrics ?? CellMetrics.FromFont(FontSize, LineHeight);
        if (backend is ManagedVtBackend mvt)
        {
            mvt.CellPixelWidth = Math.Max(1, (int)MathF.Round(metrics.CellWidth));
            mvt.CellPixelHeight = Math.Max(1, (int)MathF.Round(metrics.CellHeight));
        }
        float pad = Math.Clamp(Padding, 0f, 32f);
        var frame = backend.CaptureFrame();
        string? imeText = _localImeText.Peek() ?? ImeCompositionText;
        bool effectiveFocused = IsFocused && (_nativeFocused ?? true);
        var stats = default(TerminalRenderStats);

        DrawTerminal(
            ctx.DrawingContext, ctx.ContentBox, frame, metrics, pad, _rowCache, _rowRenderCache, BoldIsBright, MinimumContrastRatio,
            CustomGlyphs, effectiveFocused, UnfocusedCursorStyle, MathF.Max(1f, CursorBarWidth), CursorTextColor,
            HoveredLink, LinkForeground, imeText, textMetrics, _glyphLayoutCache, ref stats, _imageBitmapCache);

        LastGlyphRunBatchCount = stats.GlyphRunBatches;
        LastShapedLayoutDrawCount = stats.ShapedLayoutDraws;
        LastFallbackGlyphDrawCount = stats.FallbackGlyphDraws;
    }

    private void OnBackendTitleChanged(object? sender, string title)
    {
        OnTitleChanged?.Invoke(title);
    }

    private void OnBackendBell(object? sender, EventArgs e)
    {
        OnBell?.Invoke();
    }

    protected override Node Build()
    {
        _buildCount++;
        _paintVersion++;
        _ = _revision.Value;
        _ = _localImeText.Value;
        var backend = ActiveBackend;
        SyncSubscription(backend);
        _lastCols = backend.Columns;
        _lastRows = backend.Rows;

        var metrics = Metrics;
        float pad = Math.Clamp(Padding, 0f, 32f);
        if (_lastMeasuredContentBox.Width > 0f && _lastMeasuredContentBox.Height > 0f)
        {
            ReportViewportSizeIfChanged(_lastMeasuredContentBox, metrics);
        }

        bool fill = FillContainer || float.IsNaN(Width) || Width <= 0f || float.IsNaN(Height) || Height <= 0f;
        float? fixedWidth = (!FillContainer && !float.IsNaN(Width) && Width > 0f) ? Math.Clamp(Width, 160f, 2400f) : null;
        float? fixedHeight = (!FillContainer && !float.IsNaN(Height) && Height > 0f) ? Math.Clamp(Height, 80f, 1600f) : null;

        string surfaceStyle = (fixedWidth, fixedHeight) switch
        {
            ({ } w, { } h) => string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", w, h),
            ({ } w, null) => string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: 100%;", w),
            (null, { } h) => string.Format(CultureInfo.InvariantCulture, "width: 100%; height: {0:0.##}px;", h),
            _ => "width: 100%; height: 100%;",
        };

        var surface = new DrawingSurface(_drawTerminal)
        {
            Ref = _surfaceRef,
            TabIndex = 0,
            TextInputClient = _textInputClient,
            Width = fixedWidth,
            Height = fixedHeight,
            PaintVersion = _paintVersion,
            Style = surfaceStyle,
            Class = fill
                ? "block flex-1 w-full h-full min-w-0 min-h-0 cursor-text select-none outline-none"
                : "block cursor-text select-none outline-none",
            OnContentBoxChanged = OnSurfaceContentBoxChanged,
            OnPointerDown = e => OnSurfacePointerDown(e, backend, pad),
            OnPointerMove = e => OnSurfacePointerMove(e, backend, pad),
            OnPointerUp = e => OnSurfacePointerUp(e, backend, pad),
            OnPointerCancel = _ =>
            {
                _selecting = false;
                _activeMouseButton = TerminalMouseButton.None;
            },
            OnWheel = e => OnSurfaceWheel(e, backend, pad),
            OnKeyDown = e => OnSurfaceKeyDown(e),
            OnKeyUp = e => OnSurfaceKeyUp(e),
            OnFocus = _ => OnSurfaceFocusChanged(true),
            OnBlur = _ => OnSurfaceFocusChanged(false),
        };
        surface.Attributes["data-slot"] = "arc-terminal-surface";

        var children = new NodeList(2);
        if (ShowHeader)
        {
            string headerText = string.IsNullOrWhiteSpace(backend.Title)
                ? $"Terminal ({backend.Columns}×{backend.Rows})"
                : backend.Title;
            var header = new Div
            {
                Class = "flex items-center justify-between border-b border-border bg-surface-muted/80 px-3 py-1.5 text-xs font-medium text-secondary",
                Children =
                [
                    new UIText(headerText),
                    new UIText($"{backend.Columns}×{backend.Rows}"),
                ],
            };
            header.Attributes["data-slot"] = "arc-terminal-header";
            children.Add(header);
        }

        children.Add(surface);

        var root = new Div
        {
            Children = children,
        };
        root.Attributes["data-slot"] = "arc-terminal";
        root.Attributes["data-cols"] = backend.Columns.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-rows"] = backend.Rows.ToString(CultureInfo.InvariantCulture);
        if (Rest is { Count: > 0 }) root.MergeAttributes(Rest);
        string baseRootClass = fill
            ? "flex flex-col w-full h-full min-w-0 min-h-0 overflow-hidden"
            : "inline-flex flex-col overflow-hidden";
        if (ShowBorder)
        {
            baseRootClass += " rounded-panel border border-border shadow-resting";
        }
        root.Class = TailwindMerge.Cn(baseRootClass, root.Class.Text, Class);
        return root;
    }

    private ViewportPoint HitTestCell(Point position, CellMetrics metrics, float pad, ITerminalBackend backend)
    {
        float lx = position.X;
        float ly = position.Y;
        if (_surfaceRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
            lx -= rect.Left;
            ly -= rect.Top;
        }
        int col = Math.Clamp((int)((lx - pad) / MathF.Max(1f, metrics.CellWidth)), 0, Math.Max(0, backend.Columns - 1));
        int row = Math.Clamp((int)((ly - pad) / MathF.Max(1f, metrics.CellHeight)), 0, Math.Max(0, backend.Rows - 1));
        return new ViewportPoint(col, row);
    }

    private static TerminalKeyModifiers ToTerminalModifiers(KeyModifiers modifiers)
    {
        var mods = TerminalKeyModifiers.None;
        if ((modifiers & KeyModifiers.Shift) != 0) mods |= TerminalKeyModifiers.Shift;
        if ((modifiers & KeyModifiers.Alt) != 0) mods |= TerminalKeyModifiers.Alt;
        if ((modifiers & KeyModifiers.Control) != 0) mods |= TerminalKeyModifiers.Control;
        if ((modifiers & KeyModifiers.Meta) != 0) mods |= TerminalKeyModifiers.Meta;
        return mods;
    }

    private static TerminalMouseButton ToMouseButton(PointerButtons button)
    {
        if ((button & PointerButtons.Left) != 0) return TerminalMouseButton.Left;
        if ((button & PointerButtons.Middle) != 0) return TerminalMouseButton.Middle;
        if ((button & PointerButtons.Right) != 0) return TerminalMouseButton.Right;
        return TerminalMouseButton.None;
    }

    private void OnSurfacePointerDown(PointerEvent e, ITerminalBackend backend, float pad)
    {
        _surfaceRef.Current?.Focus();
        var pt = HitTestCell(e.Position, Metrics, pad, backend);

        // Shift bypasses terminal mouse reporting for local text selection (matching xterm / Ghostty / VS Code).
        if (backend.InputModes.MouseTracking != TerminalMouseTrackingMode.None
            && (e.Modifiers & KeyModifiers.Shift) == 0)
        {
            var btn = ToMouseButton(e.Button);
            if (btn == TerminalMouseButton.None) btn = TerminalMouseButton.Left;
            _activeMouseButton = btn;
            _lastReportedMouseCell = pt;
            _selecting = false;
            var encoded = backend.EncodeMouse(new TerminalMouseEvent(
                TerminalMouseEventKind.Press, btn, pt.Column, pt.Row, ToTerminalModifiers(e.Modifiers)));
            if (encoded.Length > 0)
            {
                OnData?.Invoke(encoded);
                e.PreventDefault();
            }
            return;
        }

        long nowMs = Environment.TickCount64;
        if (pt == _lastClickCell && nowMs - _lastClickTickMs <= 450)
        {
            _clickCount = Math.Min(3, _clickCount + 1);
        }
        else
        {
            _clickCount = 1;
            _lastClickCell = pt;
        }
        _lastClickTickMs = nowMs;

        if (_clickCount == 1)
        {
            var frame = backend.CaptureFrame();
            if ((uint)pt.Row < (uint)frame.Rows.Length && (uint)pt.Column < (uint)frame.Rows[pt.Row].Cells.Length)
            {
                ulong cell = frame.Rows[pt.Row].Cells[pt.Column];
                int styleIdx = TCell.StyleIndex(cell);
                if (TCell.Hyperlink(cell) && (uint)styleIdx < (uint)frame.Rows[pt.Row].Styles.Length)
                {
                    string? url = frame.LinkOf(frame.Rows[pt.Row].Styles[styleIdx]);
                    if (!string.IsNullOrEmpty(url))
                    {
                        OnLinkClick?.Invoke(url);
                    }
                }
            }
        }

        if (_clickCount == 2)
        {
            _selecting = false;
            backend.Select(SelectionRequest.Word(pt));
            return;
        }
        if (_clickCount >= 3)
        {
            _selecting = false;
            backend.Select(SelectionRequest.Line(pt));
            return;
        }

        _selecting = true;
        _rectSelecting = (e.Modifiers & KeyModifiers.Alt) != 0;
        _dragAnchor = pt;
        _lastDragPt = pt;
        backend.ClearSelection();
    }

    private void OnSurfacePointerMove(PointerEvent e, ITerminalBackend backend, float pad)
    {
        var tracking = backend.InputModes.MouseTracking;
        if (tracking is TerminalMouseTrackingMode.ButtonEvent or TerminalMouseTrackingMode.AnyEvent
            && (e.Modifiers & KeyModifiers.Shift) == 0
            && (tracking == TerminalMouseTrackingMode.AnyEvent || _activeMouseButton != TerminalMouseButton.None))
        {
            var pt = HitTestCell(e.Position, Metrics, pad, backend);
            if (pt == _lastReportedMouseCell) return;
            _lastReportedMouseCell = pt;
            var encoded = backend.EncodeMouse(new TerminalMouseEvent(
                TerminalMouseEventKind.Move, _activeMouseButton, pt.Column, pt.Row, ToTerminalModifiers(e.Modifiers)));
            if (encoded.Length > 0)
            {
                OnData?.Invoke(encoded);
            }
            return;
        }

        if (!_selecting) return;
        var selPt = HitTestCell(e.Position, Metrics, pad, backend);
        if (selPt == _lastDragPt) return;
        _lastDragPt = selPt;
        backend.Select(SelectionRequest.Range(_dragAnchor, selPt, _rectSelecting));
    }

    private void OnSurfacePointerUp(PointerEvent e, ITerminalBackend backend, float pad)
    {
        if (_activeMouseButton != TerminalMouseButton.None)
        {
            var btn = ToMouseButton(e.Button);
            if (btn == TerminalMouseButton.None) btn = _activeMouseButton;
            var pt = HitTestCell(e.Position, Metrics, pad, backend);
            _activeMouseButton = TerminalMouseButton.None;
            var encoded = backend.EncodeMouse(new TerminalMouseEvent(
                TerminalMouseEventKind.Release, btn, pt.Column, pt.Row, ToTerminalModifiers(e.Modifiers)));
            if (encoded.Length > 0)
            {
                OnData?.Invoke(encoded);
                e.PreventDefault();
            }
        }
        _selecting = false;
    }

    private void OnSurfaceWheel(WheelEvent e, ITerminalBackend backend, float pad)
    {
        float linePx = MathF.Max(12f, Metrics.CellHeight);
        int deltaLines;
        if (e.IsPrecise)
        {
            _wheelAccumulatorY += e.DeltaY;
            deltaLines = (int)(_wheelAccumulatorY / linePx);
            if (deltaLines == 0) return;
            _wheelAccumulatorY -= deltaLines * linePx;
        }
        else
        {
            _wheelAccumulatorY = 0f;
            if (MathF.Abs(e.DeltaY) < 0.01f) return;
            int scaled = (int)MathF.Round(e.DeltaY / linePx);
            deltaLines = scaled != 0 ? scaled : (e.DeltaY > 0f ? 1 : -1);
        }

        // Shift+Wheel bypasses terminal mouse reporting and scrolls local scrollback directly.
        if ((e.Modifiers & KeyModifiers.Shift) == 0)
        {
            var pt = HitTestCell(e.Position, Metrics, pad, backend);
            var encoded = backend.EncodeWheel(deltaLines, pt.Column, pt.Row, ToTerminalModifiers(e.Modifiers));
            if (encoded.Length > 0)
            {
                OnData?.Invoke(encoded);
                e.PreventDefault();
                e.StopPropagation();
                return;
            }
        }

        backend.Scroll(ViewportScroll.Lines(deltaLines));
        e.PreventDefault();
        e.StopPropagation();
    }

    private bool IsPlatformTextInputActive() =>
        _surfaceRef.Current is { } surface &&
        surface.Root?.Input.TextInputMethod is not null &&
        ReferenceEquals(surface.Root.Input.ActiveTextInputElement, surface);

    private void OnSurfaceKeyDown(KeyEvent e)
    {
        if (EnableClipboardShortcuts)
        {
            bool isCopy = OperatingSystem.IsMacOS()
                ? (e.Modifiers & (KeyModifiers.Meta | KeyModifiers.Control | KeyModifiers.Alt)) == KeyModifiers.Meta
                  && string.Equals(e.Key, "c", StringComparison.OrdinalIgnoreCase)
                : (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Shift | KeyModifiers.Alt | KeyModifiers.Meta)) == (KeyModifiers.Control | KeyModifiers.Shift)
                  && string.Equals(e.Key, "c", StringComparison.OrdinalIgnoreCase);
            if (isCopy && !string.IsNullOrEmpty(ActiveBackend.GetSelectedText(TextFormat.Plain)))
            {
                _ = CopySelectionAsync();
                e.PreventDefault();
                e.StopPropagation();
                return;
            }

            bool isPaste = OperatingSystem.IsMacOS()
                ? (e.Modifiers & (KeyModifiers.Meta | KeyModifiers.Control | KeyModifiers.Alt)) == KeyModifiers.Meta
                  && string.Equals(e.Key, "v", StringComparison.OrdinalIgnoreCase)
                : (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Shift | KeyModifiers.Alt | KeyModifiers.Meta)) == (KeyModifiers.Control | KeyModifiers.Shift)
                  && string.Equals(e.Key, "v", StringComparison.OrdinalIgnoreCase);
            if (isPaste && Platform.Clipboard is { IsSupported: true })
            {
                _ = PasteFromClipboardAsync();
                e.PreventDefault();
                e.StopPropagation();
                return;
            }
        }

        // Let OS/workbench Meta (Cmd) shortcuts bubble without injecting raw characters into the shell.
        if ((e.Modifiers & KeyModifiers.Meta) != 0) return;

        // While an IME composition is active, let the native IME pipeline own keystrokes.
        if (_textInputClient.IsComposing) return;

        var modes = ActiveBackend.InputModes;
        bool structuredKeyMode = modes.Win32InputMode
            || (modes.KittyKeyboard & (KittyKeyboardFlags.ReportAllKeysAsEscapeCodes | KittyKeyboardFlags.ReportEventTypes)) != 0;

        // When a platform TextInputMethod is bound to this surface, plain printable keys
        // (without Ctrl/Alt and without explicit synthetic KeyEvent.Text) are committed via
        // ITextInputClient.Commit; skip KeyDown encoding here to prevent duplicate character input,
        // unless structured key reporting requires KeyDown metadata.
        if (!structuredKeyMode
            && (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt)) == 0
            && string.IsNullOrEmpty(e.Text)
            && !string.IsNullOrEmpty(e.Key)
            && e.Key.Length == 1
            && !char.IsControl(e.Key[0])
            && IsPlatformTextInputActive())
        {
            if (e.Key == " ")
            {
                e.PreventDefault();
                e.StopPropagation();
            }
            return;
        }

        var mods = ToTerminalModifiers(e.Modifiers);
        TerminalInputEncoder.TryMapPhysicalKeyToWin32(e.PhysicalKey, e.Key, out ushort vk, out ushort sc);
        var keyEvent = new TerminalKeyEvent(e.Key, mods, e.Text)
        {
            Kind = e.IsRepeat ? TerminalKeyEventKind.Repeat : TerminalKeyEventKind.Press,
            VirtualKey = vk,
            ScanCode = sc,
        };

        var bytes = HandleKeyInput(keyEvent);
        if (bytes.Length > 0)
        {
            e.PreventDefault();
            e.StopPropagation();
        }
    }

    private void OnSurfaceKeyUp(KeyEvent e)
    {
        if ((e.Modifiers & KeyModifiers.Meta) != 0 || _textInputClient.IsComposing) return;
        var modes = ActiveBackend.InputModes;
        if (!modes.Win32InputMode && (modes.KittyKeyboard & KittyKeyboardFlags.ReportEventTypes) == 0)
        {
            return;
        }

        var mods = ToTerminalModifiers(e.Modifiers);
        TerminalInputEncoder.TryMapPhysicalKeyToWin32(e.PhysicalKey, e.Key, out ushort vk, out ushort sc);
        var bytes = HandleKeyInput(new TerminalKeyEvent(e.Key, mods, e.Text)
        {
            Kind = TerminalKeyEventKind.Release,
            VirtualKey = vk,
            ScanCode = sc,
        });
        if (bytes.Length > 0)
        {
            e.PreventDefault();
            e.StopPropagation();
        }
    }

    private static Color ToColor(TerminalRgb rgb, float alpha = 1f)
        => new(rgb.R / 255f, rgb.G / 255f, rgb.B / 255f, alpha);

    internal static void DrawTerminal(
        DrawingContext dc,
        Rect bounds,
        FrameSnapshot frame,
        CellMetrics metrics,
        float pad,
        TerminalRowCache rowCache,
        bool boldIsBright,
        double minContrast,
        bool customGlyphs,
        bool isFocused,
        TerminalUnfocusedCursorStyle unfocusedStyle,
        float cursorBarWidth,
        Color? cursorTextColor,
        IReadOnlyList<CellSpan>? hoveredLink,
        Color? linkForeground,
        string? imeCompositionText,
        TerminalTextMetrics? textMetrics,
        TerminalGlyphLayoutCache? layoutCache,
        ref TerminalRenderStats stats)
    {
        DrawTerminal(
            dc, bounds, frame, metrics, pad, rowCache, new TerminalRowRenderCache(), boldIsBright, minContrast,
            customGlyphs, isFocused, unfocusedStyle, cursorBarWidth, cursorTextColor, hoveredLink, linkForeground,
            imeCompositionText, textMetrics, layoutCache, ref stats);
    }

    internal static void DrawTerminal(
        DrawingContext dc,
        Rect bounds,
        FrameSnapshot frame,
        CellMetrics metrics,
        float pad,
        TerminalRowCache rowCache,
        TerminalRowRenderCache rowRenderCache,
        bool boldIsBright,
        double minContrast,
        bool customGlyphs,
        bool isFocused,
        TerminalUnfocusedCursorStyle unfocusedStyle,
        float cursorBarWidth,
        Color? cursorTextColor,
        IReadOnlyList<CellSpan>? hoveredLink,
        Color? linkForeground,
        string? imeCompositionText,
        TerminalTextMetrics? textMetrics,
        TerminalGlyphLayoutCache? layoutCache,
        ref TerminalRenderStats stats,
        Dictionary<uint, (int Revision, Bitmap Bitmap)>? imageBitmapCache = null)
    {
        var palette = frame.Palette;
        dc.FillRect(bounds, ToColor(palette.Background));

        float ox = bounds.Left + pad;
        float oy = bounds.Top + pad;
        float cw = metrics.CellWidth;
        float ch = metrics.CellHeight;

        // 0a. Inline graphics placed behind text (ZIndex < 0)
        if (frame.Images.Count > 0)
        {
            DrawInlineImages(dc, frame.Images, ox, oy, cw, ch, behindText: true, imageBitmapCache);
        }

        // 0 & 1. Batched row backgrounds, decorations, cached ASCII GlyphRuns, shaped Unicode/CJK, and custom glyphs
        TerminalRowRenderer.DrawRowsCore(
            dc, bounds, frame, metrics, pad, rowCache, rowRenderCache, textMetrics, layoutCache,
            boldIsBright, minContrast, customGlyphs,
            isExternalCustomGlyph: null, drawExternalCustomGlyph: null, ref stats);

        // 1b. Inline graphics placed above text (ZIndex >= 0)
        if (frame.Images.Count > 0)
        {
            DrawInlineImages(dc, frame.Images, ox, oy, cw, ch, behindText: false, imageBitmapCache);
        }

        // 2. Search highlights
        if (frame.Search is { } search)
        {
            var rectBatch = t_rectScratch ??= new List<Rect>(64);
            rectBatch.Clear();
            foreach (var span in search.Matches)
            {
                float rw = (span.EndColumn - span.StartColumn + 1) * cw;
                if (rw > 0f && ch > 0f)
                    rectBatch.Add(new Rect(ox + span.StartColumn * cw, oy + span.Row * ch, rw, ch));
            }
            if (rectBatch.Count > 0)
                dc.FillRects(CollectionsMarshal.AsSpan(rectBatch), new Color(0.95f, 0.78f, 0.22f, 0.32f));

            rectBatch.Clear();
            foreach (var span in search.Selected)
            {
                float rw = (span.EndColumn - span.StartColumn + 1) * cw;
                if (rw > 0f && ch > 0f)
                    rectBatch.Add(new Rect(ox + span.StartColumn * cw, oy + span.Row * ch, rw, ch));
            }
            if (rectBatch.Count > 0)
                dc.FillRects(CollectionsMarshal.AsSpan(rectBatch), new Color(0.98f, 0.52f, 0.16f, 0.55f));
        }

        // 3. Selection overlay
        if (frame.Selection.Length > 0)
        {
            var rectBatch = t_rectScratch ??= new List<Rect>(64);
            rectBatch.Clear();
            foreach (var span in frame.Selection)
            {
                float rw = (span.EndColumn - span.StartColumn + 1) * cw;
                if (rw > 0f && ch > 0f)
                    rectBatch.Add(new Rect(ox + span.StartColumn * cw, oy + span.Row * ch, rw, ch));
            }
            if (rectBatch.Count > 0)
                dc.FillRects(CollectionsMarshal.AsSpan(rectBatch), ToColor(palette.SelectionBackground, 0.38f));
        }

        // 4. Hovered link underlines
        if (hoveredLink is { Count: > 0 })
        {
            var lineBatch = t_lineScratch ??= new List<LineSegment>(16);
            lineBatch.Clear();
            var linkColor = linkForeground ?? ToColor(palette.Colors[12]);
            foreach (var span in hoveredLink)
            {
                float lx = ox + span.StartColumn * cw;
                float lw = (span.EndColumn - span.StartColumn + 1) * cw;
                float ly = oy + span.Row * ch + metrics.UnderlineY;
                if (lw > 0f)
                    lineBatch.Add(new LineSegment(new Point(lx, ly), new Point(lx + lw, ly)));
            }
            if (lineBatch.Count > 0)
                dc.DrawLines(CollectionsMarshal.AsSpan(lineBatch), linkColor, new Stroke(metrics.StrokeThickness));
        }

        // 5. Cursor
        if (frame.Cursor.Visible)
        {
            var cursorColor = ToColor(palette.Cursor);
            bool hasUnderCell = (uint)frame.Cursor.Row < (uint)frame.Rows.Length
                && (uint)frame.Cursor.Column < (uint)frame.Rows[frame.Cursor.Row].Cells.Length;
            ulong underCell = hasUnderCell ? frame.Rows[frame.Cursor.Row].Cells[frame.Cursor.Column] : 0UL;
            var underWidth = hasUnderCell ? TCell.Width(underCell) : CellWidth.Narrow;
            float cursorCellW = underWidth == CellWidth.Wide ? cw * 2f : cw;
            var cellRect = new Rect(ox + frame.Cursor.Column * cw, oy + frame.Cursor.Row * ch, cursorCellW, ch);

            if (!isFocused)
            {
                if (unfocusedStyle == TerminalUnfocusedCursorStyle.Hollow)
                {
                    dc.StrokeRect(cellRect, cursorColor, new Stroke(1f));
                }
                else if (unfocusedStyle == TerminalUnfocusedCursorStyle.Solid)
                {
                    dc.FillRect(cellRect, new Color(cursorColor.R, cursorColor.G, cursorColor.B, 0.5f));
                }
            }
            else
            {
                switch (frame.Cursor.Style)
                {
                    case CursorStyle.Bar:
                        dc.FillRect(new Rect(cellRect.Left, cellRect.Top, cursorBarWidth, ch), cursorColor);
                        break;
                    case CursorStyle.Underline:
                        dc.FillRect(new Rect(cellRect.Left, cellRect.Bottom - MathF.Max(2f, metrics.StrokeThickness * 1.5f), cursorCellW, MathF.Max(2f, metrics.StrokeThickness * 1.5f)), cursorColor);
                        break;
                    default:
                        dc.FillRect(cellRect, cursorColor);
                        if (hasUnderCell && underWidth != CellWidth.SpacerTail)
                        {
                            uint underCp = TCell.Codepoint(underCell);
                            if (underCp > 0x20)
                            {
                                var curRow = frame.Rows[frame.Cursor.Row];
                                int styleIdx = TCell.StyleIndex(underCell);
                                var style = (uint)styleIdx < (uint)curRow.Styles.Length ? curRow.Styles[styleIdx] : ResolvedStyle.Default;
                                bool underBold = (style.Flags & StyleFlags.Bold) != 0;
                                bool underItalic = (style.Flags & StyleFlags.Italic) != 0;
                                var textCol = cursorTextColor ?? ToColor(palette.Background);
                                DrawSingleCell(
                                    dc, curRow, frame.Cursor.Column, underCell, underCp, cellRect, metrics,
                                    textMetrics, layoutCache, customGlyphs, textCol, underBold, underItalic, ref stats);
                            }
                        }
                        break;
                }
            }
        }

        // 6. IME composition preview pill at cursor
        if (!string.IsNullOrEmpty(imeCompositionText))
        {
            float ix = ox + frame.Cursor.Column * cw;
            float iy = oy + frame.Cursor.Row * ch;
            var imeFg = ToColor(palette.Foreground);
            TextLayout? imeLayout = textMetrics is not null
                ? BuildOrGetShapedLayout(textMetrics, layoutCache, imeCompositionText, bold: false, italic: false, imeFg)
                : null;
            float iw = imeLayout is not null
                ? MathF.Max(cw * 2f, imeLayout.Width + 6f)
                : MathF.Max(cw * 2f, imeCompositionText.Length * cw + 6f);
            var imeRect = new Rect(ix, iy, iw, ch);
            dc.FillRect(imeRect, ToColor(palette.Colors[4], 0.92f));
            if (imeLayout is not null)
            {
                imeLayout.Paint(dc, new Point(ix + 3f, iy + MathF.Max(0f, (ch - imeLayout.Height) * 0.5f)));
                stats.ShapedLayoutDraws++;
            }
            dc.DrawLine(new Point(imeRect.Left, imeRect.Bottom - 1f), new Point(imeRect.Right, imeRect.Bottom - 1f), imeFg, new Stroke(1.5f));
        }

        // 7. Scrollbar indicator when scrollback exists
        if (frame.Scrollbar.TotalRows > frame.Scrollbar.VisibleRows)
        {
            float trackH = MathF.Max(16f, bounds.Height - 8f);
            float thumbH = MathF.Max(18f, trackH * ((float)frame.Scrollbar.VisibleRows / frame.Scrollbar.TotalRows));
            float maxOff = MathF.Max(1f, frame.Scrollbar.TotalRows - frame.Scrollbar.VisibleRows);
            float thumbY = bounds.Top + 4f + (trackH - thumbH) * (frame.Scrollbar.Offset / maxOff);
            dc.FillRect(new Rect(bounds.Right - 6f, thumbY, 4f, thumbH), new Color(1f, 1f, 1f, 0.28f));
        }
    }

    private static void DrawSingleCell(
        DrawingContext dc,
        RowSnapshot row,
        int col,
        ulong cell,
        uint cp,
        Rect cellRect,
        CellMetrics metrics,
        TerminalTextMetrics? textMetrics,
        TerminalGlyphLayoutCache? layoutCache,
        bool customGlyphs,
        Color fg,
        bool bold,
        bool italic,
        ref TerminalRenderStats stats)
    {
        if (customGlyphs && TerminalUnicode.IsBoxOrBlockGlyph(cp) &&
            TerminalBuiltInGlyphs.TryDrawCustomGlyph(dc, cp, cellRect, fg, metrics.StrokeThickness))
        {
            return;
        }

        if (textMetrics is not null)
        {
            if (cp >= 0x21 && cp <= 0x7E
                && TCell.Width(cell) == CellWidth.Narrow
                && !TCell.HasGrapheme(cell)
                && textMetrics.TryGetFaceAndAsciiTable(bold, italic, out var face, out var table)
                && face is not null
                && table is not null)
            {
                ushort gid = table[(int)cp];
                if (gid != 0)
                {
                    var run = new GlyphRun(face, textMetrics.FontSize, [gid], [Point.Zero]);
                    dc.DrawGlyphRun(run, new Point(cellRect.Left, cellRect.Top + metrics.Baseline), fg);
                    stats.GlyphRunBatches++;
                    return;
                }
            }

            string? text = row.TextAt(col);
            if (!string.IsNullOrEmpty(text))
            {
                DrawShapedCell(dc, textMetrics, layoutCache, text, cellRect.Left, cellRect.Top, metrics.CellHeight, bold, italic, fg);
                stats.ShapedLayoutDraws++;
            }
            return;
        }

        TerminalBuiltInGlyphs.DrawFallbackGlyph(dc, cp, cellRect, fg, bold, italic);
        stats.FallbackGlyphDraws++;
    }

    internal static void DrawShapedCell(
        DrawingContext dc,
        TerminalTextMetrics textMetrics,
        TerminalGlyphLayoutCache? layoutCache,
        string text,
        float x,
        float rowY,
        float cellHeight,
        bool bold,
        bool italic,
        Color fg)
    {
        var layout = BuildOrGetShapedLayout(textMetrics, layoutCache, text, bold, italic, fg);
        float y = rowY + MathF.Max(0f, (cellHeight - layout.Height) * 0.5f);
        layout.Paint(dc, new Point(x, y));
    }

    private static TextLayout BuildOrGetShapedLayout(
        TerminalTextMetrics textMetrics,
        TerminalGlyphLayoutCache? layoutCache,
        string text,
        bool bold,
        bool italic,
        Color fg)
    {
        if (layoutCache is not null)
        {
            return layoutCache.GetOrBuild(textMetrics, text, bold, italic, fg);
        }

        var lineHeight = AwAUI.Text.LineHeight.Pixels(textMetrics.CellMetrics.CellHeight);
        var style = new TextStyle
        {
            FontFamilies = textMetrics.FontFamilies,
            FontSize = textMetrics.FontSize,
            FontWeight = bold ? FontWeight.Bold : FontWeight.Normal,
            FontStyle = italic ? FontStyle.Italic : FontStyle.Normal,
            LineHeight = lineHeight,
            Color = fg,
        };
        var pb = new ParagraphBuilder(new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Left,
            LineHeight = lineHeight,
            WhiteSpace = WhiteSpace.Pre,
        }, textMetrics.Engine);
        pb.PushStyle(style);
        pb.AddText(text);
        pb.Pop();
        var layout = pb.Build();
        layout.Layout(float.PositiveInfinity);
        return layout;
    }

    internal static void DrawUnderline(DrawingContext dc, float x, float y, float width, UnderlineStyle style, Color color, float thickness)
    {
        if (!(width > 0f) || !float.IsFinite(x) || !float.IsFinite(y) || !float.IsFinite(width)) return;
        var stroke = new Stroke(thickness);
        switch (style)
        {
            case UnderlineStyle.Double:
            {
                Span<LineSegment> segs =
                [
                    new LineSegment(new Point(x, y - 1f), new Point(x + width, y - 1f)),
                    new LineSegment(new Point(x, y + 1.5f), new Point(x + width, y + 1.5f)),
                ];
                dc.DrawLines(segs, color, stroke);
                break;
            }
            case UnderlineStyle.Curly:
            {
                const float step = 3f;
                int maxPoints = (int)MathF.Ceiling(width / step) + 2;
                Point[]? rented = maxPoints > 128 ? ArrayPool<Point>.Shared.Rent(maxPoints) : null;
                Span<Point> points = rented is not null ? rented.AsSpan(0, maxPoints) : stackalloc Point[128];
                try
                {
                    points[0] = new Point(x, y - 1.2f);
                    int count = 1;
                    bool down = true;
                    float endX = x + width;
                    for (float px = x + step; px < endX + step && count < points.Length; px += step)
                    {
                        points[count++] = new Point(MathF.Min(endX, px), down ? y + 1.2f : y - 1.2f);
                        down = !down;
                    }
                    if (count >= 2) dc.DrawPolyline(points[..count], color, stroke);
                }
                finally
                {
                    if (rented is not null) ArrayPool<Point>.Shared.Return(rented);
                }
                break;
            }
            case UnderlineStyle.Dotted:
            {
                int maxDots = (int)MathF.Ceiling(width / 3f) + 1;
                Rect[]? rented = maxDots > 64 ? ArrayPool<Rect>.Shared.Rent(maxDots) : null;
                Span<Rect> dots = rented is not null ? rented.AsSpan(0, maxDots) : stackalloc Rect[64];
                try
                {
                    int count = 0;
                    float endX = x + width;
                    for (float px = x; px < endX && count < dots.Length; px += 3f)
                    {
                        dots[count++] = new Rect(px, y - 0.5f, 1.5f, thickness);
                    }
                    if (count > 0) dc.FillRects(dots[..count], color);
                }
                finally
                {
                    if (rented is not null) ArrayPool<Rect>.Shared.Return(rented);
                }
                break;
            }
            case UnderlineStyle.Dashed:
            {
                int maxDashes = (int)MathF.Ceiling(width / 6f) + 1;
                LineSegment[]? rented = maxDashes > 64 ? ArrayPool<LineSegment>.Shared.Rent(maxDashes) : null;
                Span<LineSegment> dashes = rented is not null ? rented.AsSpan(0, maxDashes) : stackalloc LineSegment[64];
                try
                {
                    int count = 0;
                    float endX = x + width;
                    for (float px = x; px < endX && count < dashes.Length; px += 6f)
                    {
                        float next = MathF.Min(endX, px + 3.5f);
                        if (next > px) dashes[count++] = new LineSegment(new Point(px, y), new Point(next, y));
                    }
                    if (count > 0) dc.DrawLines(dashes[..count], color, stroke);
                }
                finally
                {
                    if (rented is not null) ArrayPool<LineSegment>.Shared.Return(rented);
                }
                break;
            }
            default:
                dc.DrawLine(new Point(x, y), new Point(x + width, y), color, stroke);
                break;
        }
    }

    private static void DrawInlineImages(
        DrawingContext dc,
        IReadOnlyList<TerminalImagePlacement> images,
        float ox,
        float oy,
        float cw,
        float ch,
        bool behindText,
        Dictionary<uint, (int Revision, Bitmap Bitmap)>? cache)
    {
        for (int i = 0; i < images.Count; i++)
        {
            var img = images[i];
            if (behindText ? img.ZIndex >= 0 : img.ZIndex < 0) continue;
            if (img.PixelWidth <= 0 || img.PixelHeight <= 0 || img.RgbaPixels.Length < img.PixelWidth * img.PixelHeight * 4) continue;

            Bitmap? bmp = null;
            if (cache is not null)
            {
                if (cache.TryGetValue(img.ImageId, out var cached) && cached.Revision == img.Revision)
                {
                    bmp = cached.Bitmap;
                }
                else
                {
                    if (cached.Bitmap is not null)
                    {
                        cached.Bitmap.Dispose();
                    }
                    else if (cache.Count >= 64)
                    {
                        foreach (var kv in cache)
                        {
                            kv.Value.Bitmap.Dispose();
                            cache.Remove(kv.Key);
                            break;
                        }
                    }
                    bmp = Bitmap.FromRgbaUnpremultiplied(img.RgbaPixels, new PixelSize(img.PixelWidth, img.PixelHeight));
                    cache[img.ImageId] = (img.Revision, bmp);
                }
            }
            else
            {
                bmp = Bitmap.FromRgbaUnpremultiplied(img.RgbaPixels, new PixelSize(img.PixelWidth, img.PixelHeight));
            }

            float destW = img.Columns > 0 ? img.Columns * cw : img.PixelWidth;
            float destH = img.Rows > 0 ? img.Rows * ch : img.PixelHeight;
            if (destW > 0f && destH > 0f)
            {
                var dest = new Rect(ox + img.Column * cw, oy + img.Row * ch, destW, destH);
                dc.DrawImage(bmp, dest, ImageSampling.Linear, 1f);
            }
        }
    }
}
