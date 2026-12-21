using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Generic 2D category matrix <see cref="Heatmap"/> supporting arbitrary X×Y labels, dense or sparse numeric values
/// with explicit missing-value handling, sequential / diverging / OKLCH theme color scales, contrast-aware optional
/// cell value labels, interactive color-scale legend band filtering, hover/focus tooltip (<see cref="FormatTooltip"/>),
/// selection callbacks, full keyboard grid navigation, WAI-ARIA semantics, Light/Dark reactivity, and standalone
/// SVG / pure-C# PNG export via <see cref="IChartExportable"/>.
/// </summary>
public sealed partial class Heatmap : Component, IChartExportable
{
    private readonly State<int?> _pinnedBandState = new((int?)null);
    private readonly Ref<Element> _surfaceRef = new();
    private readonly HeatmapRenderer _renderer = new();

    private HeatmapModel _model = HeatmapModel.Build(null, null, null, null);
    private Color[] _stops = [];
    private HeatmapRenderer.MatrixLayout _layout;
    private float _surfaceWidth = 560f;
    private int _paintVersion;

    // Plain-field interaction state (zero Build/AW1005 mutations!)
    private (int Row, int Column)? _hoverCell;
    private (int Row, int Column)? _focusCell;
    private (int Row, int Column)? _selectedCell;
    private (int Row, int Column)? _lastControlledSelected;
    private bool _gridFocused;
    private bool _keyboardFocus;
    private int? _hoverBand;
    private int? _pinnedBand;
    private bool _tipOpen;
    private double _tipX;
    private double _tipY;
    private string? _tipPrimary;
    private string? _tipSecondary;
    private string? _reading;

    private bool _initialized;
    private int _lastDataSig;
    private int _lastPaletteSig;

    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private Action<Rect, float>? _boxChangedDelegate;

    // ---- Public API ----

    /// <summary>Optional card heading rendered above the heatmap.</summary>
    public string? Title { get; set; }

    /// <summary>Optional subtitle rendered beneath <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Accessible name for the grid (falls back to <see cref="Title"/> or "Heatmap").</summary>
    public string? Label { get; set; }

    /// <summary>Column (X-axis) category labels.</summary>
    public IReadOnlyList<string> XLabels { get; set; } = Array.Empty<string>();

    /// <summary>Row (Y-axis) category labels.</summary>
    public IReadOnlyList<string> YLabels { get; set; } = Array.Empty<string>();

    /// <summary>Optional dense 2D matrix values (<c>Values[row][col]</c>); null/NaN represent missing values.</summary>
    public IReadOnlyList<IReadOnlyList<double?>>? Values { get; set; }

    /// <summary>Optional sparse matrix entries; overlays <see cref="Values"/> when both are supplied.</summary>
    public IReadOnlyList<HeatmapCell>? Cells { get; set; }

    /// <summary>Color scale mode (Sequential, Diverging, or OKLCH ThemePalette).</summary>
    public HeatmapColorScale ColorScale { get; set; } = HeatmapColorScale.Sequential;

    /// <summary>Optional custom color stops (length >= 2 overrides the preset scale stops).</summary>
    public IReadOnlyList<Color>? Palette { get; set; }

    /// <summary>Optional low-end color override.</summary>
    public Color? LowColor { get; set; }

    /// <summary>Optional midpoint color override (used by <see cref="HeatmapColorScale.Diverging"/>).</summary>
    public Color? MidColor { get; set; }

    /// <summary>Optional high-end color override.</summary>
    public Color? HighColor { get; set; }

    /// <summary>Optional fill color for missing (null/NaN) cells.</summary>
    public Color? MissingColor { get; set; }

    /// <summary>Optional explicit lower bound for the color domain.</summary>
    public double? MinValue { get; set; }

    /// <summary>Optional explicit upper bound for the color domain.</summary>
    public double? MaxValue { get; set; }

    /// <summary>Optional midpoint value for <see cref="HeatmapColorScale.Diverging"/>.</summary>
    public double? CenterValue { get; set; }

    /// <summary>Displays formatted value labels inside each cell using contrast-aware ink (default false).</summary>
    public bool ShowCellValues { get; set; }

    /// <summary>Shows X-axis column labels above the matrix (default true).</summary>
    public bool ShowColumnLabels { get; set; } = true;

    /// <summary>Shows Y-axis row labels left of the matrix (default true).</summary>
    public bool ShowRowLabels { get; set; } = true;

    /// <summary>Shows the interactive color-scale legend range bar below the matrix (default true).</summary>
    public bool ShowLegend { get; set; } = true;

