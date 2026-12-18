using System.Collections.ObjectModel;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwA.Arc.Editor;
using AwA.Arc.Editor.ViewLayout;
using EditorViewModel = AwA.Arc.Editor.ViewModel.ViewModel;

namespace AwA.Arc;

/// <summary>Visual state of a breakpoint marker displayed in <see cref="CodeEditor"/>'s glyph margin.</summary>
public enum CodeEditorBreakpointVisualState
{
    Verified,
    Unverified,
    Disabled,
    Conditional,
    Logpoint,
}

/// <summary>Immutable breakpoint marker bound to a 1-based model line number.</summary>
public readonly record struct CodeEditorBreakpointMarker(
    int LineNumber,
    CodeEditorBreakpointVisualState State = CodeEditorBreakpointVisualState.Verified,
    string? Tooltip = null);

/// <summary>Immutable active debug execution frame marker bound to a 1-based model line number.</summary>
public readonly record struct CodeEditorDebugFrameMarker(
    int LineNumber,
    bool IsTopFrame = true);

/// <summary>Event arguments raised when the user clicks a code line in <see cref="CodeEditor"/>'s glyph margin.</summary>
public sealed class CodeEditorGutterClickEventArgs : EventArgs
{
    public CodeEditorGutterClickEventArgs(
        int lineNumber,
        int viewLineNumber,
        PointerButtons button,
        KeyModifiers modifiers)
    {
        LineNumber = lineNumber;
        ViewLineNumber = viewLineNumber;
        Button = button;
        Modifiers = modifiers;
    }

    /// <summary>1-based model line number that was clicked.</summary>
    public int LineNumber { get; }

    /// <summary>1-based view line number (accounting for wrapping and folding) that was clicked.</summary>
    public int ViewLineNumber { get; }

    /// <summary>Pointer button that triggered the gutter click.</summary>
    public PointerButtons Button { get; }

    /// <summary>Keyboard modifiers held during the click.</summary>
    public KeyModifiers Modifiers { get; }

    /// <summary>
    /// Set to <see langword="true"/> to consume the click and prevent default editor line selection.
    /// </summary>
    public bool Handled { get; set; }
}

public sealed partial class CodeEditor
{
    // VS Code Dark Modern debug gutter & execution-line palette
    private static readonly Color s_breakpointRed = Color.FromRgba(0xE5, 0x14, 0x00, 0xFF);
    private static readonly Color s_breakpointHoverPreview = Color.FromRgba(0xE5, 0x14, 0x00, 0x66);
    private static readonly Color s_breakpointUnverifiedGray = Color.FromRgba(0x84, 0x84, 0x84, 0xFF);
    private static readonly Color s_breakpointDisabledGray = Color.FromRgba(0x84, 0x84, 0x84, 0x80);
    private static readonly Color s_breakpointConditionalSymbol = Color.FromRgba(0xFF, 0xFF, 0xFF, 0xF5);

    private static readonly Color s_topFrameLineFill = Color.FromRgba(0xFF, 0xCC, 0x00, 0x38);
    private static readonly Color s_topFrameLineBorder = Color.FromRgba(0xFF, 0xCC, 0x00, 0x80);
    private static readonly Color s_secondaryFrameLineFill = Color.FromRgba(0x89, 0xD1, 0x85, 0x29);

    private static readonly Color s_topFrameArrowFill = Color.FromRgba(0xFF, 0xCC, 0x00, 0xFF);
    private static readonly Color s_topFrameArrowOutline = Color.FromRgba(0x2B, 0x22, 0x00, 0xD0);
    private static readonly Color s_secondaryFrameArrowFill = Color.FromRgba(0x89, 0xD1, 0x85, 0xFF);
    private static readonly Color s_secondaryFrameArrowOutline = Color.FromRgba(0x16, 0x2A, 0x16, 0xD0);

    private readonly Dictionary<int, CodeEditorBreakpointMarker> _breakpointsByLine = [];
    private CodeEditorBreakpointMarker[] _breakpointMarkers = [];
    private IReadOnlyList<CodeEditorBreakpointMarker> _breakpointMarkersView = ReadOnlyCollection<CodeEditorBreakpointMarker>.Empty;
    private CodeEditorDebugFrameMarker? _debugFrameMarker;
    private Action<CodeEditorGutterClickEventArgs>? _gutterLineClicked;
    private bool _showGlyphMargin;
    private int _hoveredGlyphModelLine = -1;

