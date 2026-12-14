using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using AwA.Arc.Editor;
using AwA.Arc.Editor.Commands;
using AwA.Arc.Editor.Config;
using AwA.Arc.Editor.Model;
using AwA.Arc.Editor.Model.BracketPairs;
using AwA.Arc.Editor.Platform;
using AwA.Arc.Editor.Platform.Markers;
using AwA.Arc.Editor.Standalone;
using AwA.Arc.Editor.Tokens;
using AwA.Arc.Editor.ViewLayout;
using AwA.Arc.Editor.ViewModel;
using EditorViewModel = AwA.Arc.Editor.ViewModel.ViewModel;
using EditorTextRange = AwA.Arc.Editor.TextRange;

namespace AwA.Arc;

[Flags]
internal enum CodeEditorLayers
{
    None = 0,
    Background = 1 << 0,
    Selection = 1 << 1,
    Text = 1 << 2,
    Decorations = 1 << 3,
    Cursors = 1 << 4,
    Gutter = 1 << 5,
    Minimap = 1 << 6,
    OverviewRuler = 1 << 7,
    ScrollBars = 1 << 8,
    All = Background | Selection | Text | Decorations | Cursors | Gutter | Minimap | OverviewRuler | ScrollBars,
}

internal enum CodeEditorMouseTargetType
{
    Unknown,
    GutterGlyphMargin,
    GutterLineNumbers,
    GutterLineDecorations,
    GutterViewZone,
    ContentText,
    ContentEmpty,
    ContentViewZone,
    ContentWidget,
    OverlayWidget,
    Scrollbar,
}

internal sealed record CodeEditorMouseTarget(CodeEditorMouseTargetType Type, TextPosition? Position, EditorTextRange? Range)
{
    public string? Detail { get; init; }
    public int MouseColumn { get; init; }
    public Point Point { get; init; }
}

internal sealed class CodeEditorMouseEvent(PointerEvent e, CodeEditorMouseTarget target)
{
    public PointerEvent Event { get; } = e;
    public CodeEditorMouseTarget Target { get; } = target;
    public bool Handled { get; set; }
}

/// <summary>An inline view zone inserted between model lines (e.g., CodeLens, Diff deleted/empty lines, PeekView).</summary>
internal sealed class CodeEditorViewZone
{
    public string Id { get; internal set; } = string.Empty;
    public int AfterLineNumber { get; set; }
    public int AfterColumn { get; set; }
    public double HeightInPx { get; set; }
    public Action<DrawingContext, Rect, CodeEditorPalette>? Draw { get; set; }
    public Func<Rect, Node>? BuildOverlayNode { get; set; }
}

/// <summary>Inline ghost text drawn at a model position (used by InlineCompletions).</summary>
internal sealed record CodeEditorGhostText(TextPosition Position, string Text);

/// <summary>
/// 5-layer self-drawn Monaco editor viewport built natively on Wave 0 <see cref="DrawingSurface"/> +
/// <see cref="CodeEditorShapedLine"/> + <see cref="CodeEditorTextInputClient"/>.
/// Each layer owns an independent <see cref="DrawingSurfaceElement"/> so cursor blink, selection drag,
/// decorations, gutter hover, minimap drag, and text edits repaint ONLY the affected layer(s).
/// </summary>
internal sealed class CodeEditorSurface : IDisposable
{
    private const double MinimapWidthPx = 84;
    private const double OverviewRulerWidthPx = 12;
    private const double ScrollBarSizePx = 10;
    private const double GutterPaddingRight = 14;
    private const double GutterLeadingPadding = 10;

    private readonly CodeEditor _editor;
    private readonly CodeEditorTextInputClient _textInputClient;
    private readonly List<ColorOverride> _overrideScratch = [];
    private readonly Dictionary<string, CodeEditorViewZone> _viewZones = new(StringComparer.Ordinal);
    private readonly List<CodeEditorGhostText> _ghostTexts = [];
    private readonly List<string> _currentChords = [];
    private readonly Dictionary<int, CodeEditorShapedLine> _viewLineCache = new(64);
    private readonly Dictionary<int, GlyphRun> _lineNumberGlyphCache = new(128);
    private readonly List<Marker> _cachedMarkers = [];
    private readonly Dictionary<int, (int Indent, int End)> _minimapBarCache = new(256);
    private int _minimapCacheVersion = -1;
    private int _minimapCacheLineCount = -1;
    private int _minimapCacheMaxCols = -1;
    private bool _minimapProjected;
    private bool _markersCacheDirty = true;
    private Point _lastHoverLocal = new(float.NaN, float.NaN);
    private double _maxObservedLineWidth;
    private double _lastAppliedMaxLineWidth = -1;
    private IDisposable? _stabilizeTimer;
    private long _capturedPointerId = long.MinValue;

    [ThreadStatic]
    private static ushort[]? t_asciiGlyphBuf;
    [ThreadStatic]
    private static Point[]? t_asciiPosBuf;

    private UIRoot? _root;
    private Element? _viewportEl;
    private DrawingSurfaceElement? _bgEl;
    private DrawingSurfaceElement? _selEl;
    private DrawingSurfaceElement? _textEl;
    private DrawingSurfaceElement? _decoEl;
    private DrawingSurfaceElement? _cursorEl;
    private DrawingSurfaceElement? _gutterEl;
    private DrawingSurfaceElement? _minimapEl;
    private DrawingSurfaceElement? _overviewEl;
    private DrawingSurfaceElement? _scrollEl;

    private CodeEditorTextMetrics _metrics;
    private CodeEditorTextCache _textCache;
    private CodeEditorPalette _palette;
    private Color[] _tokenPalette = [];
    private int _bracketColorBase = -1;
    private int _bracketColorCount;

    private double _viewportWidth = 640;
    private double _viewportHeight = 400;
    private double _gutterWidth = 48;
    private int _lastGutterDigits = 2;
    private double _minimapWidth;
    private double _overviewWidth = OverviewRulerWidthPx;
    private double _contentWidth = 580;

    private bool _focused;
    private bool _cursorBlinkOn = true;
    private IDisposable? _blinkTimer;
    private bool _draggingSelection;
    private bool _draggingGutter;
    private bool _draggingColumn;
    private bool _draggingMinimap;
    private bool _draggingVScroll;
    private bool _draggingHScroll;
    private TextPosition _dragAnchor = new(1, 1);
    private TextPosition _lastDragPos = new(-1, -1);
    private int _dragAnchorLine = 1;
    private int _lastDragGutterLine = -1;
    private int _dragClickCount = 1;
    private long _lastClickTicks;
    private Point _lastClickPos;
    private double _scrollDragStartOffset;
    private double _scrollDragStartPointer;
    private int _indentGuideCacheVersion = -1;
    private int _indentGuideCacheStart = -1;
    private int _indentGuideCacheEnd = -1;
    private IReadOnlyList<int>? _indentGuidesCache;
    private int _activeGuideCacheVersion = -1;
    private int _activeGuideCacheStart = -1;
    private int _activeGuideCacheEnd = -1;
    private int _activeGuideCacheLine = -1;
    private ActiveIndentGuideInfo _activeGuideCache;
    private KeybindingResolver? _keybindingResolver;
    private bool _disposed;

    internal bool IsPointerDragging => _draggingSelection || _draggingGutter || _draggingColumn;

    public CodeEditorSurface(CodeEditor editor)
    {
        _editor = editor;
        _palette = CodeEditorPalette.FromTokens(ArcThemeManager.PeekTokens());
        _metrics = CodeEditorTextMetrics.CreatePlaceholder(editor.EffectiveFontFamilies, editor.FontSize);
        _textCache = new CodeEditorTextCache(_metrics);
        _textInputClient = new CodeEditorTextInputClient(this);
        if (editor.Document is null) editor.MarkerService.MarkerChanged += OnMarkersChanged;
        RebuildTokenPalette();
    }

    private void OnMarkersChanged(IReadOnlyList<Uri> resources)
    {
        if (_editor.Model.IsDisposed()) return;
        var myUri = _editor.Model.Uri;
        for (var i = 0; i < resources.Count; i++)
        {
            if (resources[i] == myUri)
            {
                _markersCacheDirty = true;
                InvalidateLayers(CodeEditorLayers.OverviewRuler);
                return;
            }
        }
    }

    internal void InvalidateLineCache()
    {
        _viewLineCache.Clear();
    }

    internal void InvalidateLineCacheForContentChange(ModelContentChangedEvent e)
    {
        if (_viewLineCache.Count == 0) return;
        if (!e.IsFlush && !_editor.WordWrap && e.Changes.Count == 1)
        {
            var c = e.Changes[0];
            if (c.Range.StartLineNumber == c.Range.EndLineNumber
                && !c.Text.Contains('\n')
                && !c.Text.Contains('\r')
                && _editor.ViewModel is { } vm
                && vm.GetLineCount() == _editor.Model.GetLineCount())
            {
                _viewLineCache.Remove(c.Range.StartLineNumber);
                return;
            }
        }
        _viewLineCache.Clear();
    }

    internal void InvalidateLineCacheForTokenRanges(IReadOnlyList<ModelTokensChangedRange> ranges)
    {
        if (_viewLineCache.Count == 0 || ranges.Count == 0) return;
        if (!_editor.WordWrap && _editor.ViewModel is { } vm && vm.GetLineCount() == _editor.Model.GetLineCount())
        {
            for (var i = 0; i < ranges.Count; i++)
            {
                var r = ranges[i];
                for (var ln = r.FromLineNumber; ln <= r.ToLineNumber; ln++)
                {
                    _viewLineCache.Remove(ln);
                }
            }
            return;
        }
        _viewLineCache.Clear();
    }

    internal void ScheduleVisibleLinesStabilized()
    {
        _stabilizeTimer?.Dispose();
        _stabilizeTimer = null;
        if (_disposed || _editor.ViewModel is null) return;
        if (_root?.Clock is { } clock)
        {
            _stabilizeTimer = clock.Schedule(TimeSpan.FromMilliseconds(32), () =>
            {
                _stabilizeTimer = null;
                if (!_disposed && !_editor.Model.IsDisposed())
                {
                    _editor.ViewModel?.VisibleLinesStabilized();
                }
            });
        }
        else
        {
            _editor.ViewModel.VisibleLinesStabilized();
        }
    }

    public CodeEditor Editor => _editor;
    public CodeEditorPalette Palette => _palette;
    public CodeEditorTextMetrics Metrics => _metrics;
    public CodeEditorTextInputClient TextInputClient => _textInputClient;
    public double GutterWidth => _gutterWidth;
    public double ContentLeft => _gutterWidth;
    public double ContentWidth => _contentWidth;
    public double ViewportWidth => _viewportWidth;
    public double ViewportHeight => _viewportHeight;
    public double LineHeight => _metrics.LineHeight;
    public double CharWidth => _metrics.CharWidth;
    public IReadOnlyList<CodeEditorGhostText> GhostTexts => _ghostTexts;
    public IReadOnlyDictionary<string, CodeEditorViewZone> ViewZones => _viewZones;

    public event Action? ViewZonesVisualChanged;

    public void SetGhostTexts(IReadOnlyList<CodeEditorGhostText> items)
    {
        _ghostTexts.Clear();
        _ghostTexts.AddRange(items);
        InvalidateLayers(CodeEditorLayers.Text);
    }

    public string AddViewZone(CodeEditorViewZone zone)
    {
        if (_editor.ViewModel is not { } vm) return string.Empty;
        string id = string.Empty;
        vm.ChangeWhitespace(accessor =>
        {
            id = accessor.InsertWhitespace(zone.AfterLineNumber, zone.AfterColumn, zone.HeightInPx, 0);
            zone.Id = id;
            _viewZones[id] = zone;
        });
        InvalidateLayers(CodeEditorLayers.All);
        ViewZonesVisualChanged?.Invoke();
        return id;
    }

    public void RemoveViewZone(string id)
    {
        if (string.IsNullOrEmpty(id) || !_viewZones.Remove(id)) return;
        _editor.ViewModel?.ChangeWhitespace(accessor => accessor.RemoveWhitespace(id));
        InvalidateLayers(CodeEditorLayers.All);
        ViewZonesVisualChanged?.Invoke();
    }