    /// <summary>Shows the hover/focus tooltip readout card (default true).</summary>
    public bool ShowTooltip { get; set; } = true;

    /// <summary>Optional card frame wrapper; defaults to true when Title or Description is set.</summary>
    public bool? ShowCard { get; set; }

    /// <summary>Optional fixed width in logical pixels (0 fills container width).</summary>
    public float Width { get; set; }

    /// <summary>Target height of each matrix cell in logical pixels (default 36).</summary>
    public float CellHeight { get; set; } = 36f;

    /// <summary>Spacing between adjacent cells in logical pixels (default 2).</summary>
    public float CellGap { get; set; } = 2f;

    /// <summary>Corner radius of matrix cells in logical pixels (default 4).</summary>
    public float CellRadius { get; set; } = 4f;

    /// <summary>Text displayed when a matrix has no rows or columns.</summary>
    public string EmptyLabel { get; set; } = "No data";

    /// <summary>Label shown for missing (null/NaN) cells in tooltips and announcements.</summary>
    public string MissingValueLabel { get; set; } = "No data";

    /// <summary>Optional custom numeric formatter for cell labels and legend ticks.</summary>
    public Func<double, string>? FormatValue { get; set; }

    /// <summary>Optional custom tooltip formatter receiving <see cref="HeatmapCellInfo"/>.</summary>
    public Func<HeatmapCellInfo, string>? FormatTooltip { get; set; }

    /// <summary>Optional controlled selected cell coordinate.</summary>
    public (int Row, int Column)? SelectedCell { get; set; }

    /// <summary>Raised when a user selects a cell via click, Enter, or Space.</summary>
    public Action<HeatmapCellInfo>? OnCellSelected { get; set; }

    /// <summary>Raised when the hovered/focused cell changes (null when cleared).</summary>
    public Action<HeatmapCellInfo?>? OnCellHovered { get; set; }

    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Computed & inspection surface ----

    public HeatmapModel Model => _model;
    public (int Row, int Column)? CurrentSelectedCell => _selectedCell;
    public (int Row, int Column)? HoveredCell => _hoverCell;
    public (int Row, int Column)? FocusedCell => _focusCell;
    public int? PinnedBand => _pinnedBand;
    public int? HighlightedBand => _hoverBand ?? _pinnedBand;
    public bool IsTooltipOpen => _tipOpen && ShowTooltip;
    public string? TooltipPrimary => _tipPrimary;
    public string? TooltipSecondary => _tipSecondary;
    public string? Reading => _reading;
    internal Color[] CurrentStops => _stops;
    internal HeatmapRenderer.MatrixLayout CurrentLayout => _layout;

    private string EffectiveLabel => !string.IsNullOrEmpty(Label) ? Label! : (!string.IsNullOrEmpty(Title) ? Title! : "Heatmap");

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        SyncModelAndPalette(tokens);

        float width = Width > 0f ? MathF.Max(140f, Width) : MathF.Max(160f, _surfaceWidth);
        _layout = _renderer.ComputeLayout(_model, width, CellHeight, CellGap, ShowRowLabels, ShowColumnLabels, tokens);

        if (!ShowTooltip && _tipOpen)
        {
            _tipOpen = false;
        }

        _drawDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnBoxChanged;

        var surface = new DrawingSurface(_drawDelegate)
        {
            Ref = _surfaceRef,
            Height = _layout.SurfaceHeight,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            OnContentBoxChanged = _boxChangedDelegate,
            TabIndex = _model.Rows > 0 && _model.Columns > 0 ? 0 : null,
            Class = "block w-full select-none cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-[6px]",
            Style = Width > 0f
                ? FormattableString.Invariant($"width: {width:0.##}px; height: {_layout.SurfaceHeight:0.##}px;")
                : FormattableString.Invariant($"width: 100%; height: {_layout.SurfaceHeight:0.##}px;"),
            OnPointerMove = OnPointerMove,
            OnPointerDown = OnPointerDown,
            OnPointerLeave = OnPointerLeave,
            OnKeyDown = OnKeyDown,
            OnFocus = OnFocus,
            OnBlur = OnBlur,
        };
        if (Width > 0f) surface.Width = width;
        surface.Attributes["data-slot"] = "arc-heatmap-surface";
        surface.Attributes["role"] = "grid";
        surface.Attributes["aria-label"] = EffectiveLabel;
        surface.Attributes["aria-rowcount"] = _model.Rows.ToString(CultureInfo.InvariantCulture);
        surface.Attributes["aria-colcount"] = _model.Columns.ToString(CultureInfo.InvariantCulture);
        surface.Attributes["aria-description"] = "Arrow keys navigate cells, Home and End move across the row, Enter selects.";