    /// <summary>
    /// Controls explicit visibility of the 18px glyph margin column to the left of line numbers.
    /// Defaults to <see langword="false"/>. The glyph margin is also shown automatically whenever
    /// at least one breakpoint marker is set, a debug frame marker is active, or
    /// <see cref="GutterLineClicked"/> has at least one subscriber.
    /// </summary>
    public bool ShowGlyphMargin
    {
        get => _showGlyphMargin;
        set
        {
            if (_showGlyphMargin == value) return;
            _showGlyphMargin = value;
            SyncGlyphMarginVisibility();
        }
    }

    /// <summary>Read-only snapshot of breakpoint markers currently projected onto this editor view.</summary>
    public IReadOnlyList<CodeEditorBreakpointMarker> BreakpointMarkers => _breakpointMarkersView;

    /// <summary>Active debug execution frame marker projected onto this editor view, if any.</summary>
    public CodeEditorDebugFrameMarker? DebugFrameMarker => _debugFrameMarker;

    /// <summary>
    /// Raised when a valid code line is clicked in the glyph margin column. Subscribing automatically
    /// makes the glyph margin visible. Set <see cref="CodeEditorGutterClickEventArgs.Handled"/> to
    /// <see langword="true"/> to prevent default editor line selection.
    /// </summary>
    public event Action<CodeEditorGutterClickEventArgs>? GutterLineClicked
    {
        add
        {
            _gutterLineClicked += value;
            SyncGlyphMarginVisibility();
        }
        remove
        {
            _gutterLineClicked -= value;
            SyncGlyphMarginVisibility();
        }
    }

    /// <summary>
    /// Replaces the per-view breakpoint markers displayed in the glyph margin.
    /// The input is defensively copied, entries with <see cref="CodeEditorBreakpointMarker.LineNumber"/> &lt; 1
    /// are ignored, and duplicate line numbers retain the last entry. Markers past the current document line count
    /// are retained without throwing and safely skipped during rendering.
    /// </summary>
    public void SetBreakpointMarkers(IReadOnlyList<CodeEditorBreakpointMarker>? markers)
    {
        CodeEditorBreakpointMarker[] next;
        if (markers is null || markers.Count == 0)
        {
            next = [];
        }
        else
        {
            var dedup = new Dictionary<int, CodeEditorBreakpointMarker>(markers.Count);
            for (var i = 0; i < markers.Count; i++)
            {
                var marker = markers[i];
                if (marker.LineNumber < 1) continue;
                dedup[marker.LineNumber] = marker;
            }

            if (dedup.Count == 0)
            {
                next = [];
            }
            else
            {
                next = new CodeEditorBreakpointMarker[dedup.Count];
                var idx = 0;
                foreach (var marker in dedup.Values)
                {
                    next[idx++] = marker;
                }
                Array.Sort(next, static (a, b) => a.LineNumber.CompareTo(b.LineNumber));
            }
        }

        if (AreBreakpointListsEqual(_breakpointMarkers, next))
        {
            return;
        }

        _breakpointMarkers = next;
        _breakpointMarkersView = next.Length == 0
            ? ReadOnlyCollection<CodeEditorBreakpointMarker>.Empty
            : Array.AsReadOnly(next);

        _breakpointsByLine.Clear();
        for (var i = 0; i < next.Length; i++)
        {
            _breakpointsByLine[next[i].LineNumber] = next[i];
        }

        SyncGlyphMarginVisibility();
        Gutter.GlyphMargin.Invalidate();
    }

    /// <summary>
    /// Sets or clears the per-view debug execution frame highlight and glyph-margin arrow.
    /// Passing <see langword="null"/> or a marker with <see cref="CodeEditorDebugFrameMarker.LineNumber"/> &lt; 1
    /// clears the active frame. Markers past the current document line count are retained without throwing and
    /// safely skipped during rendering.
    /// </summary>
    public void SetDebugFrameMarker(CodeEditorDebugFrameMarker? marker)
    {
        var normalized = marker is { LineNumber: >= 1 } valid ? valid : (CodeEditorDebugFrameMarker?)null;
        if (_debugFrameMarker == normalized)
        {
            return;
        }

        _debugFrameMarker = normalized;
        SyncGlyphMarginVisibility();
        _surface.InvalidateLayers(CodeEditorLayers.Background | CodeEditorLayers.Gutter);
    }

    private void InitializeDebugGutter()
    {
        var glyphMargin = Gutter.GlyphMargin;
        glyphMargin.Draw = DrawGlyphMargin;
        glyphMargin.PointerPressed = OnGlyphMarginPointerPressed;
        glyphMargin.PointerMoved = OnGlyphMarginPointerMoved;
        glyphMargin.IsInteractive = IsGlyphMarginInteractive;
    }

    private bool IsGlyphMarginInteractive(int modelLine, bool isFirstOfModelLine) =>
        isFirstOfModelLine
        && _gutterLineClicked is not null
        && !Model.IsDisposed()
        && modelLine >= 1
        && modelLine <= Model.GetLineCount();