    public void ClearViewZones()
    {
        if (_viewZones.Count == 0) return;
        var ids = _viewZones.Keys.ToArray();
        _viewZones.Clear();
        _editor.ViewModel?.ChangeWhitespace(accessor =>
        {
            foreach (var id in ids) accessor.RemoveWhitespace(id);
        });
        InvalidateLayers(CodeEditorLayers.All);
        ViewZonesVisualChanged?.Invoke();
    }

    /// <summary>
    /// Atomically removes <paramref name="removeIds"/> and inserts <paramref name="addZones"/> in a single
    /// <c>ViewModel.ChangeWhitespace</c> transaction and single repaint invalidation.
    /// </summary>
    public List<string> ReplaceViewZones(IReadOnlyList<string> removeIds, IReadOnlyList<CodeEditorViewZone> addZones)
    {
        var added = new List<string>(addZones.Count);
        if (_editor.ViewModel is not { } vm) return added;
        if (removeIds.Count == 0 && addZones.Count == 0) return added;

        vm.ChangeWhitespace(accessor =>
        {
            for (var i = 0; i < removeIds.Count; i++)
            {
                var id = removeIds[i];
                if (!string.IsNullOrEmpty(id) && _viewZones.Remove(id))
                {
                    accessor.RemoveWhitespace(id);
                }
            }
            for (var i = 0; i < addZones.Count; i++)
            {
                var zone = addZones[i];
                var id = accessor.InsertWhitespace(zone.AfterLineNumber, zone.AfterColumn, zone.HeightInPx, 0);
                zone.Id = id;
                _viewZones[id] = zone;
                added.Add(id);
            }
        });
        InvalidateLayers(CodeEditorLayers.All);
        ViewZonesVisualChanged?.Invoke();
        return added;
    }

    public void Attach(UIRoot? root, Element? viewportEl)
    {
        if (_root is not null) _root.LayoutCompleted -= OnLayoutCompleted;
        if (_editor.Document is not null)
        {
            _editor.MarkerService.MarkerChanged -= OnMarkersChanged;
            _editor.MarkerService.MarkerChanged += OnMarkersChanged;
        }
        _root = root;
        _viewportEl = viewportEl;
        if (_viewportEl is not null)
        {
            _viewportEl.CustomTextInputClient = _textInputClient;
        }
        if (_root is not null) _root.LayoutCompleted += OnLayoutCompleted;
        UpdateFont();
        SyncViewportSize();
        ResetBlinkTimer();
    }

    public void Detach()
    {
        if (_root is not null) _root.LayoutCompleted -= OnLayoutCompleted;
        ClearGutterColumnHover();
        ReleasePointerCapture();
        if (_viewportEl is not null) _viewportEl.CustomTextInputClient = null;
        _blinkTimer?.Dispose();
        _blinkTimer = null;
        _stabilizeTimer?.Dispose();
        _stabilizeTimer = null;
        _root = null;
        _viewportEl = null;
        _bgEl = _selEl = _textEl = _decoEl = _cursorEl = _gutterEl = _minimapEl = _overviewEl = _scrollEl = null;
    }

    public void BindLayerRefs(
        DrawingSurfaceElement? bg,
        DrawingSurfaceElement? sel,
        DrawingSurfaceElement? text,
        DrawingSurfaceElement? deco,
        DrawingSurfaceElement? cursor,
        DrawingSurfaceElement? gutter,
        DrawingSurfaceElement? minimap,
        DrawingSurfaceElement? overview,
        DrawingSurfaceElement? scroll)
    {
        _bgEl = bg;
        _selEl = sel;
        _textEl = text;
        _decoEl = deco;
        _cursorEl = cursor;
        _gutterEl = gutter;
        _minimapEl = minimap;
        _overviewEl = overview;
        _scrollEl = scroll;
    }

    public void UpdateTheme(ArcDesignTokens tokens)
    {
        _palette = CodeEditorPalette.FromTokens(tokens);
        RebuildTokenPalette();
        InvalidateLayers(CodeEditorLayers.All);
    }

    public void UpdateFont(TextEngine? explicitEngine = null)
    {
        var families = _editor.EffectiveFontFamilies;
        var size = _editor.FontSize;
        var targetEngine = explicitEngine ?? _root?.TextEngine;
        if (!_metrics.IsPlaceholder
            && Math.Abs(_metrics.FontSize - size) < 0.01
            && _metrics.FontFamilies.SequenceEqual(families)
            && (targetEngine is null || ReferenceEquals(_metrics.Engine, targetEngine)))
        {
            return;
        }
        if (targetEngine is null && _metrics.IsPlaceholder && _root is null)
        {
            // Defer font resolution until Attach() provides UIRoot.TextEngine (avoids duplicate SystemFonts scan)
            if (Math.Abs(_metrics.FontSize - size) >= 0.01 || !_metrics.FontFamilies.SequenceEqual(families))
            {
                _metrics = CodeEditorTextMetrics.CreatePlaceholder(families, size);
                _textCache.Dispose();
                _textCache = new CodeEditorTextCache(_metrics);
                _textCache.SetPalette(_tokenPalette);
                _viewLineCache.Clear();
            }
            return;
        }
        _metrics = CodeEditorTextMetrics.GetOrCreate(families, size, 1.35, targetEngine);
        _textCache.Dispose();
        _textCache = new CodeEditorTextCache(_metrics);
        _viewLineCache.Clear();
        _lineNumberGlyphCache.Clear();
        RebuildTokenPalette();
        UpdateConfiguration();
        InvalidateLayers(CodeEditorLayers.All);
    }

    public void RebuildTokenPalette()
    {
        var themeService = _editor.LanguageServices.ThemeService;
        var colorMap = themeService.GetColorMap();
        var list = new List<Color>(colorMap.Length + 10);
        for (var i = 0; i < colorMap.Length; i++)
        {
            list.Add(i <= 1 ? _palette.Foreground : CodeEditorPalette.FromRgba(colorMap[i]));
        }

        _bracketColorBase = list.Count;
        _bracketColorCount = 0;
        if (themeService.GetColorTheme() is StandaloneTheme theme)
        {
            foreach (var id in EditorColorRegistry.BracketHighlightingForegrounds)
            {
                if (theme.GetColorOrDefault(id) is { A: > 0 } c)
                {
                    list.Add(CodeEditorPalette.FromRgba(c));
                    _bracketColorCount++;
                }
            }
            var unexpected = theme.GetColorOrDefault(EditorColorRegistry.EditorBracketHighlightingUnexpectedBracketForeground);
            list.Add(unexpected is { } u ? CodeEditorPalette.FromRgba(u) : _palette.Error);
        }
        else
        {
            _bracketColorBase = -1;
        }

        _tokenPalette = [.. list];
        _textCache.SetPalette(_tokenPalette, _palette.Foreground);
        _viewLineCache.Clear();
    }

    internal Color ResolveTokenColor(int colorId) => _textCache.ResolveColor(colorId, _palette.Foreground);

    public void InvalidateKeybindings() => _keybindingResolver = null;

    public void InvalidateLayers(CodeEditorLayers layers)
    {
        if ((layers & CodeEditorLayers.Background) != 0) _bgEl?.InvalidatePaint();
        if ((layers & CodeEditorLayers.Selection) != 0) _selEl?.InvalidatePaint();
        if ((layers & CodeEditorLayers.Text) != 0) _textEl?.InvalidatePaint();
        if ((layers & CodeEditorLayers.Decorations) != 0) _decoEl?.InvalidatePaint();
        if ((layers & CodeEditorLayers.Cursors) != 0) _cursorEl?.InvalidatePaint();
        if ((layers & CodeEditorLayers.Gutter) != 0) _gutterEl?.InvalidatePaint();
        if ((layers & CodeEditorLayers.Minimap) != 0) _minimapEl?.InvalidatePaint();
        if ((layers & CodeEditorLayers.OverviewRuler) != 0) _overviewEl?.InvalidatePaint();
        if ((layers & CodeEditorLayers.ScrollBars) != 0) _scrollEl?.InvalidatePaint();
    }

    public void UpdateConfiguration()
    {
        if (_editor.Model.IsDisposed()) return;
        ComputeLayoutMetrics();
        var fontInfo = new FontInfo(
            pixelRatio: 1,
            fontFamily: string.Join(", ", _metrics.FontFamilies),
            fontWeight: "normal",
            fontSize: _metrics.FontSize,
            fontFeatureSettings: "",
            fontVariationSettings: BareFontInfo.FontVariationOff,
            lineHeight: _metrics.LineHeight,
            letterSpacing: 0,
            isMonospace: true,
            typicalHalfwidthCharacterWidth: _metrics.CharWidth,
            typicalFullwidthCharacterWidth: _metrics.FullwidthCharWidth,
            canUseHalfwidthRightwardsArrow: true,
            spaceWidth: _metrics.CharWidth,
            middotWidth: _metrics.CharWidth,
            wsmiddotWidth: _metrics.CharWidth,
            maxDigitWidth: _metrics.CharWidth,
            isTrusted: true);

        var wrapCols = _editor.WordWrap
            ? Math.Max(10, (int)Math.Floor(_contentWidth / Math.Max(4, _metrics.CharWidth)))
            : -1;

        var layoutOpts = new ViewLayoutOptions
        {
            LayoutInfo = new ViewLayoutOptions.LayoutInfoOptions(_contentWidth, _viewportHeight, ScrollBarSizePx),
            LineHeight = _metrics.LineHeight,
            Padding = new ViewLayoutOptions.PaddingOptions(4, 12),
            ScrollBeyondLastLine = true,
            ScrollBeyondLastColumn = 4,
            SmoothScrolling = _editor.SmoothScrolling,
            Scrollbar = new ViewLayoutOptions.ScrollbarOptions(ScrollbarVisibility.Auto, ScrollBarSizePx, false),
            WrappingInfo = new ViewLayoutOptions.WrappingInfoOptions(_editor.WordWrap),
            FontInfo = new ViewLayoutOptions.FontInfoOptions(_metrics.CharWidth),
            Minimap = new ViewLayoutOptions.MinimapOptions(_editor.ShowMinimap, "right"),
        };

        var cursorOpts = EditorOptions.Default with
        {
            ReadOnly = _editor.IsEffectiveReadOnly,
            LineHeight = _metrics.LineHeight,
            TypicalHalfwidthCharacterWidth = _metrics.CharWidth,
            LayoutHeight = _viewportHeight,
            AutoClosingBrackets = EditorAutoClosingStrategy.LanguageDefined,
            AutoClosingQuotes = EditorAutoClosingStrategy.LanguageDefined,
            AutoSurround = EditorAutoSurroundStrategy.LanguageDefined,
            AutoIndent = EditorAutoIndentStrategy.Full,
        };

        var vmOpts = new ViewModelOptions
        {
            FontInfo = fontInfo,
            Cursor = cursorOpts,
            Layout = layoutOpts,
            WrappingColumn = wrapCols,
            StickyScroll = new StickyScrollOptions(_editor.StickyScroll, _editor.StickyScrollMaxLineCount),
        };

        _editor.ApplyViewModelOptions(vmOpts);
        if (_editor.WordWrap) _viewLineCache.Clear();
        UpdateMaxLineWidth(reset: true);
        InvalidateLayers(CodeEditorLayers.All);
    }

    internal bool SyncGutterWidthIfNeeded()
    {
        if (_editor.Model.IsDisposed() || !_editor.ShowLineNumbers) return false;
        var digits = Math.Max(2, CountDigits(Math.Max(1, _editor.Model.GetLineCount())));
        if (digits == _lastGutterDigits) return false;
        UpdateConfiguration();
        return true;
    }

    private static int CountDigits(int value) =>
        value < 10 ? 1 :
        value < 100 ? 2 :
        value < 1_000 ? 3 :
        value < 10_000 ? 4 :
        value < 100_000 ? 5 :
        value < 1_000_000 ? 6 :
        value < 10_000_000 ? 7 :
        value < 100_000_000 ? 8 :
        value < 1_000_000_000 ? 9 : 10;