        var children = new NodeList(3);

        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var header = new Div { Class = "flex flex-col gap-0.5 mb-3" };
            if (!string.IsNullOrEmpty(Title))
            {
                header.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            }
            if (!string.IsNullOrEmpty(Description))
            {
                header.Children.Add(new UIText(Description) { Class = "text-xs text-muted" });
            }
            children.Add(header);
        }

        children.Add(surface);

        if (ShowLegend && _model.Rows > 0 && _model.Columns > 0)
        {
            children.Add(BuildLegendBar(tokens));
        }

        bool useCard = ShowCard ?? (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description));
        string baseClass = useCard
            ? "flex w-full flex-col rounded-panel border border-border bg-surface p-4 shadow-resting text-foreground"
            : "flex w-full flex-col text-foreground";

        var root = ArcParts.Style(new Div { Children = children }, "arc-heatmap", baseClass, Class, Rest);
        root.Attributes["data-scale"] = ColorScale.ToString().ToLowerInvariant();
        if (_pinnedBandState.Value is { } pb)
        {
            root.Attributes["data-pinned-band"] = pb.ToString(CultureInfo.InvariantCulture);
        }
        return root;
    }

    private Node BuildLegendBar(ArcDesignTokens tokens)
    {
        int? pinned = _pinnedBandState.Value;
        var bandButtons = new NodeList(HeatmapMath.BandCount);
        for (int b = 0; b < HeatmapMath.BandCount; b++)
        {
            int band = b;
            double loNorm = (double)b / HeatmapMath.BandCount;
            double hiNorm = (double)(b + 1) / HeatmapMath.BandCount;
            double midNorm = (loNorm + hiNorm) * 0.5;
            Color swatch = HeatmapMath.SampleStops(_stops, midNorm);
            bool isPinned = pinned == b;
            string rangeText = FormatBandRange(loNorm, hiNorm);

            var btn = new UIButton
            {
                Class = ArcParts.Cn(
                    "h-3 flex-1 cursor-pointer border-0 p-0 transition-transform outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    b == 0 ? "rounded-l-pill" : null,
                    b == HeatmapMath.BandCount - 1 ? "rounded-r-pill" : null,
                    isPinned ? "ring-1 ring-foreground" : null),
                Style = $"background-color: {ArcChartExporter.ToHex(swatch)};",
                OnPointerEnter = _ => SetHoverBand(band),
                OnPointerLeave = _ => SetHoverBand(null),
                OnClick = _ => TogglePinBand(band),
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-heatmap-legend-band";
            btn.Attributes["data-band"] = b.ToString(CultureInfo.InvariantCulture);
            btn.Attributes["aria-label"] = $"Range {rangeText}";
            btn.Attributes["aria-pressed"] = isPinned ? "true" : "false";
            bandButtons.Add(btn);
        }

        var ticks = new NodeList(3);
        ticks.Add(new UIText(HeatmapMath.FormatValue(_model.Min, FormatValue)) { Class = "text-[11px] text-muted tabular-nums" });
        if (ColorScale == HeatmapColorScale.Diverging)
        {
            ticks.Add(new UIText(HeatmapMath.FormatValue(_model.Center, FormatValue)) { Class = "text-[11px] text-muted tabular-nums" });
        }
        ticks.Add(new UIText(HeatmapMath.FormatValue(_model.Max, FormatValue)) { Class = "text-[11px] text-muted tabular-nums" });

        var legend = new Div
        {
            Class = "mt-3 flex flex-col gap-1 select-none",
            Children =
            [
                new Div
                {
                    Class = "flex w-full max-w-[280px] items-center gap-0.5",
                    Children = bandButtons,
                },
                new Div
                {
                    Class = "flex w-full max-w-[280px] items-center justify-between",
                    Children = ticks,
                },
            ],
        };
        legend.Attributes["data-slot"] = "arc-heatmap-legend";
        legend.Attributes["role"] = "group";
        legend.Attributes["aria-label"] = "Color scale legend";
        return legend;
    }

    private string FormatBandRange(double loNorm, double hiNorm)
    {
        double lo = Denormalize(loNorm);
        double hi = Denormalize(hiNorm);
        return $"{HeatmapMath.FormatValue(lo, FormatValue)} to {HeatmapMath.FormatValue(hi, FormatValue)}";
    }

    private double Denormalize(double norm)
    {
        if (ColorScale == HeatmapColorScale.Diverging)
        {
            return norm <= 0.5
                ? _model.Min + (_model.Center - _model.Min) * (norm * 2.0)
                : _model.Center + (_model.Max - _model.Center) * ((norm - 0.5) * 2.0);
        }
        return _model.Min + (_model.Max - _model.Min) * norm;
    }

    private void SyncModelAndPalette(ArcDesignTokens tokens)
    {
        int pSig = ComputePaletteSig(tokens);
        bool paletteChanged = !_initialized || pSig != _lastPaletteSig;
        if (paletteChanged)
        {
            _lastPaletteSig = pSig;
            _stops = HeatmapMath.BuildStops(tokens, ColorScale, Palette, LowColor, MidColor, HighColor);
            _paintVersion++;
        }

        int dSig = ComputeDataSig();
        bool dataChanged = !_initialized || dSig != _lastDataSig;
        if (dataChanged)
        {
            _lastDataSig = dSig;
            _model = HeatmapModel.Build(XLabels, YLabels, Values, Cells, ColorScale, MinValue, MaxValue, CenterValue);
            _paintVersion++;
            if (_hoverCell is { } hc && ((uint)hc.Row >= (uint)_model.Rows || (uint)hc.Column >= (uint)_model.Columns))
            {
                _hoverCell = null;
                _tipOpen = false;
            }
            if (_focusCell is { } fc && ((uint)fc.Row >= (uint)_model.Rows || (uint)fc.Column >= (uint)_model.Columns))
            {
                _focusCell = null;
            }
        }

        if (SelectedCell != _lastControlledSelected)
        {
            _lastControlledSelected = SelectedCell;
            _selectedCell = SelectedCell;
            _paintVersion++;
        }

        _initialized = true;
    }

    private int ComputePaletteSig(ArcDesignTokens tokens)
    {
        var hc = new HashCode();
        hc.Add(tokens.IsDark);
        hc.Add(tokens.Surface);
        hc.Add(tokens.SurfaceMuted);
        hc.Add(tokens.Foreground);
        hc.Add(tokens.Accent);
        hc.Add(tokens.Danger);
        hc.Add(tokens.Series1);
        hc.Add(tokens.Series2);
        hc.Add(tokens.Series3);
        hc.Add(tokens.Series4);
        hc.Add(ColorScale);
        hc.Add(LowColor);
        hc.Add(MidColor);
        hc.Add(HighColor);
        hc.Add(MissingColor);
        if (Palette is not null)
        {
            hc.Add(Palette.Count);
            for (int i = 0; i < Palette.Count; i++) hc.Add(Palette[i]);
        }
        return hc.ToHashCode();
    }

    private int ComputeDataSig()
    {
        var hc = new HashCode();
        hc.Add(ColorScale);
        hc.Add(MinValue);
        hc.Add(MaxValue);
        hc.Add(CenterValue);
        hc.Add(XLabels.Count);
        for (int i = 0; i < XLabels.Count; i++) hc.Add(XLabels[i], StringComparer.Ordinal);
        hc.Add(YLabels.Count);
        for (int i = 0; i < YLabels.Count; i++) hc.Add(YLabels[i], StringComparer.Ordinal);
        if (Values is not null)
        {
            hc.Add(Values.Count);
            for (int r = 0; r < Values.Count; r++)
            {
                var row = Values[r];
                if (row is null) { hc.Add(-1); continue; }
                hc.Add(row.Count);
                for (int c = 0; c < row.Count; c++) hc.Add(row[c]);
            }
        }
        if (Cells is not null)
        {
            hc.Add(Cells.Count);
            for (int i = 0; i < Cells.Count; i++)
            {
                var cell = Cells[i];
                if (cell is null) continue;
                hc.Add(cell.Row);
                hc.Add(cell.Column);
                hc.Add(cell.Value);
                hc.Add(cell.Label, StringComparer.Ordinal);
            }
        }
        return hc.ToHashCode();
    }

    // ---- Interaction handlers (zero Build overhead for hover/focus) ----

    private void OnBoxChanged(Rect box, float scale)
    {
        if (box.Width > 1f && MathF.Abs(box.Width - _surfaceWidth) > 0.5f)
        {
            _surfaceWidth = box.Width;
            _layout = _renderer.ComputeLayout(_model, _surfaceWidth, CellHeight, CellGap, ShowRowLabels, ShowColumnLabels, ArcThemeManager.PeekTokens());
            InvalidateSurface();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        if (ctx.ContentBox.Width > 1f && MathF.Abs(ctx.ContentBox.Width - _surfaceWidth) > 0.5f)
        {
            _surfaceWidth = ctx.ContentBox.Width;
            _layout = _renderer.ComputeLayout(_model, _surfaceWidth, CellHeight, CellGap, ShowRowLabels, ShowColumnLabels, tokens);
        }

        var missing = MissingColor ?? Oklch.MixOklab(tokens.Surface, tokens.SurfaceMuted, 0.85);
        var state = new HeatmapRenderer.PaintState
        {
            Tokens = tokens,
            Model = _model,
            Layout = _layout,
            Stops = _stops,
            MissingColor = missing,
            CellRadius = CellRadius,
            ShowRowLabels = ShowRowLabels,
            ShowColumnLabels = ShowColumnLabels,
            ShowCellValues = ShowCellValues,
            ValueFormatter = FormatValue,
            HighlightBand = HighlightedBand,
            HoverCell = _hoverCell,
            FocusCell = _focusCell,
            SelectedCell = _selectedCell,
            ShowKeyboardFocus = _gridFocused && _keyboardFocus,
            ShowTooltip = ShowTooltip,
            TooltipOpacity = _tipOpen ? 1.0 : 0.0,
            TooltipX = _tipX,
            TooltipY = _tipY,
            TooltipPrimary = _tipPrimary,
            TooltipSecondary = _tipSecondary,
            EmptyLabel = EmptyLabel,
        };
        _renderer.Paint(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, in state);
    }

    private Point ToLocal(PointerEvent e)
    {
        if (_surfaceRef.Current is { } el)
        {
            var box = el.GetBoundingClientRect();
            if (box.Width > 0f) return new Point(e.Position.X - box.X, e.Position.Y - box.Y);
        }
        return e.Position;
    }

    public (int Row, int Column)? HitTestLocal(Point local)
    {
        if (_model.Rows == 0 || _model.Columns == 0) return null;
        float relX = local.X - _layout.GridLeft;
        float relY = local.Y - _layout.GridTop;
        if (relX < 0f || relY < 0f || relX > _layout.GridWidth || relY > _layout.GridHeight) return null;

        float stepX = _layout.CellWidth + _layout.CellGap;
        float stepY = _layout.CellHeight + _layout.CellGap;
        int col = (int)MathF.Floor(relX / stepX);
        int row = (int)MathF.Floor(relY / stepY);
        if ((uint)col >= (uint)_model.Columns || (uint)row >= (uint)_model.Rows) return null;

        float withinX = relX - col * stepX;
        float withinY = relY - row * stepY;
        if (withinX > _layout.CellWidth || withinY > _layout.CellHeight) return null;
        return (row, col);
    }

    private void OnPointerMove(PointerEvent e)
    {
        var hit = HitTestLocal(ToLocal(e));
        if (hit == _hoverCell) return;
        _hoverCell = hit;
        if (hit is { } c)
        {
            UpdateTooltipFor(c.Row, c.Column);
            OnCellHovered?.Invoke(_model.GetCellInfo(c.Row, c.Column));
        }
        else
        {
            _tipOpen = false;
            _reading = null;
            OnCellHovered?.Invoke(null);
        }
        InvalidateSurface();
    }

    private void OnPointerDown(PointerEvent e)
    {
        _keyboardFocus = false;
        var hit = HitTestLocal(ToLocal(e));
        if (hit is { } c)
        {
            SelectCell(c.Row, c.Column);
        }
    }

    private void OnPointerLeave(PointerEvent e)
    {
        if (_hoverCell is not null || _tipOpen)
        {
            _hoverCell = null;
            _tipOpen = false;
            OnCellHovered?.Invoke(null);
            InvalidateSurface();
        }
    }

    private void OnFocus(FocusEvent e)
    {
        _gridFocused = true;
        _keyboardFocus = true;
        if (_model.Rows > 0 && _model.Columns > 0)
        {
            _focusCell ??= _selectedCell ?? (0, 0);
            if (_focusCell is { } fc)
            {
                UpdateTooltipFor(fc.Row, fc.Column);
            }
        }
        InvalidateSurface();
    }

    private void OnBlur(FocusEvent e)
    {
        _gridFocused = false;
        _keyboardFocus = false;
        _tipOpen = false;
        InvalidateSurface();
    }

    private void OnKeyDown(KeyEvent e)
    {
        if (_model.Rows == 0 || _model.Columns == 0) return;

        var cur = _focusCell ?? _selectedCell ?? (0, 0);
        int r = Math.Clamp(cur.Row, 0, _model.Rows - 1);
        int c = Math.Clamp(cur.Column, 0, _model.Columns - 1);
        bool moved = false;

        switch (e.Key)
        {
            case "ArrowLeft": c = Math.Max(0, c - 1); moved = true; break;
            case "ArrowRight": c = Math.Min(_model.Columns - 1, c + 1); moved = true; break;
            case "ArrowUp": r = Math.Max(0, r - 1); moved = true; break;
            case "ArrowDown": r = Math.Min(_model.Rows - 1, r + 1); moved = true; break;
            case "Home":
                if (e.Modifiers.HasFlag(KeyModifiers.Control) || e.Modifiers.HasFlag(KeyModifiers.Meta)) { r = 0; c = 0; }
                else { c = 0; }
                moved = true;
                break;
            case "End":
                if (e.Modifiers.HasFlag(KeyModifiers.Control) || e.Modifiers.HasFlag(KeyModifiers.Meta)) { r = _model.Rows - 1; c = _model.Columns - 1; }
                else { c = _model.Columns - 1; }
                moved = true;
                break;
            case "PageUp": r = Math.Max(0, r - 5); moved = true; break;
            case "PageDown": r = Math.Min(_model.Rows - 1, r + 5); moved = true; break;
            case "Enter":
            case " ":
                e.PreventDefault();
                SelectCell(r, c);
                return;
            case "Escape":
                e.PreventDefault();
                _hoverCell = null;
                _tipOpen = false;
                _hoverBand = null;
                if (_pinnedBand.HasValue)
                {
                    _pinnedBand = null;
                    _pinnedBandState.Value = null;
                }
                InvalidateSurface();
                return;
        }

        if (!moved) return;
        e.PreventDefault();
        _keyboardFocus = true;
        _focusCell = (r, c);
        UpdateTooltipFor(r, c);
        OnCellHovered?.Invoke(_model.GetCellInfo(r, c));
        InvalidateSurface();
    }

    private void SelectCell(int row, int col)
    {
        if ((uint)row >= (uint)_model.Rows || (uint)col >= (uint)_model.Columns) return;
        _selectedCell = (row, col);
        _focusCell = (row, col);
        UpdateTooltipFor(row, col);
        OnCellSelected?.Invoke(_model.GetCellInfo(row, col));
        InvalidateSurface();
    }

    private void UpdateTooltipFor(int row, int col)
    {
        var info = _model.GetCellInfo(row, col);
        var rect = HeatmapRenderer.CellRect(0f, 0f, in _layout, row, col);
        _tipX = rect.X + rect.Width * 0.5f;
        _tipY = rect.Y;

        if (FormatTooltip is { } fmt)
        {
            _tipPrimary = fmt(info);
            _tipSecondary = null;
            _reading = _tipPrimary;
        }
        else
        {
            _tipPrimary = $"{info.RowLabel} · {info.ColumnLabel}";
            _tipSecondary = info.Value is { } v
                ? (info.CustomLabel ?? HeatmapMath.FormatValue(v, FormatValue))
                : MissingValueLabel;
            _reading = $"{info.RowLabel}, {info.ColumnLabel}: {_tipSecondary}";
        }

        _tipOpen = ShowTooltip;
    }

    private void SetHoverBand(int? band)
    {
        if (_hoverBand == band) return;
        _hoverBand = band;
        InvalidateSurface();
    }

    private void TogglePinBand(int band)
    {
        int? next = _pinnedBand == band ? null : band;
        _pinnedBand = next;
        _pinnedBandState.Value = next;
        InvalidateSurface();
    }

    private void InvalidateSurface()
    {
        _paintVersion++;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    // ---- IChartExportable (SVG + Pure-C# PNG) ----

    public string ExportSvg(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        EnsureExportModel(tokens);
        float pad = 20f;
        float headerH = !string.IsNullOrEmpty(Title) ? 26f : 0f;
        float legendH = ShowLegend && _model.Rows > 0 && _model.Columns > 0 ? 34f : 0f;
        float defaultW = MathF.Max(360f, _surfaceWidth + pad * 2f);
        float defaultH = pad * 2f + headerH + _layout.SurfaceHeight + legendH;
        var (w, h) = ArcChartExporter.ResolveSize(width, height, defaultW, defaultH);

        var svg = new ChartSvgWriter(w, h, EffectiveLabel, tokens.Surface, tokens.Border);
        if (!string.IsNullOrEmpty(Title))
        {
            svg.Text(pad, pad + 14f, Title, 14f, tokens.Foreground, "start", 600);
        }

        var plotLayout = _renderer.ComputeLayout(_model, MathF.Max(80f, w - pad * 2f), MathF.Max(18f, (h - pad * 2f - headerH - legendH - 22f) / Math.Max(1, _model.Rows)), CellGap, ShowRowLabels, ShowColumnLabels, tokens);
        float ox = pad;
        float oy = pad + headerH;

        if (_model.Rows == 0 || _model.Columns == 0)
        {
            svg.Text(w * 0.5f, h * 0.5f, EmptyLabel, 13f, tokens.TextMuted, "middle");
            return svg.ToString();
        }

        if (ShowColumnLabels)
        {
            for (int c = 0; c < _model.Columns; c++)
            {
                float cx = ox + plotLayout.GridLeft + c * (plotLayout.CellWidth + plotLayout.CellGap) + plotLayout.CellWidth * 0.5f;
                svg.Text(cx, oy + plotLayout.ColLabelHeight - 10f, _model.XLabels[c], 10f, tokens.TextMuted, "middle");
            }
        }

        Color missing = MissingColor ?? Oklch.MixOklab(tokens.Surface, tokens.SurfaceMuted, 0.85);
        for (int r = 0; r < _model.Rows; r++)
        {
            float cy = oy + plotLayout.GridTop + r * (plotLayout.CellHeight + plotLayout.CellGap);
            if (ShowRowLabels)
            {
                svg.Text(ox + plotLayout.RowLabelWidth - 8f, cy + plotLayout.CellHeight * 0.5f + 3.5f, _model.YLabels[r], 10f, tokens.TextSecondary, "end");
            }
            for (int c = 0; c < _model.Columns; c++)
            {
                float cx = ox + plotLayout.GridLeft + c * (plotLayout.CellWidth + plotLayout.CellGap);
                double? raw = _model.GetValue(r, c);
                Color fill = raw.HasValue ? HeatmapMath.SampleStops(_stops, _model.Normalize(raw.Value)) : missing;
                svg.Rect(cx, cy, plotLayout.CellWidth, plotLayout.CellHeight, fill, CellRadius, Oklch.WithAlpha(tokens.Foreground, 0.08), 0.75f);
                if (ShowCellValues && plotLayout.CellWidth >= 22f && plotLayout.CellHeight >= 16f)
                {
                    string txt = raw.HasValue ? (_model.GetCustomLabel(r, c) ?? HeatmapMath.FormatValue(raw.Value, FormatValue)) : "–";
                    Color ink = raw.HasValue ? HeatmapMath.ContrastInk(fill) : tokens.TextMuted;
                    svg.Text(cx + plotLayout.CellWidth * 0.5f, cy + plotLayout.CellHeight * 0.5f + 3.5f, txt, 10f, ink, "middle", 500, tabular: true);
                }
            }
        }

        if (ShowLegend)
        {
            var gradStops = new (float, Color)[_stops.Length];
            for (int i = 0; i < _stops.Length; i++)
            {
                gradStops[i] = (_stops.Length > 1 ? (float)i / (_stops.Length - 1) : 0f, _stops[i]);
            }
            svg.AddLinearGradient("hm-scale", 0f, 0f, 100f, 0f, gradStops);
            float lx = ox + plotLayout.GridLeft;
            float ly = oy + plotLayout.SurfaceHeight + 10f;
            float lw = MathF.Min(240f, plotLayout.GridWidth);
            svg.RectUrlFill(lx, ly, lw, 10f, "hm-scale", 5f);
            svg.Text(lx, ly + 22f, HeatmapMath.FormatValue(_model.Min, FormatValue), 10f, tokens.TextMuted, "start", tabular: true);
            svg.Text(lx + lw, ly + 22f, HeatmapMath.FormatValue(_model.Max, FormatValue), 10f, tokens.TextMuted, "end", tabular: true);
        }

        return svg.ToString();
    }

    public byte[] ExportPng(int width = 0, int height = 0)
    {
        var tokens = ArcThemeManager.PeekTokens();
        EnsureExportModel(tokens);
        float pad = 20f;
        float headerH = !string.IsNullOrEmpty(Title) ? 24f : 0f;
        float legendH = ShowLegend && _model.Rows > 0 && _model.Columns > 0 ? 32f : 0f;
        float defaultW = MathF.Max(360f, _surfaceWidth + pad * 2f);
        float defaultH = pad * 2f + headerH + _layout.SurfaceHeight + legendH;
        var (w, h) = ArcChartExporter.ResolveSize(width, height, defaultW, defaultH);

        var canvas = new ChartPngRasterizer(w, h, tokens.Surface);
        canvas.StrokeRoundedRect(0.5f, 0.5f, w - 1f, h - 1f, 8f, 1f, tokens.Border);
        if (!string.IsNullOrEmpty(Title))
        {
            canvas.DrawText(Title, pad, pad, tokens.Foreground, scale: 1);
        }

        if (_model.Rows == 0 || _model.Columns == 0)
        {
            canvas.DrawText(EmptyLabel, w * 0.5f, h * 0.5f - 3f, tokens.TextMuted, scale: 1, align: 1);
            return canvas.ToPngBytes();
        }

        var plotLayout = _renderer.ComputeLayout(_model, MathF.Max(80f, w - pad * 2f), MathF.Max(16f, (h - pad * 2f - headerH - legendH - 22f) / Math.Max(1, _model.Rows)), CellGap, ShowRowLabels, ShowColumnLabels, tokens);
        float ox = pad;
        float oy = pad + headerH;
        Color missing = MissingColor ?? Oklch.MixOklab(tokens.Surface, tokens.SurfaceMuted, 0.85);

        if (ShowColumnLabels)
        {
            for (int c = 0; c < _model.Columns; c++)
            {
                float cx = ox + plotLayout.GridLeft + c * (plotLayout.CellWidth + plotLayout.CellGap) + plotLayout.CellWidth * 0.5f;
                canvas.DrawText(_model.XLabels[c], cx, oy + 4f, tokens.TextMuted, scale: 1, align: 1);
            }
        }

        for (int r = 0; r < _model.Rows; r++)
        {
            float cy = oy + plotLayout.GridTop + r * (plotLayout.CellHeight + plotLayout.CellGap);
            if (ShowRowLabels)
            {
                canvas.DrawText(_model.YLabels[r], ox + plotLayout.RowLabelWidth - 8f, cy + plotLayout.CellHeight * 0.5f - 3.5f, tokens.TextSecondary, scale: 1, align: 2);
            }
            for (int c = 0; c < _model.Columns; c++)
            {
                float cx = ox + plotLayout.GridLeft + c * (plotLayout.CellWidth + plotLayout.CellGap);
                double? raw = _model.GetValue(r, c);
                Color fill = raw.HasValue ? HeatmapMath.SampleStops(_stops, _model.Normalize(raw.Value)) : missing;
                canvas.FillRoundedRect(cx, cy, plotLayout.CellWidth, plotLayout.CellHeight, CellRadius, fill);
                if (ShowCellValues && plotLayout.CellWidth >= 24f && plotLayout.CellHeight >= 16f)
                {
                    string txt = raw.HasValue ? HeatmapMath.FormatValue(raw.Value, FormatValue) : "-";
                    Color ink = raw.HasValue ? HeatmapMath.ContrastInk(fill) : tokens.TextMuted;
                    canvas.DrawText(txt, cx + plotLayout.CellWidth * 0.5f, cy + plotLayout.CellHeight * 0.5f - 3.5f, ink, scale: 1, align: 1);
                }
            }
        }

        if (ShowLegend)
        {
            float lx = ox + plotLayout.GridLeft;
            float ly = oy + plotLayout.SurfaceHeight + 10f;
            float lw = MathF.Min(240f, plotLayout.GridWidth);
            Color[] localStops = _stops;
            canvas.FillHorizontalGradientRect(lx, ly, lw, 10f, 5f, t => HeatmapMath.SampleStops(localStops, t));
            canvas.DrawText(HeatmapMath.FormatValue(_model.Min, FormatValue), lx, ly + 14f, tokens.TextMuted, scale: 1, align: 0);
            canvas.DrawText(HeatmapMath.FormatValue(_model.Max, FormatValue), lx + lw, ly + 14f, tokens.TextMuted, scale: 1, align: 2);
        }

        return canvas.ToPngBytes();
    }

    private void EnsureExportModel(ArcDesignTokens tokens)
    {
        if (!_initialized)
        {
            SyncModelAndPalette(tokens);
            _layout = _renderer.ComputeLayout(_model, MathF.Max(160f, Width > 0f ? Width : _surfaceWidth), CellHeight, CellGap, ShowRowLabels, ShowColumnLabels, tokens);
        }
    }
}