    private void ResetDebugGutterTransientState()
    {
        _hoveredGlyphModelLine = -1;
    }

    private void SyncGlyphMarginVisibility()
    {
        var visible = _showGlyphMargin
            || _breakpointMarkers.Length > 0
            || _debugFrameMarker is not null
            || _gutterLineClicked is not null;

        if (!visible)
        {
            _hoveredGlyphModelLine = -1;
        }

        Gutter.GlyphMargin.IsVisible = visible;
    }

    private static bool AreBreakpointListsEqual(
        CodeEditorBreakpointMarker[] current,
        CodeEditorBreakpointMarker[] next)
    {
        if (current.Length != next.Length) return false;
        for (var i = 0; i < current.Length; i++)
        {
            if (current[i] != next[i]) return false;
        }
        return true;
    }

    internal void RenderDebugFrameHighlight(
        DrawingContext dc,
        EditorViewModel vm,
        IPartialViewLinesViewportData vp,
        double scrollTop,
        double gutterWidth,
        double contentWidth)
    {
        if (_debugFrameMarker is not { } marker || contentWidth <= 0 || Model.IsDisposed()) return;
        var lineCount = Model.GetLineCount();
        if (marker.LineNumber < 1 || marker.LineNumber > lineCount) return;
        if (!vm.CoordinatesConverter.ModelPositionIsVisible(new TextPosition(marker.LineNumber, 1))) return;

        var maxCol = Model.GetLineMaxColumn(marker.LineNumber);
        var viewRange = vm.CoordinatesConverter.ConvertModelRangeToViewRange(
            new TextRange(marker.LineNumber, 1, marker.LineNumber, maxCol));
        var firstLine = Math.Max(vp.StartLineNumber, viewRange.StartLineNumber);
        var lastLine = Math.Min(vp.EndLineNumber, viewRange.EndLineNumber);
        if (firstLine > lastLine) return;

        var fill = marker.IsTopFrame ? s_topFrameLineFill : s_secondaryFrameLineFill;
        var x = (float)gutterWidth;
        var width = (float)contentWidth;

        for (var line = firstLine; line <= lastLine; line++)
        {
            var y = (float)(vm.ViewLayout.GetVerticalOffsetForLineNumber(line) - scrollTop);
            var h = (float)vm.ViewLayout.GetLineHeightForLineNumber(line);
            dc.FillRect(new Rect(x, y, width, h), fill);
        }

        if (marker.IsTopFrame)
        {
            if (viewRange.StartLineNumber >= vp.StartLineNumber && viewRange.StartLineNumber <= vp.EndLineNumber)
            {
                var topY = (float)(vm.ViewLayout.GetVerticalOffsetForLineNumber(viewRange.StartLineNumber) - scrollTop);
                dc.FillRect(new Rect(x, topY, width, 1f), s_topFrameLineBorder);
            }
            if (viewRange.EndLineNumber >= vp.StartLineNumber && viewRange.EndLineNumber <= vp.EndLineNumber)
            {
                var endY = (float)(vm.ViewLayout.GetVerticalOffsetForLineNumber(viewRange.EndLineNumber) - scrollTop);
                var endH = (float)vm.ViewLayout.GetLineHeightForLineNumber(viewRange.EndLineNumber);
                dc.FillRect(new Rect(x, endY + MathF.Max(0f, endH - 1f), width, 1f), s_topFrameLineBorder);
            }
        }
    }

    private void DrawGlyphMargin(DrawingContext dc, CodeEditorGutterLine line)
    {
        if (!line.IsFirstOfModelLine || Model.IsDisposed()) return;

        var hasBreakpoint = _breakpointsByLine.TryGetValue(line.ModelLineNumber, out var breakpoint);
        var hasDebugFrame = _debugFrameMarker is { } frame && frame.LineNumber == line.ModelLineNumber;
        var showHoverPreview = !hasBreakpoint && _hoveredGlyphModelLine == line.ModelLineNumber;

        if (!hasBreakpoint && !hasDebugFrame && !showHoverPreview) return;

        var cx = line.Bounds.X + line.Bounds.Width * 0.5f;
        var cy = line.Bounds.Y + line.Bounds.Height * 0.5f;
        var cellSize = MathF.Min(line.Bounds.Width, line.Bounds.Height);
        var radius = Math.Clamp(cellSize * 0.28f, 3.5f, 5.2f);

        if (hasBreakpoint)
        {
            DrawBreakpointMarker(dc, cx, cy, radius, breakpoint.State);
        }
        else if (showHoverPreview)
        {
            dc.FillCircle(new Point(cx, cy), radius * 0.92f, s_breakpointHoverPreview);
        }

        // Draw execution arrow on top of any breakpoint marker so both remain clearly legible.
        if (hasDebugFrame)
        {
            DrawDebugFrameArrow(dc, cx, cy, cellSize, _debugFrameMarker!.Value.IsTopFrame);
        }
    }