    private void ComputeLayoutMetrics()
    {
        if (_editor.Model.IsDisposed()) return;
        var lineCount = Math.Max(1, _editor.Model.GetLineCount());
        var digits = Math.Max(2, CountDigits(lineCount));
        _lastGutterDigits = digits;
        double beforeCols = 0, afterCols = 0;
        foreach (var col in _editor.Gutter.Columns)
        {
            if (col.IsBeforeLineNumbers) beforeCols += col.EffectiveWidth;
            else afterCols += col.EffectiveWidth;
        }

        _gutterWidth = _editor.ShowLineNumbers
            ? Math.Ceiling(GutterLeadingPadding + beforeCols + digits * _metrics.CharWidth + afterCols + GutterPaddingRight)
            : Math.Ceiling(GutterLeadingPadding + beforeCols + afterCols);

        _overviewWidth = OverviewRulerWidthPx;
        _minimapWidth = _editor.ShowMinimap && _viewportWidth > 320 ? MinimapWidthPx : 0;
        _contentWidth = Math.Max(80, _viewportWidth - _gutterWidth - _minimapWidth - _overviewWidth);
    }

    private void OnLayoutCompleted(UIRoot _) => SyncViewportSize();

    public void SyncViewportSize()
    {
        if (_viewportEl is not { BoundingRect: { Width: > 0, Height: > 0 } rect }) return;
        if (Math.Abs(rect.Width - _viewportWidth) < 0.5 && Math.Abs(rect.Height - _viewportHeight) < 0.5) return;
        _viewportWidth = rect.Width;
        _viewportHeight = rect.Height;
        UpdateConfiguration();
        _editor.RaiseLayoutChange(new Size((float)_viewportWidth, (float)_viewportHeight));
    }

    private static EditorTextRange VisibleRangeOf(EditorViewModel vm, IPartialViewLinesViewportData vp)
    {
        var start = Math.Max(1, vp.StartLineNumber);
        var end = Math.Clamp(vp.EndLineNumber, start, Math.Max(1, vm.GetLineCount()));
        return new EditorTextRange(start, 1, end, vm.GetLineMaxColumn(end));
    }

    internal void UpdateMaxLineWidth(bool reset = false)
    {
        if (_editor.ViewModel is not { } vm) return;
        var vp = vm.ViewLayout.GetLinesViewportData();
        var visibleRange = VisibleRangeOf(vm, vp);
        double maxW = reset ? 0 : _maxObservedLineWidth;
        for (var line = vp.StartLineNumber; line <= vp.EndLineNumber; line++)
        {
            var w = GetShapedLine(line, visibleRange).Width;
            if (w > maxW) maxW = w;
        }
        _maxObservedLineWidth = maxW;
        if (reset || Math.Abs(maxW - _lastAppliedMaxLineWidth) > 0.5)
        {
            _lastAppliedMaxLineWidth = maxW;
            vm.ViewLayout.SetMaxLineWidth(maxW);
        }
    }

    // ---- Coordinate Helpers ----

    public double GetY(int viewLineNumber)
    {
        if (_editor.ViewModel is not { } vm) return 0;
        return vm.ViewLayout.GetVerticalOffsetForLineNumber(viewLineNumber) - vm.ViewLayout.GetCurrentScrollTop();
    }

    public double GetX(int viewLineNumber, int viewColumn)
    {
        if (_editor.ViewModel is not { } vm) return _gutterWidth;
        var vp = vm.ViewLayout.GetLinesViewportData();
        var shaped = GetShapedLine(viewLineNumber, VisibleRangeOf(vm, vp));
        return _gutterWidth + shaped.GetX(viewColumn) - vm.ViewLayout.GetCurrentScrollLeft();
    }

    public Rect GetImeCaretRect(string preedit, int preeditCaret)
    {
        if (_editor.ViewModel is not { } vm) return default;
        var pos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(vm.GetPosition());
        var x = GetX(pos.LineNumber, pos.Column) + Math.Max(0, preeditCaret) * _metrics.CharWidth;
        var y = GetY(pos.LineNumber);
        var hostRect = _viewportEl?.GetBoundingClientRect() ?? default;
        return new Rect((float)(hostRect.X + x), (float)(hostRect.Y + y), 2f, (float)_metrics.LineHeight);
    }

    public void NotifyImeStateChanged()
    {
        _viewportEl?.NotifyTextInputStateChanged();
    }

    internal CodeEditorShapedLine GetShapedLine(int viewLineNumber, EditorTextRange visibleRange)
    {
        if (_viewLineCache.TryGetValue(viewLineNumber, out var cached))
        {
            return cached;
        }
        var vm = _editor.ViewModel!;
        // Reveal and IME can query a line before the viewport has scrolled to it.
        var data = viewLineNumber >= visibleRange.StartLineNumber && viewLineNumber <= visibleRange.EndLineNumber
            ? vm.GetViewportViewLineRenderingData(visibleRange, viewLineNumber)
            : vm.GetViewLineRenderingData(viewLineNumber);
        var colors = ComputeLineColors(viewLineNumber, data);
        var shaped = data.Source.IsSegmented
            ? new CodeEditorShapedLine(_textCache, data.Source, data.TabSize, colors)
            : _textCache.GetLine(data.Content, data.TabSize, colors);
        if (_viewLineCache.Count > 256) _viewLineCache.Clear();
        _viewLineCache[viewLineNumber] = shaped;
        return shaped;
    }

    private CodeEditorLineColors? ComputeLineColors(int viewLineNumber, ViewLineRenderingData data)
    {
        _overrideScratch.Clear();
        var maxCol = data.MaxColumn;

        // Colorized brackets + inline decoration foreground/style/opacity overrides
        for (var i = 0; i < data.InlineDecorations.Count; i++)
        {
            var dec = data.InlineDecorations[i];
            var cls = dec.InlineClassName;
            if (string.IsNullOrEmpty(cls)) continue;

            var range = dec.Range;
            var startCol = range.StartLineNumber < viewLineNumber ? 1 : range.StartColumn;
            var endCol = range.EndLineNumber > viewLineNumber ? maxCol : range.EndColumn;
            if (endCol <= startCol) continue;

            if (_bracketColorBase >= 0 && cls == ColorProvider.UnexpectedClosingBracketClassName)
            {
                _overrideScratch.Add(new ColorOverride(startCol - 1, endCol - 1, _bracketColorBase + _bracketColorCount));
                continue;
            }
            if (_bracketColorBase >= 0 && _bracketColorCount > 0
                && cls.StartsWith(ColorProvider.LevelClassNamePrefix, StringComparison.Ordinal)
                && int.TryParse(cls.AsSpan(ColorProvider.LevelClassNamePrefix.Length), out var lvl))
            {
                _overrideScratch.Add(new ColorOverride(startCol - 1, endCol - 1, _bracketColorBase + (lvl % _bracketColorCount)));
                continue;
            }

            foreach (var style in _editor.DecorationStyles.GetAll(cls))
            {
                if (style.FontStyle != AwA.Arc.Editor.Tokens.FontStyle.None)
                {
                    _overrideScratch.Add(new ColorOverride(startCol - 1, endCol - 1, -1, style.FontStyle));
                }
            }
        }

        if (_overrideScratch.Count > 1)
        {
            _overrideScratch.Sort(static (a, b) => a.Start.CompareTo(b.Start));
        }

        return CodeEditorLineColors.From(data.Tokens, _overrideScratch.Count > 0 ? _overrideScratch : null);
    }

    private void DrawUnicodeWarnings(DrawingContext dc, EditorViewModel vm, CodeEditorShapedLine shaped,
        int line, double scrollLeft, double y, double height, CodeEditorDecorationStyle style, Color warning)
    {
        var (start, end) = shaped.VisibleOffsets(scrollLeft, scrollLeft + _contentWidth);
        if (start >= end) return;

        // Scan model text, not injected hints or the indentation of a wrapped view line.
        var converter = vm.CoordinatesConverter;
        var from = converter.ConvertViewPositionToModelPosition(new TextPosition(line, start + 1));
        var to = converter.ConvertViewPositionToModelPosition(new TextPosition(line, end + 1));
        var source = _editor.Model.GetLineSource(from.LineNumber);
        int limit = Math.Min(source.Length, to.Column - 1);
        var stroke = new Stroke((float)Math.Max(1, style.BorderThickness));
        for (int offset = from.Column - 1; offset < limit;)
        {
            int index = UnicodeHighlighterController.NextWarning(source, offset, limit);
            if (index < 0) break;
            offset = index + 1;
            var range = converter.ConvertModelRangeToViewRange(
                new EditorTextRange(from.LineNumber, index + 1, from.LineNumber, index + 2));
            if (range.StartLineNumber != line) continue;
            double x = shaped.GetX(range.StartColumn);
            double width = shaped.GetX(range.EndLineNumber == line ? range.EndColumn : vm.GetLineMaxColumn(line)) - x;
            if (width <= 0) width = style.CollapsedWidth;
            if (x + width < scrollLeft || x > scrollLeft + _contentWidth) continue;
            dc.StrokeRect(new Rect((float)(_gutterWidth + x - scrollLeft), (float)y, (float)width, (float)height), warning, stroke);
        }
    }

    // ---- 5 Independent Layer Render Callbacks ----

