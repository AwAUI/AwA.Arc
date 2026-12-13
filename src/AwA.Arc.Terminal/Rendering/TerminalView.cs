using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Tailwind;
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
/// row caching, box-drawing custom glyphs, cursor shapes, decorations, selection, search highlights,
/// keyboard encoding, and IME composition preview.
/// </summary>
public sealed partial class TerminalView : Component
{
    private readonly State<int> _revision = new(0);
    private readonly State<string?> _localImeText = new((string?)null);
    private readonly Ref<Element> _surfaceRef = new();
    private readonly TerminalRowCache _rowCache = new();
    private ManagedVtBackend? _ownedBackend;
    private ITerminalBackend? _subscribedBackend;
    private bool _selecting;
    private ViewportPoint _dragAnchor;
    private ViewportPoint _lastDragPt;
    private int _lastCols = -1;
    private int _lastRows = -1;
    private int _buildCount;
    private int _paintVersion;
    private readonly Action<DrawingSurfacePaintContext> _drawTerminal;

    internal int BuildCount => _buildCount;

    public TerminalView()
    {
        _drawTerminal = PaintTerminalSurface;
    }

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
    public Action<byte[]>? OnData { get; set; }
    public Action<string>? OnTitleChanged { get; set; }
    public Action? OnBell { get; set; }
    public Action<string>? OnLinkClick { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    public TerminalRowCache RowCache => _rowCache;

    public ITerminalBackend ActiveBackend => Backend ?? (_ownedBackend ??= new ManagedVtBackend());

    public CellMetrics Metrics => CellMetrics.FromFont(FontSize, LineHeight);

    protected override void OnUnmount()
    {
        Unsubscribe();
        _ownedBackend?.Dispose();
        _ownedBackend = null;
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

    /// <summary>Updates the active IME preedit composition string.</summary>
    public void UpdateImeComposition(string? preedit)
    {
        _localImeText.Value = preedit;
    }

    /// <summary>Commits IME text directly into the terminal input stream.</summary>
    public byte[] CommitImeText(string text)
    {
        if (string.IsNullOrEmpty(text)) return [];
        _localImeText.Value = null;
        var bytes = System.Text.Encoding.UTF8.GetBytes(text);
        OnData?.Invoke(bytes);
        _revision.Value = _revision.Peek() + 1;
        return bytes;
    }

    private void SyncSubscription(ITerminalBackend backend)
    {
        if (ReferenceEquals(_subscribedBackend, backend)) return;
        Unsubscribe();
        _subscribedBackend = backend;
        backend.FrameChanged += OnBackendFrameChanged;
        backend.TitleChanged += OnBackendTitleChanged;
        backend.Bell += OnBackendBell;
    }

    private void Unsubscribe()
    {
        if (_subscribedBackend is not null)
        {
            _subscribedBackend.FrameChanged -= OnBackendFrameChanged;
            _subscribedBackend.TitleChanged -= OnBackendTitleChanged;
            _subscribedBackend.Bell -= OnBackendBell;
            _subscribedBackend = null;
        }
    }

    private void OnBackendFrameChanged(object? sender, EventArgs e)
    {
        if (_surfaceRef.Current is DrawingSurfaceElement surf
            && _subscribedBackend is { } b
            && b.Columns == _lastCols
            && b.Rows == _lastRows)
        {
            surf.InvalidatePaint();
            return;
        }
        _revision.Value = _revision.Peek() + 1;
    }

    private void PaintTerminalSurface(DrawingSurfacePaintContext ctx)
    {
        var backend = ActiveBackend;
        var metrics = Metrics;
        float pad = Math.Clamp(Padding, 0f, 32f);
        var frame = backend.CaptureFrame();
        string? imeText = _localImeText.Peek() ?? ImeCompositionText;
        DrawTerminal(
            ctx.DrawingContext, ctx.ContentBox, frame, metrics, pad, _rowCache, BoldIsBright, MinimumContrastRatio,
            CustomGlyphs, IsFocused, UnfocusedCursorStyle, MathF.Max(1f, CursorBarWidth), CursorTextColor,
            HoveredLink, LinkForeground, imeText);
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
        float width = Math.Clamp(Width, 160f, 2400f);
        float height = Math.Clamp(Height, 80f, 1600f);

        var surface = new DrawingSurface(_drawTerminal)
        {
            Ref = _surfaceRef,
            Width = width,
            Height = height,
            PaintVersion = _paintVersion,
            Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: {1:0.##}px;", width, height),
            Class = "block cursor-text select-none",
            OnPointerDown = e => OnSurfacePointerDown(e, backend, metrics, pad),
            OnPointerMove = e => OnSurfacePointerMove(e, backend, metrics, pad),
            OnPointerUp = _ => _selecting = false,
            OnPointerCancel = _ => _selecting = false,
            OnKeyDown = e => OnSurfaceKeyDown(e),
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
        root.Class = TailwindMerge.Cn("inline-flex flex-col overflow-hidden rounded-panel border border-border shadow-resting", root.Class.Text, Class);
        return root;
    }

    private ViewportPoint HitTestCell(PointerEvent e, CellMetrics metrics, float pad, ITerminalBackend backend)
    {
        float lx = e.Position.X;
        float ly = e.Position.Y;
        if (_surfaceRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
            lx -= rect.Left;
            ly -= rect.Top;
        }
        int col = Math.Clamp((int)((lx - pad) / metrics.CellWidth), 0, Math.Max(0, backend.Columns - 1));
        int row = Math.Clamp((int)((ly - pad) / metrics.CellHeight), 0, Math.Max(0, backend.Rows - 1));
        return new ViewportPoint(col, row);
    }

    private void OnSurfacePointerDown(PointerEvent e, ITerminalBackend backend, CellMetrics metrics, float pad)
    {
        var pt = HitTestCell(e, metrics, pad, backend);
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

        _selecting = true;
        _dragAnchor = pt;
        _lastDragPt = pt;
        backend.ClearSelection();
    }

    private void OnSurfacePointerMove(PointerEvent e, ITerminalBackend backend, CellMetrics metrics, float pad)
    {
        if (!_selecting) return;
        var pt = HitTestCell(e, metrics, pad, backend);
        if (pt == _lastDragPt) return;
        _lastDragPt = pt;
        backend.Select(SelectionRequest.Range(_dragAnchor, pt));
    }

    private void OnSurfaceKeyDown(KeyEvent e)
    {
        var mods = TerminalKeyModifiers.None;
        if ((e.Modifiers & KeyModifiers.Shift) != 0) mods |= TerminalKeyModifiers.Shift;
        if ((e.Modifiers & KeyModifiers.Alt) != 0) mods |= TerminalKeyModifiers.Alt;
        if ((e.Modifiers & KeyModifiers.Control) != 0) mods |= TerminalKeyModifiers.Control;
        if ((e.Modifiers & KeyModifiers.Meta) != 0) mods |= TerminalKeyModifiers.Meta;
        HandleKeyInput(new TerminalKeyEvent(e.Key, mods, e.Text));
    }

    private static Color ToColor(TerminalRgb rgb, float alpha = 1f)
        => new(rgb.R / 255f, rgb.G / 255f, rgb.B / 255f, alpha);

    private static void DrawTerminal(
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
        string? imeCompositionText)
    {
        var palette = frame.Palette;
        dc.FillRect(bounds, ToColor(palette.Background));

        float ox = bounds.Left + pad;
        float oy = bounds.Top + pad;
        float cw = metrics.CellWidth;
        float ch = metrics.CellHeight;

        // 1. Background runs + glyph pass
        for (int r = 0; r < frame.Rows.Length; r++)
        {
            float rowY = oy + r * ch;
            if (rowY > bounds.Bottom) break;

            var row = frame.Rows[r];
            var cached = rowCache.GetOrBuild(row, palette, boldIsBright, minContrast);

            foreach (var run in cached.Runs)
            {
                float runX = ox + run.StartCol * cw;
                float runW = run.SpanCols * cw;

                if (run.HasCustomBackground)
                {
                    dc.FillRect(new Rect(runX, rowY, runW, ch), ToColor(run.Background));
                }

                // Decorations: underline / strikethrough / overline
                if (run.Underline != UnderlineStyle.None)
                {
                    DrawUnderline(dc, runX, rowY + metrics.UnderlineY, runW, run.Underline, ToColor(run.UnderlineColor), metrics.StrokeThickness);
                }

                if ((run.Flags & StyleFlags.Strikethrough) != 0)
                {
                    dc.DrawLine(
                        new Point(runX, rowY + metrics.StrikethroughY),
                        new Point(runX + runW, rowY + metrics.StrikethroughY),
                        ToColor(run.Foreground),
                        new Stroke(metrics.StrokeThickness));
                }

                if ((run.Flags & StyleFlags.Overline) != 0)
                {
                    dc.DrawLine(
                        new Point(runX, rowY + 1f),
                        new Point(runX + runW, rowY + 1f),
                        ToColor(run.Foreground),
                        new Stroke(metrics.StrokeThickness));
                }

                if ((run.Flags & StyleFlags.Invisible) != 0) continue;

                Color fg = ToColor(run.Foreground);
                bool bold = (run.Flags & StyleFlags.Bold) != 0;
                bool italic = (run.Flags & StyleFlags.Italic) != 0;

                int endCol = Math.Min(row.Cells.Length, run.StartCol + run.SpanCols);
                for (int c = run.StartCol; c < endCol; c++)
                {
                    ulong cell = row.Cells[c];
                    var widthKind = TCell.Width(cell);
                    if (widthKind == CellWidth.SpacerTail) continue;
                    uint cp = TCell.Codepoint(cell);
                    if (cp <= 0x20) continue;

                    float cellW = widthKind == CellWidth.Wide ? cw * 2f : cw;
                    var cellRect = new Rect(ox + c * cw, rowY, cellW, ch);

                    if (customGlyphs && TerminalUnicode.IsBoxOrBlockGlyph(cp) &&
                        TerminalBuiltInGlyphs.TryDrawCustomGlyph(dc, cp, cellRect, fg, metrics.StrokeThickness))
                    {
                        continue;
                    }

                    TerminalBuiltInGlyphs.DrawFallbackGlyph(dc, cp, cellRect, fg, bold, italic);
                }
            }
        }

        // 2. Search highlights
        if (frame.Search is { } search)
        {
            var matchColor = new Color(0.95f, 0.78f, 0.22f, 0.32f);
            foreach (var span in search.Matches)
            {
                var rect = new Rect(ox + span.StartColumn * cw, oy + span.Row * ch, (span.EndColumn - span.StartColumn + 1) * cw, ch);
                dc.FillRect(rect, matchColor);
            }

            var activeColor = new Color(0.98f, 0.52f, 0.16f, 0.55f);
            foreach (var span in search.Selected)
            {
                var rect = new Rect(ox + span.StartColumn * cw, oy + span.Row * ch, (span.EndColumn - span.StartColumn + 1) * cw, ch);
                dc.FillRect(rect, activeColor);
            }
        }

        // 3. Selection overlay
        if (frame.Selection.Length > 0)
        {
            var selColor = ToColor(palette.SelectionBackground, 0.38f);
            foreach (var span in frame.Selection)
            {
                var rect = new Rect(ox + span.StartColumn * cw, oy + span.Row * ch, (span.EndColumn - span.StartColumn + 1) * cw, ch);
                dc.FillRect(rect, selColor);
            }
        }

        // 4. Hovered link underlines
        if (hoveredLink is { Count: > 0 })
        {
            var linkColor = linkForeground ?? ToColor(palette.Colors[12]);
            foreach (var span in hoveredLink)
            {
                float lx = ox + span.StartColumn * cw;
                float lw = (span.EndColumn - span.StartColumn + 1) * cw;
                dc.DrawLine(new Point(lx, oy + span.Row * ch + metrics.UnderlineY), new Point(lx + lw, oy + span.Row * ch + metrics.UnderlineY), linkColor, new Stroke(metrics.StrokeThickness));
            }
        }

        // 5. Cursor
        if (frame.Cursor.Visible)
        {
            var cursorColor = ToColor(palette.Cursor);
            var cellRect = new Rect(ox + frame.Cursor.Column * cw, oy + frame.Cursor.Row * ch, cw, ch);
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
                        dc.FillRect(new Rect(cellRect.Left, cellRect.Bottom - MathF.Max(2f, metrics.StrokeThickness * 1.5f), cw, MathF.Max(2f, metrics.StrokeThickness * 1.5f)), cursorColor);
                        break;
                    default:
                        dc.FillRect(cellRect, cursorColor);
                        if ((uint)frame.Cursor.Row < (uint)frame.Rows.Length && (uint)frame.Cursor.Column < (uint)frame.Rows[frame.Cursor.Row].Cells.Length)
                        {
                            uint underCp = TCell.Codepoint(frame.Rows[frame.Cursor.Row].Cells[frame.Cursor.Column]);
                            if (underCp > 0x20)
                            {
                                var textCol = cursorTextColor ?? ToColor(palette.Background);
                                TerminalBuiltInGlyphs.DrawFallbackGlyph(dc, underCp, cellRect, textCol, false, false);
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
            float iw = MathF.Max(cw * 2f, imeCompositionText.Length * cw + 6f);
            var imeRect = new Rect(ix, iy, iw, ch);
            dc.FillRect(imeRect, ToColor(palette.Colors[4], 0.92f));
            dc.DrawLine(new Point(imeRect.Left, imeRect.Bottom - 1f), new Point(imeRect.Right, imeRect.Bottom - 1f), ToColor(palette.Foreground), new Stroke(1.5f));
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

    private static void DrawUnderline(DrawingContext dc, float x, float y, float width, UnderlineStyle style, Color color, float thickness)
    {
        var stroke = new Stroke(thickness);
        switch (style)
        {
            case UnderlineStyle.Double:
                dc.DrawLine(new Point(x, y - 1f), new Point(x + width, y - 1f), color, stroke);
                dc.DrawLine(new Point(x, y + 1.5f), new Point(x + width, y + 1.5f), color, stroke);
                break;
            case UnderlineStyle.Curly:
            {
                float step = 3f;
                for (float px = x; px < x + width; px += step)
                {
                    float next = MathF.Min(x + width, px + step);
                    float y0 = ((int)((px - x) / step) % 2 == 0) ? y - 1.2f : y + 1.2f;
                    float y1 = ((int)((px - x) / step) % 2 == 0) ? y + 1.2f : y - 1.2f;
                    dc.DrawLine(new Point(px, y0), new Point(next, y1), color, stroke);
                }
                break;
            }
            case UnderlineStyle.Dotted:
                for (float px = x; px < x + width; px += 3f)
                {
                    dc.FillRect(new Rect(px, y - 0.5f, 1.5f, thickness), color);
                }
                break;
            case UnderlineStyle.Dashed:
                for (float px = x; px < x + width; px += 6f)
                {
                    dc.DrawLine(new Point(px, y), new Point(MathF.Min(x + width, px + 3.5f), y), color, stroke);
                }
                break;
            default:
                dc.DrawLine(new Point(x, y), new Point(x + width, y), color, stroke);
                break;
        }
    }
}