    private static void DrawBreakpointMarker(
        DrawingContext dc,
        float cx,
        float cy,
        float radius,
        CodeEditorBreakpointVisualState state)
    {
        switch (state)
        {
            case CodeEditorBreakpointVisualState.Verified:
                dc.FillCircle(new Point(cx, cy), radius, s_breakpointRed);
                break;

            case CodeEditorBreakpointVisualState.Unverified:
            {
                var ringRadius = MathF.Max(2f, radius - 0.8f);
                var pb = new PathBuilder();
                pb.AddCircle(new Point(cx, cy), ringRadius);
                dc.StrokePath(pb.ToPath(), s_breakpointUnverifiedGray, new Stroke(1.6f));
                break;
            }

            case CodeEditorBreakpointVisualState.Disabled:
                dc.FillCircle(new Point(cx, cy), radius, s_breakpointDisabledGray);
                break;

            case CodeEditorBreakpointVisualState.Conditional:
            {
                dc.FillCircle(new Point(cx, cy), radius, s_breakpointRed);
                var barHalfW = radius * 0.52f;
                var barH = MathF.Max(1.1f, radius * 0.24f);
                var barGap = MathF.Max(1.2f, radius * 0.28f);
                dc.FillRect(new Rect(cx - barHalfW, cy - barGap - barH * 0.5f, barHalfW * 2f, barH), s_breakpointConditionalSymbol);
                dc.FillRect(new Rect(cx - barHalfW, cy + barGap - barH * 0.5f, barHalfW * 2f, barH), s_breakpointConditionalSymbol);
                break;
            }

            case CodeEditorBreakpointVisualState.Logpoint:
            {
                var d = radius * 1.12f;
                var pb = new PathBuilder();
                pb.MoveTo(cx, cy - d);
                pb.LineTo(cx + d, cy);
                pb.LineTo(cx, cy + d);
                pb.LineTo(cx - d, cy);
                pb.Close();
                dc.FillPath(pb.ToPath(), s_breakpointRed);
                break;
            }
        }
    }

    private static void DrawDebugFrameArrow(DrawingContext dc, float cx, float cy, float cellSize, bool isTopFrame)
    {
        var scale = Math.Clamp(cellSize / 18f, 0.72f, 1.25f);
        var xLeft = cx - 4.5f * scale;
        var xMid = cx + 0.3f * scale;
        var xTip = cx + 6.0f * scale;
        var yShaft = 2.0f * scale;
        var yHead = 4.6f * scale;

        var pb = new PathBuilder();
        pb.MoveTo(xLeft, cy - yShaft);
        pb.LineTo(xMid, cy - yShaft);
        pb.LineTo(xMid, cy - yHead);
        pb.LineTo(xTip, cy);
        pb.LineTo(xMid, cy + yHead);
        pb.LineTo(xMid, cy + yShaft);
        pb.LineTo(xLeft, cy + yShaft);
        pb.Close();

        var path = pb.ToPath();
        var fill = isTopFrame ? s_topFrameArrowFill : s_secondaryFrameArrowFill;
        var outline = isTopFrame ? s_topFrameArrowOutline : s_secondaryFrameArrowOutline;
        dc.FillPath(path, fill);
        dc.StrokePath(path, outline, new Stroke(1f, StrokeCap.Round, StrokeJoin.Round));
    }

    private bool OnGlyphMarginPointerPressed(CodeEditorGutterPointerEvent e)
    {
        var handler = _gutterLineClicked;
        if (handler is null) return false;
        if (Model.IsDisposed()) return false;
        var lineCount = Model.GetLineCount();
        if (e.ModelLineNumber < 1 || e.ModelLineNumber > lineCount) return false;

        var args = new CodeEditorGutterClickEventArgs(
            e.ModelLineNumber,
            e.ViewLineNumber,
            e.Event.Button,
            e.Event.Modifiers);
        handler.Invoke(args);
        return args.Handled;
    }

    private void OnGlyphMarginPointerMoved(CodeEditorGutterPointerEvent? e)
    {
        var nextLine = e is not null && !Model.IsDisposed() && e.ModelLineNumber >= 1 && e.ModelLineNumber <= Model.GetLineCount()
            ? e.ModelLineNumber
            : -1;
        if (_hoveredGlyphModelLine == nextLine) return;
        _hoveredGlyphModelLine = nextLine;
        Gutter.GlyphMargin.Invalidate();
    }
}