    public void RenderBackground(DrawingSurfacePaintContext paint)
    {
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;
        dc.FillRect(new Rect(0, 0, size.Width, size.Height), _palette.Background);
        if (_editor.ViewModel is not { } vm) return;

        var vp = vm.ViewLayout.GetLinesViewportData();
        var visibleRange = VisibleRangeOf(vm, vp);
        var scrollTop = vm.ViewLayout.GetCurrentScrollTop();
        var scrollLeft = vm.ViewLayout.GetCurrentScrollLeft();
        var primaryViewLine = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(vm.GetPosition()).LineNumber;

        dc.Save();
        dc.ClipRect(new Rect((float)_gutterWidth, 0, (float)_contentWidth, size.Height));
        try
        {
            // 1. Current line highlight
            if (primaryViewLine >= vp.StartLineNumber && primaryViewLine <= vp.EndLineNumber)
            {
                var y = vm.ViewLayout.GetVerticalOffsetForLineNumber(primaryViewLine) - scrollTop;
                var h = vm.ViewLayout.GetLineHeightForLineNumber(primaryViewLine);
                dc.FillRect(new Rect((float)_gutterWidth, (float)y, (float)_contentWidth, (float)h), _palette.CurrentLineBackground);
            }

            // 1b. Per-view debug execution frame highlight (top & secondary stack frames)
            _editor.RenderDebugFrameHighlight(dc, vm, vp, scrollTop, _gutterWidth, _contentWidth);

            // 2. Whole-line & range background decorations (find, word highlight, bracket match, diff lines, fold bg)
            var decorations = vm.GetDecorationsInViewport(visibleRange);
            for (var i = 0; i < decorations.Count; i++)
            {
                var d = decorations[i];
                var opts = d.Options;
                var styles = _editor.DecorationStyles.GetAll(opts.ClassName);
                if (styles.Count == 0 && !string.IsNullOrEmpty(opts.InlineClassName))
                {
                    styles = _editor.DecorationStyles.GetAll(opts.InlineClassName);
                }
                if (styles.Count == 0) continue;

                var r = d.Range;
                var firstLine = Math.Max(vp.StartLineNumber, r.StartLineNumber);
                var lastLine = Math.Min(vp.EndLineNumber, r.EndLineNumber);

                for (var sIdx = 0; sIdx < styles.Count; sIdx++)
                {
                    var st = styles[sIdx];
                    var bg = st.Background.Resolve(_palette) ?? st.InlineBackground.Resolve(_palette);
                    var border = st.Border.Resolve(_palette);
                    if (bg is null && border is null) continue;

                    for (var line = firstLine; line <= lastLine; line++)
                    {
                        var y = vm.ViewLayout.GetVerticalOffsetForLineNumber(line) - scrollTop;
                        var h = vm.ViewLayout.GetLineHeightForLineNumber(line);
                        if (opts.ClassName == UnicodeHighlighterController.SegmentedClass && border is { } warning)
                        {
                            DrawUnicodeWarnings(dc, vm, GetShapedLine(line, visibleRange), line, scrollLeft, y, h, st, warning);
                            continue;
                        }
                        Rect rect;
                        if (opts.IsWholeLine)
                        {
                            rect = new Rect((float)_gutterWidth, (float)y, (float)_contentWidth, (float)h);
                        }
                        else
                        {
                            var shaped = GetShapedLine(line, visibleRange);
                            var sCol = line == r.StartLineNumber ? r.StartColumn : 1;
                            var eCol = line == r.EndLineNumber ? r.EndColumn : vm.GetLineMaxColumn(line);
                            var x1 = _gutterWidth + shaped.GetX(sCol) - scrollLeft;
                            var x2 = _gutterWidth + shaped.GetX(eCol) - scrollLeft;
                            if (x2 <= x1 && st.CollapsedWidth > 0) x2 = x1 + st.CollapsedWidth;
                            if (x2 <= x1) continue;
                            rect = new Rect((float)x1, (float)y, (float)(x2 - x1), (float)h);
                        }

                        if (bg is { } fill)
                        {
                            if (st.InlineCornerRadius > 0)
                                dc.FillRoundRect(new RoundRect(rect, (float)st.InlineCornerRadius), fill);
                            else
                                dc.FillRect(rect, fill);
                        }
                        if (border is { } stroke)
                        {
                            dc.StrokeRect(rect, stroke, new Stroke((float)Math.Max(1, st.BorderThickness)));
                        }
                    }
                }
            }

            // 3. Indent guides (cached per modelVersion + viewport range so selection/cursor movement never rescans the model)
            if (_editor.ShowIndentGuides)
            {
                var modelVersion = _editor.Model.GetVersionId();
                var tabSize = _editor.Model.GetOptions().TabSize;
                var indentStep = tabSize * _metrics.CharWidth;
                if (_indentGuidesCache is null || _indentGuideCacheVersion != modelVersion
                    || _indentGuideCacheStart != vp.StartLineNumber || _indentGuideCacheEnd != vp.EndLineNumber)
                {
                    _indentGuidesCache = vm.GetLinesIndentGuides(vp.StartLineNumber, vp.EndLineNumber);
                    _indentGuideCacheVersion = modelVersion;
                    _indentGuideCacheStart = vp.StartLineNumber;
                    _indentGuideCacheEnd = vp.EndLineNumber;
                }
                if (_activeGuideCacheVersion != modelVersion || _activeGuideCacheStart != vp.StartLineNumber
                    || _activeGuideCacheEnd != vp.EndLineNumber || _activeGuideCacheLine != primaryViewLine)
                {
                    _activeGuideCache = vm.GetActiveIndentGuide(primaryViewLine, vp.StartLineNumber, vp.EndLineNumber);
                    _activeGuideCacheVersion = modelVersion;
                    _activeGuideCacheStart = vp.StartLineNumber;
                    _activeGuideCacheEnd = vp.EndLineNumber;
                    _activeGuideCacheLine = primaryViewLine;
                }
                var guides = _indentGuidesCache;
                var active = _activeGuideCache;
                for (var line = vp.StartLineNumber; line <= vp.EndLineNumber; line++)
                {
                    var idx = line - vp.StartLineNumber;
                    if (idx < 0 || idx >= guides.Count) continue;
                    var level = guides[idx];
                    if (level <= 0) continue;
                    var y = vm.ViewLayout.GetVerticalOffsetForLineNumber(line) - scrollTop;
                    var h = vm.ViewLayout.GetLineHeightForLineNumber(line);
                    for (var g = 1; g <= level; g++)
                    {
                        var x = _gutterWidth + (g - 1) * indentStep - scrollLeft + 0.5;
                        if (x < _gutterWidth || x > _gutterWidth + _contentWidth) continue;
                        var isActive = active.Indent == g && line >= active.StartLineNumber && line <= active.EndLineNumber;
                        dc.FillRect(new Rect((float)x, (float)y, 1f, (float)h), isActive ? _palette.ActiveIndentGuide : _palette.IndentGuide);
                    }
                }
            }

            // 4. Custom ViewZone backgrounds/draw callbacks
            if (_viewZones.Count > 0)
            {
                foreach (var ws in vm.ViewLayout.GetWhitespaceViewportData())
                {
                    if (_viewZones.TryGetValue(ws.Id, out var zone) && zone.Draw is not null)
                    {
                        var y = ws.VerticalOffset - scrollTop;
                        var rect = new Rect((float)_gutterWidth, (float)y, (float)_contentWidth, (float)ws.Height);
                        zone.Draw(dc, rect, _palette);
                    }
                }
            }
        }
        finally
        {
            dc.Restore();
        }
    }

    public void RenderSelection(DrawingSurfacePaintContext paint)
    {
        if (_editor.ViewModel is not { } vm) return;
        var selections = vm.GetSelections();
        var hasSelection = false;
        for (var i = 0; i < selections.Count; i++)
        {
            if (!selections[i].IsEmpty) { hasSelection = true; break; }
        }
        if (!hasSelection) return;

        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;
        var vp = vm.ViewLayout.GetLinesViewportData();
        var visibleRange = VisibleRangeOf(vm, vp);
        var scrollTop = vm.ViewLayout.GetCurrentScrollTop();
        var scrollLeft = vm.ViewLayout.GetCurrentScrollLeft();
        var selColor = _focused ? _palette.SelectionBackground : _palette.InactiveSelectionBackground;

        dc.Save();
        dc.ClipRect(new Rect((float)_gutterWidth, 0, (float)_contentWidth, size.Height));
        try
        {
            for (var s = 0; s < selections.Count; s++)
            {
                var sel = selections[s];
                if (sel.IsEmpty) continue;
                var viewRange = vm.CoordinatesConverter.ConvertModelRangeToViewRange(sel.Range);
                var firstLine = Math.Max(vp.StartLineNumber, viewRange.StartLineNumber);
                var lastLine = Math.Min(vp.EndLineNumber, viewRange.EndLineNumber);
                for (var line = firstLine; line <= lastLine; line++)
                {
                    var shaped = GetShapedLine(line, visibleRange);
                    var sCol = line == viewRange.StartLineNumber ? viewRange.StartColumn : 1;
                    var eCol = line == viewRange.EndLineNumber ? viewRange.EndColumn : vm.GetLineMaxColumn(line);
                    var x1 = _gutterWidth + shaped.GetX(sCol) - scrollLeft;
                    var x2 = _gutterWidth + shaped.GetX(eCol) - scrollLeft;
                    if (line < viewRange.EndLineNumber) x2 += _metrics.CharWidth * 0.7;
                    if (x2 <= x1) continue;
                    var y = vm.ViewLayout.GetVerticalOffsetForLineNumber(line) - scrollTop;
                    var h = vm.ViewLayout.GetLineHeightForLineNumber(line);
                    dc.FillRoundRect(new RoundRect(new Rect((float)x1, (float)y, (float)(x2 - x1), (float)h), 2f), selColor);
                }
            }
        }
        finally
        {
            dc.Restore();
        }
    }

    public void RenderText(DrawingSurfacePaintContext paint)
    {
        if (_metrics.IsPlaceholder)
        {
            UpdateFont(paint.TextEngine);
        }
        if (_editor.ViewModel is not { } vm) return;
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;

        var vp = vm.ViewLayout.GetLinesViewportData();
        var visibleRange = VisibleRangeOf(vm, vp);
        var scrollTop = vm.ViewLayout.GetCurrentScrollTop();
        var scrollLeft = vm.ViewLayout.GetCurrentScrollLeft();
        var visibleRight = scrollLeft + _contentWidth;

        // Tell model which lines are visible so background tokenization prioritizes them
        vm.SetViewport(vp.StartLineNumber, vp.EndLineNumber, (vp.StartLineNumber + vp.EndLineNumber) / 2);

        dc.Save();
        dc.ClipRect(new Rect((float)_gutterWidth, 0, (float)_contentWidth, size.Height));
        try
        {
            for (var line = vp.StartLineNumber; line <= vp.EndLineNumber; line++)
            {
                var shaped = GetShapedLine(line, visibleRange);
                var y = vm.ViewLayout.GetVerticalOffsetForLineNumber(line) - scrollTop;
                shaped.Draw(dc, _palette.Foreground, _gutterWidth - scrollLeft, y, scrollLeft, visibleRight);
            }

            // Inline ghost text (for InlineCompletions)
            if (_ghostTexts.Count > 0)
            {
                for (var i = 0; i < _ghostTexts.Count; i++)
                {
                    var gt = _ghostTexts[i];
                    var vPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(gt.Position);
                    if (vPos.LineNumber < vp.StartLineNumber || vPos.LineNumber > vp.EndLineNumber) continue;
                    var x = GetX(vPos.LineNumber, vPos.Column);
                    var y = GetY(vPos.LineNumber);
                    var firstLine = gt.Text.Split('\n')[0];
                    DrawSimpleMonoText(dc, firstLine, x, y, _palette.Muted, italic: true);
                }
            }

            // After-content decoration pills (e.g., folding "..." placeholder & inlay hints)
            var decorations = vm.GetDecorationsInViewport(visibleRange);
            for (var i = 0; i < decorations.Count; i++)
            {
                var d = decorations[i];
                if (string.IsNullOrEmpty(d.Options.AfterContentClassName)) continue;
                var afterStyles = _editor.DecorationStyles.GetAll(d.Options.AfterContentClassName);
                for (var s = 0; s < afterStyles.Count; s++)
                {
                    var st = afterStyles[s];
                    if (string.IsNullOrEmpty(st.ContentText)) continue;
                    var line = d.Range.EndLineNumber;
                    if (line < vp.StartLineNumber || line > vp.EndLineNumber) continue;
                    var x = GetX(line, d.Range.EndColumn) + st.ContentMarginEm * _metrics.FontSize;
                    var y = GetY(line);
                    var textW = st.ContentText.Length * _metrics.CharWidth + 8;
                    if (st.Background.Resolve(_palette) is { } pillBg)
                    {
                        dc.FillRoundRect(new RoundRect(new Rect((float)x - 3, (float)y + 2, (float)textW, (float)_metrics.LineHeight - 4), 3f), pillBg);
                    }
                    DrawSimpleMonoText(dc, st.ContentText, x, y, st.Foreground.Resolve(_palette) ?? _palette.InlayHintForeground);
                }
            }
        }
        finally
        {
            dc.Restore();
        }
    }

    public void RenderDecorations(DrawingSurfacePaintContext paint)
    {
        if (_editor.ViewModel is not { } vm) return;
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;

        var vp = vm.ViewLayout.GetLinesViewportData();
        var visibleRange = VisibleRangeOf(vm, vp);
        var scrollTop = vm.ViewLayout.GetCurrentScrollTop();
        var scrollLeft = vm.ViewLayout.GetCurrentScrollLeft();
        var decorations = vm.GetDecorationsInViewport(visibleRange);
        if (decorations.Count == 0) return;

        dc.Save();
        dc.ClipRect(new Rect((float)_gutterWidth, 0, (float)_contentWidth, size.Height));
        try
        {
            for (var i = 0; i < decorations.Count; i++)
            {
                var d = decorations[i];
                var styles = _editor.DecorationStyles.GetAll(d.Options.ClassName);
                if (styles.Count == 0) styles = _editor.DecorationStyles.GetAll(d.Options.InlineClassName);
                if (styles.Count == 0) continue;

                var r = d.Range;
                var firstLine = Math.Max(vp.StartLineNumber, r.StartLineNumber);
                var lastLine = Math.Min(vp.EndLineNumber, r.EndLineNumber);

                for (var sIdx = 0; sIdx < styles.Count; sIdx++)
                {
                    var st = styles[sIdx];

                    // Color decorator swatch square
                    if (st.InlineBoxSize > 0 && st.Background.Resolve(_palette) is { } swatchColor)
                    {
                        var y = vm.ViewLayout.GetVerticalOffsetForLineNumber(firstLine) - scrollTop;
                        var h = vm.ViewLayout.GetLineHeightForLineNumber(firstLine);
                        var box = (float)(h * st.InlineBoxSize);
                        var x = (float)GetX(firstLine, r.StartColumn) - box - 3f;
                        var rect = new Rect(MathF.Max((float)_gutterWidth, x), (float)(y + (h - box) * 0.5), box, box);
                        dc.FillRect(rect, swatchColor);
                        dc.StrokeRect(rect, st.Border.Resolve(_palette) ?? _palette.ColorDecoratorBorder, new Stroke(1f));
                    }

                    if (st.Underline == DecorationUnderlineKind.None) continue;
                    var color = st.UnderlineBrush.Resolve(_palette) ?? _palette.Error;

                    for (var line = firstLine; line <= lastLine; line++)
                    {
                        var shaped = GetShapedLine(line, visibleRange);
                        var sCol = line == r.StartLineNumber ? r.StartColumn : 1;
                        var eCol = line == r.EndLineNumber ? r.EndColumn : vm.GetLineMaxColumn(line);
                        var x1 = (float)(_gutterWidth + shaped.GetX(sCol) - scrollLeft);
                        var x2 = (float)(_gutterWidth + shaped.GetX(eCol) - scrollLeft);
                        if (x2 <= x1 + 2) x2 = x1 + (float)_metrics.CharWidth;
                        var y = (float)(vm.ViewLayout.GetVerticalOffsetForLineNumber(line) - scrollTop + _metrics.LineHeight - 2.5);

                        switch (st.Underline)
                        {
                            case DecorationUnderlineKind.Squiggly:
                                DrawSquiggly(dc, x1, x2, y, color);
                                break;
                            case DecorationUnderlineKind.Dotted:
                                for (var dx = x1; dx < MathF.Min(x2, x1 + 14f); dx += 4f)
                                {
                                    dc.FillRect(new Rect(dx, y - 1f, 2f, 2f), color);
                                }
                                break;
                            case DecorationUnderlineKind.Dashed:
                                for (var dx = x1; dx < x2; dx += 6f)
                                {
                                    dc.FillRect(new Rect(dx, y, MathF.Min(3.5f, x2 - dx), 1f), color);
                                }
                                break;
                            default:
                                dc.FillRect(new Rect(x1, y, x2 - x1, 1f), color);
                                break;
                        }
                    }
                }
            }
        }
        finally
        {
            dc.Restore();
        }
    }

    public void RenderCursors(DrawingSurfacePaintContext paint)
    {
        if (_editor.ViewModel is not { } vm) return;
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;

        var vp = vm.ViewLayout.GetLinesViewportData();
        var selections = vm.GetSelections();

        dc.Save();
        dc.ClipRect(new Rect((float)_gutterWidth, 0, (float)_contentWidth, size.Height));
        try
        {
            // Active IME Preedit box at primary cursor
            if (_textInputClient.IsComposing && selections.Count > 0)
            {
                var pPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(selections[0].Position);
                if (pPos.LineNumber >= vp.StartLineNumber && pPos.LineNumber <= vp.EndLineNumber)
                {
                    var px = GetX(pPos.LineNumber, pPos.Column);
                    var py = GetY(pPos.LineNumber);
                    var pre = _textInputClient.PreeditText;
                    var preW = Math.Max(pre.Length * _metrics.CharWidth * 1.4, _metrics.CharWidth * 2);
                    var bgRect = new Rect((float)px, (float)py, (float)preW, (float)_metrics.LineHeight);
                    dc.FillRect(bgRect, _palette.Background);
                    DrawSimpleMonoText(dc, pre, px, py, _palette.Foreground);
                    dc.FillRect(new Rect((float)px, (float)(py + _metrics.LineHeight - 2), (float)preW, 1.5f), _palette.CursorColor);
                }
            }

            if (!_focused || !_cursorBlinkOn) return;

            for (var i = 0; i < selections.Count; i++)
            {
                var viewPos = vm.CoordinatesConverter.ConvertModelPositionToViewPosition(selections[i].Position);
                if (viewPos.LineNumber < vp.StartLineNumber || viewPos.LineNumber > vp.EndLineNumber) continue;
                var x = GetX(viewPos.LineNumber, viewPos.Column);
                var y = GetY(viewPos.LineNumber);
                var h = vm.ViewLayout.GetLineHeightForLineNumber(viewPos.LineNumber);
                dc.FillRect(new Rect((float)x, (float)y + 1f, 2f, (float)h - 2f), _palette.CursorColor);
            }
        }
        finally
        {
            dc.Restore();
        }
    }

    public void RenderGutter(DrawingSurfacePaintContext paint)
    {
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;
        dc.FillRect(new Rect(0, 0, (float)_gutterWidth, size.Height), _palette.GutterBackground);
        dc.FillRect(new Rect((float)_gutterWidth - 1f, 0, 1f, size.Height), _palette.GutterBorder);

        if (_editor.ViewModel is not { } vm) return;

        var vp = vm.ViewLayout.GetLinesViewportData();
        var scrollTop = vm.ViewLayout.GetCurrentScrollTop();
        var primaryModelLine = vm.GetPosition().LineNumber;

        double beforeWidth = 0;
        double afterWidth = 0;
        foreach (var col in _editor.Gutter.Columns)
        {
            if (col.IsBeforeLineNumbers) beforeWidth += col.EffectiveWidth;
            else afterWidth += col.EffectiveWidth;
        }
        var lineNumRight = _gutterWidth - GutterPaddingRight - afterWidth;
        var lastModelLine = vp.StartLineNumber > 1
            ? vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(vp.StartLineNumber - 1, 1)).LineNumber
            : -1;

        for (var line = vp.StartLineNumber; line <= vp.EndLineNumber; line++)
        {
            var modelPos = vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(line, 1));
            var isFirst = modelPos.LineNumber != lastModelLine;
            lastModelLine = modelPos.LineNumber;

            var y = vm.ViewLayout.GetVerticalOffsetForLineNumber(line) - scrollTop;
            var h = vm.ViewLayout.GetLineHeightForLineNumber(line);
            var hasCursor = modelPos.LineNumber == primaryModelLine;

            // Line number (cached GlyphRun fast path — zero allocations per frame)
            if (_editor.ShowLineNumbers && isFirst)
            {
                var lineNum = modelPos.LineNumber;
                var digits = CountDigits(lineNum);
                var numW = digits * _metrics.CharWidth;
                var numColor = hasCursor ? _palette.ActiveLineNumber : _palette.LineNumber;
                DrawLineNumber(dc, lineNum, lineNumRight - numW, y, numColor);
            }

            // Custom gutter columns (glyph margin, lines decorations, folding chevrons, diff bars)
            var beforeX = GutterLeadingPadding;
            var afterX = lineNumRight + 4;
            foreach (var col in _editor.Gutter.Columns)
            {
                var w = col.EffectiveWidth;
                if (w <= 0) continue;
                var x = col.IsBeforeLineNumbers ? beforeX : afterX;
                if (col.IsBeforeLineNumbers) beforeX += w;
                else afterX += w;
                var bounds = new Rect((float)x, (float)y, (float)w, (float)h);
                col.Draw?.Invoke(dc, new CodeEditorGutterLine(line, modelPos.LineNumber, isFirst, bounds, hasCursor));
            }
        }
    }

    internal void ResetMinimap() => _minimapCacheVersion = -1;

    internal bool MinimapUsesProjection => _minimapProjected || _editor.WordWrap || _editor.Model.HasInjectedText;

    private static (int Indent, int End) MeasureMinimapBar(ReadOnlySpan<char> text, int maxCols)
    {
        int end = Math.Min(text.Length, maxCols);
        int indent = 0;
        while (indent < end && text[indent] is ' ' or '\t') indent++;
        return indent == end ? default : (indent, end);
    }

    // Only advance the cache when the old and new line numbers correspond
    // exactly. A missed version, folding or wrapping requires a fresh window.
    internal bool UpdateMinimapForEdit(ModelContentChangedEvent change)
    {
        if (_minimapWidth <= 0 || change.IsFlush || MinimapUsesProjection ||
            _minimapCacheVersion != change.VersionId - 1 || change.VersionId != _editor.Model.GetVersionId() ||
            _editor.ViewModel is not { } vm || vm.GetLineCount() != _minimapCacheLineCount ||
            _editor.Model.GetLineCount() != _minimapCacheLineCount)
        {
            ResetMinimap();
            return true;
        }

        bool repaint = false;
        foreach (var edit in change.Changes)
        {
            int line = edit.Range.StartLineNumber;
            if (edit.Range.EndLineNumber != line || edit.Text.AsSpan().IndexOfAny('\r', '\n') >= 0)
            {
                ResetMinimap();
                return true;
            }
            if (!_minimapBarCache.TryGetValue(line, out var oldBar))
            {
                repaint = true;
                continue;
            }
            var bar = MeasureModelBar(line, _minimapCacheMaxCols);
            if (oldBar == bar) continue;
            _minimapBarCache[line] = bar;
            repaint = true;
        }
        _minimapCacheVersion = change.VersionId;
        return repaint;
    }

    private (int Indent, int End) MeasureModelBar(int line, int maxCols)
    {
        var model = _editor.Model;
        if (model.GetLineLength(line) < TextModel.SegmentedLineThreshold)
            return MeasureMinimapBar(model.GetLineContentSpan(line), maxCols);
        var source = model.GetLineSource(line);
        int end = Math.Min(source.Length, maxCols);
        int indent = 0;
        while (indent < end && source[indent] is ' ' or '\t') indent++;
        return indent == end ? default : (indent, end);
    }

    public void RenderMinimap(DrawingSurfacePaintContext paint)
    {
        if (_minimapWidth <= 0 || _editor.ViewModel is not { } vm) return;
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;

        var left = (float)(_viewportWidth - _overviewWidth - _minimapWidth);
        dc.FillRect(new Rect(left, 0, (float)_minimapWidth, size.Height), _palette.Background);
        dc.FillRect(new Rect(left, 0, 1f, size.Height), _palette.GutterBorder);

        var lineCount = Math.Max(1, vm.GetLineCount());
        var scrollTop = vm.ViewLayout.GetCurrentScrollTop();
        var scrollHeight = Math.Max(_viewportHeight, vm.ViewLayout.GetScrollHeight());

        // Minimap line density: 2.5px per line, scaled down if document exceeds viewport
        var pxPerLine = Math.Min(3.0, Math.Max(1.0, size.Height / lineCount));
        var startLine = 1;
        var maxLines = (int)Math.Ceiling(size.Height / pxPerLine);
        if (lineCount > maxLines)
        {
            var ratio = scrollTop / Math.Max(1, scrollHeight - _viewportHeight);
            startLine = Math.Clamp((int)(ratio * (lineCount - maxLines)) + 1, 1, Math.Max(1, lineCount - maxLines + 1));
        }
        var endLine = Math.Min(lineCount, startLine + maxLines);

        // Viewport slider rectangle
        var vp = vm.ViewLayout.GetLinesViewportData();
        var sliderTop = (float)((vp.StartLineNumber - startLine) * pxPerLine);
        var sliderH = MathF.Max(18f, (float)((vp.EndLineNumber - vp.StartLineNumber + 1) * pxPerLine));
        dc.FillRect(new Rect(left + 1f, sliderTop, (float)_minimapWidth - 1f, sliderH), _palette.MinimapSlider);

        // Sampled miniature code bars per visible line (sparse per-version cache — O(visible lines), never scans 20k lines on keystroke)
        var maxCols = Math.Max(10, (int)((_minimapWidth - 8) / 1.1));
        var ver = _editor.Model.GetVersionId();
        bool projected = _editor.WordWrap || _editor.Model.HasInjectedText || lineCount != _editor.Model.GetLineCount();
        if (_minimapCacheVersion != ver || _minimapCacheLineCount != lineCount || _minimapCacheMaxCols != maxCols || _minimapProjected != projected)
        {
            _minimapBarCache.Clear();
            _minimapProjected = projected;
            _minimapCacheVersion = ver;
            _minimapCacheLineCount = lineCount;
            _minimapCacheMaxCols = maxCols;
        }

        var barColor = CodeEditorPalette.WithAlpha(_palette.Foreground, 0.28f);
        for (var line = startLine; line <= endLine; line++)
        {
            if (!_minimapBarCache.TryGetValue(line, out var bar))
            {
                bar = projected ? MeasureMinimapBar(vm.GetLineContent(line), maxCols) : MeasureModelBar(line, maxCols);
                // Keep caching the current window after scrolling past the first 4096 lines.
                if (_minimapBarCache.Count >= 4096) _minimapBarCache.Clear();
                _minimapBarCache[line] = bar;
            }
            var (indent, endCol) = bar;
            if (endCol <= indent) continue;

            var y = (float)((line - startLine) * pxPerLine);
            var barH = MathF.Max(1f, (float)(pxPerLine * 0.65));
            var bx = left + 4f + indent * 1.1f;
            var bw = MathF.Max(2f, (endCol - indent) * 1.1f);
            if (bx + bw > left + (float)_minimapWidth - 2f) bw = MathF.Max(2f, left + (float)_minimapWidth - 2f - bx);
            dc.FillRect(new Rect(bx, y, bw, barH), barColor);
        }
    }

    public void RenderOverviewRuler(DrawingSurfacePaintContext paint)
    {
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;
        var left = (float)(_viewportWidth - _overviewWidth);
        dc.FillRect(new Rect(left, 0, (float)_overviewWidth, size.Height), _palette.Background);
        dc.FillRect(new Rect(left, 0, 1f, size.Height), _palette.GutterBorder);

        if (_editor.ViewModel is not { } vm) return;
        var lineCount = Math.Max(1, vm.GetLineCount());

        // Cached markers for current model (refreshed only on MarkerService.MarkerChanged)
        if (_markersCacheDirty)
        {
            _markersCacheDirty = false;
            _cachedMarkers.Clear();
            _cachedMarkers.AddRange(_editor.MarkerService.Read(new MarkerReadOptions { Resource = _editor.Model.Uri }));
        }
        for (var i = 0; i < _cachedMarkers.Count; i++)
        {
            var marker = _cachedMarkers[i];
            var y = (float)((marker.StartLineNumber - 1) / (double)lineCount * size.Height);
            var color = marker.Severity switch
            {
                MarkerSeverity.Error => _palette.Error,
                MarkerSeverity.Warning => _palette.Warning,
                _ => _palette.Info,
            };
            dc.FillRect(new Rect(left + 2f, y, (float)_overviewWidth - 4f, 3f), color);
        }

        // Active cursor tick
        var curLine = vm.GetPosition().LineNumber;
        var cy = (float)((curLine - 1) / (double)lineCount * size.Height);
        dc.FillRect(new Rect(left + 1f, cy, (float)_overviewWidth - 2f, 2f), _palette.CursorColor);
    }

    public void RenderScrollBars(DrawingSurfacePaintContext paint)
    {
        if (_editor.ViewModel is not { } vm) return;
        var dc = paint.DrawingContext;
        var size = paint.ContentBox.Size;

        // Vertical scrollbar thumb (over overview ruler edge)
        var scrollH = vm.ViewLayout.GetScrollHeight();
        var scrollTop = vm.ViewLayout.GetCurrentScrollTop();
        if (scrollH > _viewportHeight + 1)
        {
            var thumbH = Math.Max(24, _viewportHeight * (_viewportHeight / scrollH));
            var maxScroll = scrollH - _viewportHeight;
            var thumbY = (scrollTop / maxScroll) * (_viewportHeight - thumbH);
            var x = (float)(_viewportWidth - ScrollBarSizePx + 1);
            dc.FillRoundRect(new RoundRect(new Rect(x, (float)thumbY, (float)(ScrollBarSizePx - 2), (float)thumbH), 3f),
                _draggingVScroll ? _palette.ScrollbarThumbHover : _palette.ScrollbarThumb);
        }

        // Horizontal scrollbar thumb
        var scrollW = vm.ViewLayout.GetScrollWidth();
        var scrollLeft = vm.ViewLayout.GetCurrentScrollLeft();
        if (scrollW > _contentWidth + 1)
        {
            var thumbW = Math.Max(24, _contentWidth * (_contentWidth / scrollW));
            var maxScroll = scrollW - _contentWidth;
            var thumbX = _gutterWidth + (scrollLeft / maxScroll) * (_contentWidth - thumbW);
            var y = (float)(size.Height - ScrollBarSizePx + 1);
            dc.FillRoundRect(new RoundRect(new Rect((float)thumbX, y, (float)thumbW, (float)(ScrollBarSizePx - 2)), 3f),
                _draggingHScroll ? _palette.ScrollbarThumbHover : _palette.ScrollbarThumb);
        }
    }

    private void DrawLineNumber(DrawingContext dc, int lineNumber, double x, double y, Color color)
    {
        if (_metrics.SupportsFastPath)
        {
            if (!_lineNumberGlyphCache.TryGetValue(lineNumber, out var run))
            {
                var face = _metrics.Face!;
                var table = _metrics.AsciiGlyphs!;
                var charW = (float)_metrics.CharWidth;
                Span<char> chars = stackalloc char[12];
                lineNumber.TryFormat(chars, out var len, provider: CultureInfo.InvariantCulture);
                var glyphs = new ushort[len];
                var positions = new Point[len];
                for (var i = 0; i < len; i++)
                {
                    glyphs[i] = table[chars[i]];
                    positions[i] = new Point(i * charW, 0);
                }
                run = new GlyphRun(face, (float)_metrics.FontSize, glyphs, positions);
                if (_lineNumberGlyphCache.Count < 2048) _lineNumberGlyphCache[lineNumber] = run;
            }
            dc.DrawGlyphRun(run, new Point((float)x, (float)(y + _metrics.Baseline)), color);
            return;
        }
        DrawSimpleMonoText(dc, lineNumber.ToString(CultureInfo.InvariantCulture), x, y, color);
    }

    internal void DrawMonoLabel(DrawingContext dc, string text, double x, double y, Color color, bool italic = false) =>
        DrawSimpleMonoText(dc, text, x, y, color, italic);

    private void DrawSimpleMonoText(DrawingContext dc, string text, double x, double y, Color color, bool italic = false)
    {
        if (string.IsNullOrEmpty(text)) return;
        if (!italic && _metrics.SupportsFastPath)
        {
            var allAscii = true;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (c < ' ' || c > '~') { allAscii = false; break; }
            }
            if (allAscii)
            {
                var face = _metrics.Face!;
                var table = _metrics.AsciiGlyphs!;
                var charW = (float)_metrics.CharWidth;
                var glyphs = t_asciiGlyphBuf;
                var positions = t_asciiPosBuf;
                if (glyphs is null || glyphs.Length < text.Length)
                {
                    var cap = Math.Max(64, text.Length);
                    glyphs = t_asciiGlyphBuf = new ushort[cap];
                    positions = t_asciiPosBuf = new Point[cap];
                }
                var count = 0;
                for (var i = 0; i < text.Length; i++)
                {
                    var ch = text[i];
                    if (ch == ' ') continue;
                    var g = table[ch];
                    if (g == 0) continue;
                    glyphs[count] = g;
                    positions![count] = new Point(i * charW, 0);
                    count++;
                }
                if (count > 0)
                {
                    dc.DrawGlyphRun(new GlyphRun(face, (float)_metrics.FontSize, glyphs.AsSpan(0, count), positions!.AsSpan(0, count)),
                        new Point((float)x, (float)(y + _metrics.Baseline)), color);
                }
                return;
            }
        }

        var lineHeight = AwAUI.Text.LineHeight.Pixels((float)_metrics.LineHeight);
        var style = new TextStyle
        {
            FontFamilies = _metrics.FontFamilies,
            FontSize = (float)_metrics.FontSize,
            LineHeight = lineHeight,
            FontStyle = italic ? AwAUI.Graphics.Text.FontStyle.Italic : AwAUI.Graphics.Text.FontStyle.Normal,
            Color = color,
        };
        var pb = new ParagraphBuilder(new ParagraphStyle
        {
            TextStyle = style,
            TextAlign = TextAlign.Left,
            LineHeight = lineHeight,
            WhiteSpace = WhiteSpace.Pre,
        }, _metrics.Engine);
        pb.PushStyle(style);
        pb.AddText(text);
        pb.Pop();
        var layout = pb.Build();
        layout.Layout(float.PositiveInfinity);
        layout.Paint(dc, new Point((float)x, (float)(y + Math.Max(0, (_metrics.LineHeight - layout.Height) * 0.5))));
    }

    private static void DrawSquiggly(DrawingContext dc, float x1, float x2, float y, Color color)
    {
        var pb = new PathBuilder();
        const float step = 3f;
        const float amp = 1.6f;
        pb.MoveTo(new Point(x1, y));
        var up = true;
        for (var x = x1 + step; x <= x2 + step; x += step)
        {
            pb.LineTo(new Point(MathF.Min(x, x2), y + (up ? -amp : amp)));
            up = !up;
        }
        dc.StrokePath(pb.ToPath(), color, new Stroke(1.1f, StrokeCap.Round, StrokeJoin.Round));
    }

    // ---- Hit Testing & Pointer / Wheel / Keyboard Input ----

    public CodeEditorMouseTarget HitTest(Point local)
    {
        if (_editor.ViewModel is not { } vm)
        {
            return new CodeEditorMouseTarget(CodeEditorMouseTargetType.Unknown, null, null) { Point = local };
        }

        var scrollTop = vm.ViewLayout.GetCurrentScrollTop();
        var scrollLeft = vm.ViewLayout.GetCurrentScrollLeft();
        var absY = Math.Max(0, local.Y + scrollTop);
        var viewLine = Math.Clamp(vm.ViewLayout.GetLineNumberAtVerticalOffset(absY), 1, vm.GetLineCount());
        var modelLine = vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(viewLine, 1)).LineNumber;

        if (local.X >= _viewportWidth - _overviewWidth)
        {
            return new CodeEditorMouseTarget(CodeEditorMouseTargetType.Scrollbar, null, null) { Point = local };
        }

        if (local.X < _gutterWidth)
        {
            var glyphW = _editor.Gutter.GlyphMargin.EffectiveWidth;
            var type = glyphW > 0 && local.X < GutterLeadingPadding + glyphW
                ? CodeEditorMouseTargetType.GutterGlyphMargin
                : CodeEditorMouseTargetType.GutterLineNumbers;
            var pos = new TextPosition(modelLine, 1);
            return new CodeEditorMouseTarget(type, pos, new EditorTextRange(modelLine, 1, modelLine, 1)) { Point = local };
        }

        var vp = vm.ViewLayout.GetLinesViewportData();
        var shaped = GetShapedLine(viewLine, VisibleRangeOf(vm, vp));
        var relX = Math.Max(0, local.X - _gutterWidth + scrollLeft);
        var viewCol = Math.Clamp(shaped.GetColumn(relX), 1, vm.GetLineMaxColumn(viewLine));
        var modelPos = vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(viewLine, viewCol));
        var isPastEnd = relX > shaped.Width + 4;
        var mouseCol = (int)Math.Floor(relX / Math.Max(4, _metrics.CharWidth)) + 1;

        return new CodeEditorMouseTarget(
            isPastEnd ? CodeEditorMouseTargetType.ContentEmpty : CodeEditorMouseTargetType.ContentText,
            modelPos,
            new EditorTextRange(modelPos.LineNumber, modelPos.Column, modelPos.LineNumber, modelPos.Column))
        {
            MouseColumn = mouseCol,
            Point = local,
        };
    }

    /// <summary>
    /// Allocation-free coordinate hit test for mouse-drag selection: clamps across gutter/minimap/scrollbar edges
    /// so dragging past the left or right edge cleanly extends to column 1 or end-of-line.
    /// </summary>
    private TextPosition HitTestDragPosition(EditorViewModel vm, Point local)
    {
        var scrollTop = vm.ViewLayout.GetCurrentScrollTop();
        var scrollLeft = vm.ViewLayout.GetCurrentScrollLeft();
        var absY = Math.Max(0, local.Y + scrollTop);
        var viewLine = Math.Clamp(vm.ViewLayout.GetLineNumberAtVerticalOffset(absY), 1, vm.GetLineCount());
        if (local.X < _gutterWidth)
        {
            return vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(viewLine, 1));
        }
        var vp = vm.ViewLayout.GetLinesViewportData();
        var shaped = GetShapedLine(viewLine, VisibleRangeOf(vm, vp));
        var relX = Math.Max(0, local.X - _gutterWidth + scrollLeft);
        var viewCol = Math.Clamp(shaped.GetColumn(relX), 1, vm.GetLineMaxColumn(viewLine));
        return vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(viewLine, viewCol));
    }

    private Point ToLocal(Point client)
    {
        if (_viewportEl is null) return client;
        var r = _viewportEl.GetBoundingClientRect();
        return new Point(client.X - r.X, client.Y - r.Y);
    }

    private void CapturePointer(long pointerId)
    {
        if (_viewportEl is null) return;
        _capturedPointerId = pointerId;
        _viewportEl.SetPointerCapture(pointerId);
    }

    private void ReleasePointerCapture()
    {
        if (_capturedPointerId == long.MinValue) return;
        var id = _capturedPointerId;
        _capturedPointerId = long.MinValue;
        _viewportEl?.ReleasePointerCapture(id);
    }

    public void HandlePointerDown(PointerEvent e)
    {
        _editor.OnBeforeInteractionEvent();
        _viewportEl?.Focus();
        _textInputClient.ClearPreedit();
        _viewportEl?.ResetTextInputComposition();

        var isNonLeftMouse = e.PointerType == PointerType.Mouse && e.Button != PointerButtons.None && e.Button != PointerButtons.Left;
        if (_editor.ViewModel is not { } vm) return;
        var local = ToLocal(e.Position);

        if (isNonLeftMouse)
        {
            if (local.X < _gutterWidth && TryDispatchGutterColumnPointerPressed(vm, e, local, glyphMarginOnly: true))
            {
                e.StopPropagation();
            }
            return;
        }

        // Vertical scrollbar click / drag
        var scrollH = vm.ViewLayout.GetScrollHeight();
        if (local.X >= _viewportWidth - ScrollBarSizePx && scrollH > _viewportHeight + 1)
        {
            _draggingVScroll = true;
            CapturePointer(e.PointerId);
            var thumbH = Math.Max(24, _viewportHeight * (_viewportHeight / scrollH));
            var maxScroll = scrollH - _viewportHeight;
            var currentTop = vm.ViewLayout.GetCurrentScrollTop();
            var thumbY = (currentTop / maxScroll) * (_viewportHeight - thumbH);
            if (local.Y < thumbY || local.Y > thumbY + thumbH)
            {
                var ratio = Math.Clamp((local.Y - thumbH * 0.5) / Math.Max(1, _viewportHeight - thumbH), 0, 1);
                currentTop = ratio * maxScroll;
                vm.ViewLayout.SetScrollPosition(new NewScrollPosition { ScrollTop = currentTop }, ScrollType.Immediate);
            }
            _scrollDragStartPointer = local.Y;
            _scrollDragStartOffset = currentTop;
            e.StopPropagation();
            return;
        }

        // Horizontal scrollbar click / drag
        var scrollW = vm.ViewLayout.GetScrollWidth();
        if (local.Y >= _viewportHeight - ScrollBarSizePx && local.X >= _gutterWidth && scrollW > _contentWidth + 1)
        {
            _draggingHScroll = true;
            CapturePointer(e.PointerId);
            var thumbW = Math.Max(24, _contentWidth * (_contentWidth / scrollW));
            var maxScroll = scrollW - _contentWidth;
            var currentLeft = vm.ViewLayout.GetCurrentScrollLeft();
            var thumbX = _gutterWidth + (currentLeft / maxScroll) * (_contentWidth - thumbW);
            if (local.X < thumbX || local.X > thumbX + thumbW)
            {
                var ratio = Math.Clamp((local.X - _gutterWidth - thumbW * 0.5) / Math.Max(1, _contentWidth - thumbW), 0, 1);
                currentLeft = ratio * maxScroll;
                vm.ViewLayout.SetScrollPosition(new NewScrollPosition { ScrollLeft = currentLeft }, ScrollType.Immediate);
            }
            _scrollDragStartPointer = local.X;
            _scrollDragStartOffset = currentLeft;
            e.StopPropagation();
            return;
        }

        // Minimap click / drag
        if (_minimapWidth > 0 && local.X >= _viewportWidth - _overviewWidth - _minimapWidth && local.X < _viewportWidth - _overviewWidth)
        {
            _draggingMinimap = true;
            CapturePointer(e.PointerId);
            ScrollFromMinimapY(local.Y);
            e.StopPropagation();
            return;
        }

        var target = HitTest(local);
        var mouseEvt = new CodeEditorMouseEvent(e, target);
        _editor.RaiseMouseDown(mouseEvt);
        if (mouseEvt.Handled) return;

        // Gutter custom columns (glyph margin breakpoints, folding chevrons, diff revert arrows)
        if (local.X < _gutterWidth && target.Position is { } gPos)
        {
            if (TryDispatchGutterColumnPointerPressed(vm, e, local, glyphMarginOnly: false))
            {
                e.StopPropagation();
                return;
            }

            // Line number click selects whole line
            _draggingGutter = true;
            _lastDragGutterLine = gPos.LineNumber;
            CapturePointer(e.PointerId);
            _dragAnchorLine = gPos.LineNumber;
            var maxCol = _editor.Model.GetLineMaxColumn(gPos.LineNumber);
            vm.SetSelections("mouse", [new TextSelection(gPos.LineNumber, 1, gPos.LineNumber, maxCol)]);
            ResetBlinkTimer();
            e.StopPropagation();
            return;
        }

        if (target.Position is not { } pos) return;

        // Multi-click detection (double = word, triple = line)
        var nowTicks = Environment.TickCount64;
        if (nowTicks - _lastClickTicks <= 420 && MathF.Abs(local.X - _lastClickPos.X) < 6 && MathF.Abs(local.Y - _lastClickPos.Y) < 6)
        {
            _dragClickCount = (_dragClickCount % 3) + 1;
        }
        else
        {
            _dragClickCount = 1;
        }
        _lastClickTicks = nowTicks;
        _lastClickPos = local;

        var shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        var alt = (e.Modifiers & KeyModifiers.Alt) != 0;

        if (shift && alt)
        {
            // Column / box selection
            _draggingColumn = true;
            _lastDragPos = pos;
            CapturePointer(e.PointerId);
            _dragAnchor = vm.GetSelection().SelectionStart;
            ApplyColumnSelection(_dragAnchor, pos);
        }
        else if (alt)
        {
            // Add secondary cursor (Alt+Click)
            var current = vm.GetSelections().ToList();
            current.Add(new TextSelection(pos.LineNumber, pos.Column, pos.LineNumber, pos.Column));
            vm.SetSelections("mouse", current);
            _draggingSelection = false;
        }
        else if (shift)
        {
            var anchor = vm.GetSelection().SelectionStart;
            _dragAnchor = anchor;
            _lastDragPos = pos;
            _draggingSelection = true;
            CapturePointer(e.PointerId);
            vm.SetSelections("mouse", [new TextSelection(anchor.LineNumber, anchor.Column, pos.LineNumber, pos.Column)]);
        }
        else if (_dragClickCount == 2)
        {
            var word = SelectWordAt(pos);
            _dragAnchor = word.SelectionStart;
            _lastDragPos = word.Position;
            _draggingSelection = true;
            CapturePointer(e.PointerId);
            vm.SetSelections("mouse", [word]);
        }
        else if (_dragClickCount == 3)
        {
            var maxCol = _editor.Model.GetLineMaxColumn(pos.LineNumber);
            _dragAnchor = new TextPosition(pos.LineNumber, 1);
            _lastDragPos = new TextPosition(pos.LineNumber, maxCol);
            _draggingSelection = true;
            CapturePointer(e.PointerId);
            vm.SetSelections("mouse", [new TextSelection(pos.LineNumber, 1, pos.LineNumber, maxCol)]);
        }
        else
        {
            _dragAnchor = pos;
            _lastDragPos = pos;
            _draggingSelection = true;
            CapturePointer(e.PointerId);
            vm.SetSelections("mouse", [new TextSelection(pos.LineNumber, pos.Column, pos.LineNumber, pos.Column)]);
        }

        ResetBlinkTimer();
        e.StopPropagation();
    }

    private void FinishPointerDrag()
    {
        var wasSelecting = _draggingSelection || _draggingGutter || _draggingColumn;
        _draggingSelection = _draggingGutter = _draggingColumn = _draggingMinimap = _draggingVScroll = _draggingHScroll = false;
        _lastDragPos = new TextPosition(-1, -1);
        _lastDragGutterLine = -1;
        ReleasePointerCapture();
        if (wasSelecting)
        {
            NotifyImeStateChanged();
            _editor.RaisePointerDragEnded();
        }
    }

    public void HandlePointerMove(PointerEvent e)
    {
        if (_editor.ViewModel is not { } vm) return;
        if (e.PointerType == PointerType.Mouse && e.Buttons == PointerButtons.None
            && (_draggingSelection || _draggingGutter || _draggingColumn || _draggingMinimap || _draggingVScroll || _draggingHScroll))
        {
            FinishPointerDrag();
        }
        var local = ToLocal(e.Position);

        if (_draggingVScroll)
        {
            var scrollH = vm.ViewLayout.GetScrollHeight();
            var thumbH = Math.Max(24, _viewportHeight * (_viewportHeight / Math.Max(1, scrollH)));
            var track = Math.Max(1, _viewportHeight - thumbH);
            var maxScroll = Math.Max(1, scrollH - _viewportHeight);
            var delta = (local.Y - _scrollDragStartPointer) / track * maxScroll;
            vm.ViewLayout.SetScrollPosition(new NewScrollPosition { ScrollTop = Math.Clamp(_scrollDragStartOffset + delta, 0, maxScroll) }, ScrollType.Immediate);
            return;
        }
        if (_draggingHScroll)
        {
            var scrollW = vm.ViewLayout.GetScrollWidth();
            var thumbW = Math.Max(24, _contentWidth * (_contentWidth / Math.Max(1, scrollW)));
            var track = Math.Max(1, _contentWidth - thumbW);
            var maxScroll = Math.Max(1, scrollW - _contentWidth);
            var delta = (local.X - _scrollDragStartPointer) / track * maxScroll;
            vm.ViewLayout.SetScrollPosition(new NewScrollPosition { ScrollLeft = Math.Clamp(_scrollDragStartOffset + delta, 0, maxScroll) }, ScrollType.Immediate);
            return;
        }
        if (_draggingMinimap)
        {
            ScrollFromMinimapY(local.Y);
            return;
        }

        // Fast allocation-free selection drag path: deduplicate identical character cells and suppress hover churn
        if (_draggingSelection)
        {
            var pos = HitTestDragPosition(vm, local);
            if (pos != _lastDragPos)
            {
                _lastDragPos = pos;
                vm.SetSelections("mouse", [new TextSelection(_dragAnchor.LineNumber, _dragAnchor.Column, pos.LineNumber, pos.Column)]);
            }
            return;
        }
        if (_draggingGutter)
        {
            var gp = HitTestDragPosition(vm, local);
            if (gp.LineNumber != _lastDragGutterLine)
            {
                _lastDragGutterLine = gp.LineNumber;
                var startLine = Math.Min(_dragAnchorLine, gp.LineNumber);
                var endLine = Math.Max(_dragAnchorLine, gp.LineNumber);
                var maxCol = _editor.Model.GetLineMaxColumn(endLine);
                vm.SetSelections("mouse", [new TextSelection(startLine, 1, endLine, maxCol)]);
            }
            return;
        }
        if (_draggingColumn)
        {
            var cp = HitTestDragPosition(vm, local);
            if (cp != _lastDragPos)
            {
                _lastDragPos = cp;
                ApplyColumnSelection(_dragAnchor, cp);
            }
            return;
        }

        if (MathF.Abs(local.X - _lastHoverLocal.X) < 1.5f
            && MathF.Abs(local.Y - _lastHoverLocal.Y) < 1.5f)
        {
            return;
        }
        _lastHoverLocal = local;

        var target = HitTest(local);
        _editor.RaiseMouseMove(new CodeEditorMouseEvent(e, target));
        UpdateGutterColumnHover(vm, e, local);
    }

    private bool TryResolveGutterLine(
        EditorViewModel vm,
        double localY,
        out int viewLine,
        out int modelLine,
        out double y,
        out double height)
    {
        var lineCount = vm.GetLineCount();
        if (lineCount <= 0)
        {
            viewLine = 0;
            modelLine = 0;
            y = 0;
            height = 0;
            return false;
        }

        var absY = localY + vm.ViewLayout.GetCurrentScrollTop();
        if (absY < 0)
        {
            viewLine = 0;
            modelLine = 0;
            y = 0;
            height = 0;
            return false;
        }

        viewLine = Math.Clamp(vm.ViewLayout.GetLineNumberAtVerticalOffset(absY), 1, lineCount);
        y = GetY(viewLine);
        height = vm.ViewLayout.GetLineHeightForLineNumber(viewLine);

        if (localY < y && viewLine > 1)
        {
            var prevLine = viewLine - 1;
            var prevY = GetY(prevLine);
            var prevH = vm.ViewLayout.GetLineHeightForLineNumber(prevLine);
            if (localY >= prevY && localY < prevY + prevH)
            {
                viewLine = prevLine;
                y = prevY;
                height = prevH;
            }
        }
        else if (localY >= y + height && viewLine < lineCount)
        {
            var nextLine = viewLine + 1;
            var nextY = GetY(nextLine);
            var nextH = vm.ViewLayout.GetLineHeightForLineNumber(nextLine);
            if (localY >= nextY && localY < nextY + nextH)
            {
                viewLine = nextLine;
                y = nextY;
                height = nextH;
            }
        }

        if (localY < y || localY >= y + height)
        {
            modelLine = 0;
            return false;
        }

        modelLine = vm.CoordinatesConverter.ConvertViewPositionToModelPosition(new TextPosition(viewLine, 1)).LineNumber;
        return true;
    }

    private bool TryDispatchGutterColumnPointerPressed(EditorViewModel vm, PointerEvent e, Point local, bool glyphMarginOnly)
    {
        if (!TryResolveGutterLine(vm, local.Y, out var viewLine, out var modelLine, out var y, out var h))
        {
            return false;
        }

        var cols = _editor.Gutter.Columns;
        double afterWidth = 0;
        for (var i = 0; i < cols.Count; i++)
        {
            if (!cols[i].IsBeforeLineNumbers) afterWidth += cols[i].EffectiveWidth;
        }

        var lineNumRight = _gutterWidth - GutterPaddingRight - afterWidth;
        double beforeX = GutterLeadingPadding, afterX = lineNumRight + 4;
        var glyphMargin = _editor.Gutter.GlyphMargin;
        for (var i = 0; i < cols.Count; i++)
        {
            var col = cols[i];
            var w = col.EffectiveWidth;
            if (w <= 0) continue;
            var x = col.IsBeforeLineNumbers ? beforeX : afterX;
            if (col.IsBeforeLineNumbers) beforeX += w;
            else afterX += w;

            var isGlyphMargin = ReferenceEquals(col, glyphMargin);
            if (glyphMarginOnly && !isGlyphMargin) continue;

            var hitLeft = isGlyphMargin ? 0 : x;
            var hitRight = x + w;
            if (local.X >= hitLeft && local.X < hitRight && col.PointerPressed is { } handler)
            {
                if (handler(new CodeEditorGutterPointerEvent(e, viewLine, modelLine, new Rect((float)x, (float)y, (float)w, (float)h))))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private void UpdateGutterColumnHover(EditorViewModel vm, PointerEvent e, Point local)
    {
        var cols = _editor.Gutter.Columns;
        var hasHoverConsumer = false;
        for (var i = 0; i < cols.Count; i++)
        {
            if (cols[i].PointerMoved is not null)
            {
                hasHoverConsumer = true;
                break;
            }
        }
        if (!hasHoverConsumer) return;

        if (local.X < 0 || local.X >= _gutterWidth
            || !TryResolveGutterLine(vm, local.Y, out var viewLine, out var modelLine, out var y, out var h))
        {
            ClearGutterColumnHover();
            return;
        }

        double afterWidth = 0;
        for (var i = 0; i < cols.Count; i++)
        {
            if (!cols[i].IsBeforeLineNumbers) afterWidth += cols[i].EffectiveWidth;
        }

        var lineNumRight = _gutterWidth - GutterPaddingRight - afterWidth;
        double beforeX = GutterLeadingPadding, afterX = lineNumRight + 4;
        var glyphMargin = _editor.Gutter.GlyphMargin;
        for (var i = 0; i < cols.Count; i++)
        {
            var col = cols[i];
            var w = col.EffectiveWidth;
            if (w <= 0)
            {
                col.PointerMoved?.Invoke(null);
                continue;
            }

            var x = col.IsBeforeLineNumbers ? beforeX : afterX;
            if (col.IsBeforeLineNumbers) beforeX += w;
            else afterX += w;

            if (col.PointerMoved is not { } handler) continue;

            var hitLeft = ReferenceEquals(col, glyphMargin) ? 0 : x;
            var hitRight = x + w;
            if (local.X >= hitLeft && local.X < hitRight)
            {
                handler(new CodeEditorGutterPointerEvent(e, viewLine, modelLine, new Rect((float)x, (float)y, (float)w, (float)h)));
            }
            else
            {
                handler(null);
            }
        }
    }

    private void ClearGutterColumnHover()
    {
        var cols = _editor.Gutter.Columns;
        for (var i = 0; i < cols.Count; i++)
        {
            cols[i].PointerMoved?.Invoke(null);
        }
    }

    public void HandlePointerUp(PointerEvent e)
    {
        FinishPointerDrag();
        var target = HitTest(ToLocal(e.Position));
        _editor.RaiseMouseUp(new CodeEditorMouseEvent(e, target));
    }

    public void HandlePointerLeave(PointerEvent e)
    {
        _lastHoverLocal = new Point(float.NaN, float.NaN);
        ClearGutterColumnHover();
        _editor.RaiseMouseLeave(e);
    }

    public void HandleWheel(WheelEvent e)
    {
        if (_editor.ViewModel is not { } vm) return;
        var shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        var dx = shift ? e.DeltaY : e.DeltaX;
        var dy = shift ? 0 : e.DeltaY;
        var nextTop = vm.ViewLayout.GetCurrentScrollTop() + dy;
        var nextLeft = vm.ViewLayout.GetCurrentScrollLeft() + dx;
        vm.ViewLayout.SetScrollPosition(
            new NewScrollPosition { ScrollTop = nextTop, ScrollLeft = nextLeft },
            _editor.SmoothScrolling ? ScrollType.Smooth : ScrollType.Immediate);
        e.PreventDefault();
        e.StopPropagation();
    }

    public void HandleFocus()
    {
        _focused = true;
        _editor.SetTextFocused(true);
        ResetBlinkTimer();
        InvalidateLayers(CodeEditorLayers.Selection | CodeEditorLayers.Cursors);
    }

    public void HandleBlur()
    {
        _focused = false;
        _editor.SetTextFocused(false);
        _blinkTimer?.Dispose();
        _blinkTimer = null;
        InvalidateLayers(CodeEditorLayers.Selection | CodeEditorLayers.Cursors);
    }

    private KeybindingResolver CreateKeybindingResolver()
    {
        var items = new List<ResolvedKeybindingItem>();
        foreach (var item in _editor.KeybindingsRegistry.GetDefaultKeybindings())
        {
            ResolvedKeybinding? resolved = null;
            if (item.Keybinding is { } kb)
            {
                var resolvedList = USLayoutResolvedKeybinding.ResolveKeybinding(kb, OperatingSystemKinds.OS);
                resolved = resolvedList.Count > 0 ? resolvedList[0] : null;
            }
            items.Add(new ResolvedKeybindingItem(resolved, item.Command, item.CommandArgs, item.When, true, item.ExtensionId, item.IsBuiltinExtension));
        }
        return new KeybindingResolver(items, [], static _ => { });
    }

    public void HandleKeyDown(KeyEvent e)
    {
        if (e.Target is not null && _viewportEl is not null && !ReferenceEquals(e.Target, _viewportEl)) return;
        _editor.OnBeforeInteractionEvent();
        _editor.RaiseKeyDown(e);
        if (e.DefaultPrevented) return;
        if (CodeEditorKeys.IsModifier(e)) return;
        if (_textInputClient.IsComposing) return;

        var chord = CodeEditorKeys.ToChord(e);
        var dispatch = USLayoutResolvedKeybinding.GetDispatchStr(chord);
        if (dispatch is not null)
        {
            _keybindingResolver ??= CreateKeybindingResolver();
            var resolution = _keybindingResolver.Resolve(_editor.ContextKeyService.GetContext(), _currentChords, dispatch);
            switch (resolution.Kind)
            {
                case ResultKind.MoreChordsNeeded:
                    _currentChords.Add(dispatch);
                    e.PreventDefault();
                    e.StopPropagation();
                    return;
                case ResultKind.KbFound when !string.IsNullOrEmpty(resolution.CommandId):
                    _currentChords.Clear();
                    _ = _editor.ExecuteCommand(resolution.CommandId, resolution.CommandArgs);
                    ResetBlinkTimer();
                    e.PreventDefault();
                    e.StopPropagation();
                    return;
                default:
                    _currentChords.Clear();
                    break;
            }
        }

        // Unbound Enter inserts a newline (like upstream TextAreaInput)
        if (!_editor.IsEffectiveReadOnly && chord.KeyCode == AwA.Arc.Editor.KeyCode.Enter
            && (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta | KeyModifiers.Alt)) == 0)
        {
            _editor.TypeText("keyboard", "\n");
            ResetBlinkTimer();
            e.PreventDefault();
            e.StopPropagation();
            return;
        }

        // Direct typing fallback for printable keys when not dispatched via IME Commit
        if (!_editor.IsEffectiveReadOnly
            && (e.Modifiers & (KeyModifiers.Control | KeyModifiers.Meta | KeyModifiers.Alt)) == 0
            && !string.IsNullOrEmpty(e.Text)
            && !char.IsControl(e.Text[0]))
        {
            _editor.TypeText("keyboard", e.Text);
            ResetBlinkTimer();
            e.PreventDefault();
            e.StopPropagation();
        }
    }

    private void ScrollFromMinimapY(double localY)
    {
        if (_editor.ViewModel is not { } vm) return;
        var ratio = Math.Clamp(localY / Math.Max(1, _viewportHeight), 0, 1);
        var maxScroll = Math.Max(0, vm.ViewLayout.GetScrollHeight() - _viewportHeight);
        vm.ViewLayout.SetScrollPosition(new NewScrollPosition { ScrollTop = ratio * maxScroll }, ScrollType.Immediate);
    }

    private void ApplyColumnSelection(TextPosition anchor, TextPosition active)
    {
        if (_editor.ViewModel is not { } vm) return;
        var startLine = Math.Min(anchor.LineNumber, active.LineNumber);
        var endLine = Math.Max(anchor.LineNumber, active.LineNumber);
        var sels = new List<TextSelection>(endLine - startLine + 1);
        for (var line = startLine; line <= endLine; line++)
        {
            var maxCol = _editor.Model.GetLineMaxColumn(line);
            var c1 = Math.Clamp(anchor.Column, 1, maxCol);
            var c2 = Math.Clamp(active.Column, 1, maxCol);
            sels.Add(new TextSelection(line, c1, line, c2));
        }
        vm.SetSelections("mouse", sels);
    }

    private TextSelection SelectWordAt(TextPosition pos)
    {
        var line = _editor.Model.GetLineContent(pos.LineNumber);
        if (line.Length == 0) return new TextSelection(pos.LineNumber, 1, pos.LineNumber, 1);
        var idx = Math.Clamp(pos.Column - 1, 0, line.Length - 1);
        bool IsWord(char c) => char.IsLetterOrDigit(c) || c == '_';
        var targetIsWord = IsWord(line[idx]);
        var start = idx;
        var end = idx + 1;
        while (start > 0 && IsWord(line[start - 1]) == targetIsWord) start--;
        while (end < line.Length && IsWord(line[end]) == targetIsWord) end++;
        return new TextSelection(pos.LineNumber, start + 1, pos.LineNumber, end + 1);
    }

    public void ResetBlinkTimer()
    {
        _cursorBlinkOn = true;
        InvalidateLayers(CodeEditorLayers.Cursors);
        _blinkTimer?.Dispose();
        _blinkTimer = null;
        if (!_focused || _root?.Clock is null) return;
        ScheduleNextBlink();
    }

    private void ScheduleNextBlink()
    {
        if (!_focused || _disposed || _root?.Clock is not { } clock) return;
        _blinkTimer = clock.Schedule(TimeSpan.FromMilliseconds(530), () =>
        {
            if (!_focused || _disposed) return;
            _cursorBlinkOn = !_cursorBlinkOn;
            InvalidateLayers(CodeEditorLayers.Cursors);
            ScheduleNextBlink();
        });
    }

    public void Dispose()
    {
        _disposed = true;
        _editor.MarkerService.MarkerChanged -= OnMarkersChanged;
        Detach();
        _viewLineCache.Clear();
        _lineNumberGlyphCache.Clear();
        _minimapBarCache.Clear();
        _textCache.Dispose();
    }
}
