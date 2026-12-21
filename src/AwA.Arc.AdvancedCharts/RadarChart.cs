using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Graphics.Text;
using AwAUI.Platform;
using AwAUI.Text;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>
/// Official Arc Pro polar spider / radar chart: compares multiple profiles across concentric circular or
/// polygonal rings and radial spokes with auto-aligned exterior axis labels, translucent filled polygons
/// with distinct 2px line-key patterns and vertex dots, spring bloom entrance from center, gently bouncing
/// profile morphs, active-axis spoke &amp; gliding vertex markers, non-occluding multi-series floating tooltip,
/// interactive legend hover isolation &amp; series toggle, and full keyboard + motion-level compliance —
/// rendered natively on AwAUI's <see cref="DrawingSurface"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class RadarChart : Component
{
    private const double DefaultMaximum = 100.0;
    private static readonly CultureInfo s_enUs = global::AwA.Arc.ArcCulture.Get("en-US");

    // Discrete legend toggle state (only mutates on explicit legend click)
    private readonly State<HashSet<string>> _hiddenIds = new(() => new HashSet<string>(StringComparer.Ordinal));
    private readonly Ref<Element> _surfaceRef = new();
    private readonly RadarChartRenderer _renderer = new();
    private readonly List<RadarAxisLabelLayout> _labels = new();
    private readonly List<RadarTooltipRow> _tooltipRows = new();
    private readonly List<string> _tooltipLines = new();

    // Normalized model & animated shapes
    private List<RadarAxis> _axes = new();
    private List<RadarSeries> _series = new();
    private List<RadarChartShape> _shapes = new();
    private Dictionary<string, int> _axisIndex = new(StringComparer.Ordinal);
    private double[] _unitX = [];
    private double[] _unitY = [];

    // Zero-DOM-rebuild motion & interaction state (plain fields, never State<T>!)
    private RadarScalarSpring _unfold = new(1.0);
    private RadarEaseTween _revealFade = new(1.0);
    private RadarScalarSpring _morph = new(1.0);
    private RadarScalarSpring _axisPosition = new(0.0);
    private RadarEaseTween _markerFade = new(0.0);
    private RadarEaseTween _dim = new(0.0);
    private RadarPointSpring _tooltipPosition;
    private RadarEaseTween _tooltipPresence = new(0.0);
    private bool _morphing;
    private bool _tooltipOpen;
    private Size _tooltipSize;
    private Rect _tooltipRect;
    private string? _tooltipSignature;

    // Layout & surface tracking
    private RadarChartRenderer.WebLayout _layout = new()
    {
        Center = new Point(160f, 160f),
        Radius = 110.0,
        WebHeight = 320.0,
        WebRect = new Rect(0f, 0f, 320f, 320f),
        IsCompact = false,
        LabelGap = 12.0,
        LabelMaxWidth = 112.0,
    };
    private Rect _surfaceBox;
    private Rect _lastPaintedBox;
    private TextEngine? _lastTextEngine;
    private bool _layoutDirty = true;

    // Active axis, legend hover/focus isolation, and pointer capture state
    private string? _activeAxisKey;
    private string? _lastPropActiveAxis;
    private bool _activeAxisInitialized;
    private int _forwardIndex = -1;
    private int _legendHoverIndex = -1;
    private int _legendFocusIndex = -1;
    private bool _isWebFocused;
    private bool _focusVisible;
    private bool _isPointerCaptured;

    // Data change detection & telemetry
    private bool _hasInitialData;
    private int _lastDataFingerprint;
    private int _buildCount;

    // UIClock-driven animation loop
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private Action<Rect, float>? _boxChangedDelegate;

    // ---- public API (backwards-compatible + official TKCode.Arc properties) ------------------------------------

    /// <summary>Optional visible title rendered above the chart.</summary>
    public string? Title { get; set; }

    /// <summary>Optional subtitle/description rendered below <see cref="Title"/>.</summary>
    public string? Description { get; set; }

    /// <summary>Accessible name for the chart (falls back to <see cref="Title"/> or "Radar chart").</summary>
    public string? Label { get; set; }

    /// <summary>
    /// Simple axis label strings clockwise from top (legacy backwards-compatible API).
    /// When <see cref="AxisDefinitions"/> is set, <see cref="AxisDefinitions"/> takes precedence.
    /// </summary>
    public IReadOnlyList<string> Axes { get; set; } = Array.Empty<string>();

    /// <summary>
    /// Official Arc axis definitions with stable <see cref="RadarAxis.Key"/>, display <see cref="RadarAxis.Label"/>,
    /// and optional per-axis <see cref="RadarAxis.Maximum"/>.
    /// </summary>
    public IReadOnlyList<RadarAxis>? AxisDefinitions { get; set; }

    /// <summary>Profiles plotted on the web in drawing, color, and line-key order.</summary>
    public IReadOnlyList<RadarSeries> Series { get; set; } = Array.Empty<RadarSeries>();

    /// <summary>Outer ring maximum value (default 100). Overridden by <see cref="Maximum"/> and <see cref="RadarAxis.Maximum"/>.</summary>
    public double MaxValue { get; set; } = DefaultMaximum;

    /// <summary>Official Arc alias for <see cref="MaxValue"/> (value at the outer ring when an axis has no Maximum).</summary>
    public double? Maximum { get; set; }

    /// <summary>Number of concentric guide rings in the web (default 4).</summary>
    public int Rings { get; set; } = 4;

    /// <summary>Draws guide rings as concentric circles (official Arc default) or polygons with corners on each axis.</summary>
    public RadarGridShape GridShape { get; set; } = RadarGridShape.Circle;

    /// <summary>Opacity of each series polygon fill in [0, 1] (default 0.18, matching official Arc).</summary>
    public double FillOpacity { get; set; } = 0.18;

    /// <summary>Largest diameter of the web in logical pixels (default 320); shrinks to fit available space.</summary>
    public float Size { get; set; } = 320f;

    /// <summary>Simple value formatter (legacy API). Overridden by <see cref="ValueFormatter"/> when set.</summary>
    public Func<double, string>? FormatValue { get; set; }

    /// <summary>Official Arc axis-aware formatter receiving both the raw value and its <see cref="RadarAxis"/>.</summary>
    public Func<double, RadarAxis, string>? ValueFormatter { get; set; }

    /// <summary>Controlled key of the active reading axis, or null.</summary>
    public string? ActiveAxis { get; set; }

    /// <summary>Raised when the axis being read changes (official Arc event signature).</summary>
    public Action<RadarChartActiveAxisChangedEventArgs>? ActiveAxisChanged { get; set; }

    /// <summary>Convenience callback raised when the active reading axis changes.</summary>
    public Action<string?, RadarAxis?>? OnActiveAxisChanged { get; set; }

    /// <summary>Shows the interactive legend with line keys below the web (default true). Overridden by <see cref="IsLegendVisible"/> when set.</summary>
    public bool ShowLegend { get; set; } = true;

    /// <summary>Official Arc alias for <see cref="ShowLegend"/>.</summary>
    public bool? IsLegendVisible { get; set; }

    /// <summary>Shows the comparative floating multi-series tooltip when hovering or focusing axes (default true).</summary>
    public bool ShowTooltip { get; set; } = true;

    /// <summary>Message centered inside the chart when fewer than 3 axes or no series are provided (default "No data").</summary>
    public string EmptyLabel { get; set; } = "No data";

    /// <summary>When true, omits the default card border/background/shadow so the chart embeds cleanly inside custom surfaces.</summary>
    public bool Frameless { get; set; }

    /// <summary>Whether the web blooms from center on mount when motion is enabled (default true).</summary>
    public bool AnimateOnMount { get; set; } = true;

    // Design token overrides (defaults match TKCode.Arc RadarChartToken)
    public double LabelGap { get; set; } = 12.0;
    public double CompactLabelGap { get; set; } = 6.0;
    public double LabelWidth { get; set; } = 112.0;
    public double CompactLabelWidth { get; set; } = 68.0;
    public double StrokeThickness { get; set; } = 2.0;
    public double MarkerRadius { get; set; } = 4.0;
    public double LineKeyWidth { get; set; } = 22.0;
    public double LegendGap { get; set; } = 14.0;
    public double TooltipGap { get; set; } = 10.0;

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- public inspection & imperative API --------------------------------------------------------------------

    /// <summary>Returns the official line-key pattern name (solid, dashed, dotted, dash-dot, long-dashed, long dash-dot).</summary>
    public static string LineKeyName(int index) => RadarChartRenderer.LineKeyName(index);

    /// <summary>True when fewer than 3 axes or no series are configured.</summary>
    public bool IsEmpty => _axes.Count < 3 || _series.Count == 0;

    /// <summary>Active axis key currently being read, or null.</summary>
    public string? CurrentActiveAxis => _activeAxisKey;

    /// <summary>Zero-based index of the active reading axis, or -1.</summary>
    public int ActiveAxisIndex => ActiveIndex;

    /// <summary>Series key currently brought forward via legend hover/focus, or null.</summary>
    public string? ForwardSeriesKey => _forwardIndex >= 0 && _forwardIndex < _shapes.Count && _dim.Target > 0.0
        ? _shapes[_forwardIndex].Series.Key
        : null;

    /// <summary>Accessible summary listing every profile's value on every axis (1:1 with TKCode.Arc).</summary>
    public string Summary
    {
        get
        {
            if (IsEmpty)
            {
                return $"{EffectiveTitle}. {EmptyLabel}.";
            }
            var sb = new StringBuilder();
            sb.Append(EffectiveTitle).Append(". ");
            for (int s = 0; s < _shapes.Count; s++)
            {
                if (s > 0) sb.Append("; ");
                var shape = _shapes[s];
                sb.Append(shape.Series.Label).Append(": ");
                for (int a = 0; a < _axes.Count; a++)
                {
                    if (a > 0) sb.Append(", ");
                    sb.Append(_axes[a].Label).Append(' ').Append(Spoken(shape.Values[a], _axes[a]));
                }
            }
            sb.Append('.');
            return sb.ToString();
        }
    }

    /// <summary>Accessible readout for the active axis, or null when no axis is active.</summary>
    public string? Reading
    {
        get
        {
            int idx = ActiveIndex;
            if (idx < 0)
            {
                return null;
            }
            var axis = _axes[idx];
            var sb = new StringBuilder();
            sb.Append(axis.Label).Append(": ");
            bool first = true;
            var hidden = _hiddenIds.Peek();
            for (int s = 0; s < _shapes.Count; s++)
            {
                var shape = _shapes[s];
                if (hidden.Contains(shape.Series.Key)) continue;
                if (!first) sb.Append(", ");
                first = false;
                sb.Append(shape.Series.Label).Append(' ').Append(Spoken(shape.Values[idx], axis));
            }
            return sb.ToString();
        }
    }

    public int BuildCount => _buildCount;
    public bool IsCompact => _layout.IsCompact;
    public double CurrentLabelGap => _layout.LabelGap;
    public Point WebCenter => _layout.Center;
    public double WebRadius => _layout.Radius;
    public Rect WebRect => _layout.WebRect;
    public double UnfoldValue => _unfold.Value;
    public double RevealFadeValue => _revealFade.Value;
    public double MorphValue => _morph.Value;
    public bool IsMorphing => _morphing;
    public double MarkerFadeValue => _markerFade.Value;
    public double AxisPositionValue => _axisPosition.Value;
    public double DimValue => _dim.Value;
    public double TooltipPresence => _tooltipPresence.Value;
    public bool IsTooltipOpen => _tooltipOpen;
    public Rect TooltipRect => _tooltipRect;
    public IReadOnlyList<string> TooltipLines => _tooltipLines;
    public bool IsMotionRunning => _loopTimer is not null;

    /// <summary>Returns the current screen position of a series vertex on the given axis.</summary>
    public Point VertexOf(string seriesKey, string axisKey)
    {
        if (!_axisIndex.TryGetValue(axisKey, out int aIdx))
        {
            return _layout.Center;
        }
        for (int s = 0; s < _shapes.Count; s++)
        {
            var shape = _shapes[s];
            if (string.Equals(shape.Series.Key, seriesKey, StringComparison.Ordinal))
            {
                return new Point(
                    (float)(_layout.Center.X + shape.NowX[aIdx] * _layout.Radius),
                    (float)(_layout.Center.Y + shape.NowY[aIdx] * _layout.Radius));
            }
        }
        return _layout.Center;
    }

    /// <summary>Returns the laid-out exterior bounding box of the specified axis label.</summary>
    public Rect LabelBox(int axisIndex)
        => axisIndex >= 0 && axisIndex < _labels.Count ? _labels[axisIndex].Box : default;

    /// <summary>Returns the wrapped line count of the specified axis label (1 normal, up to 2 in compact mode).</summary>
    public int LabelLineCount(int axisIndex)
        => axisIndex >= 0 && axisIndex < _labels.Count ? _labels[axisIndex].LineCount : 0;

    /// <summary>Programmatically selects (or clears) the active reading axis.</summary>
    public void SetActiveAxis(string? axisKey) => SetActiveInternal(axisKey, notify: true);

    /// <summary>Programmatically brings a series forward (dimming others), or clears when null.</summary>
    public void SetForwardSeries(string? seriesKey)
    {
        int found = -1;
        if (!string.IsNullOrEmpty(seriesKey))
        {
            for (int i = 0; i < _shapes.Count; i++)
            {
                if (string.Equals(_shapes[i].Series.Key, seriesKey, StringComparison.Ordinal))
                {
                    found = i;
                    break;
                }
            }
        }
        _legendHoverIndex = found;
        _legendFocusIndex = -1;
        UpdateForwardDim();
    }

    /// <summary>Replays the first-view center-bloom unfold choreography respecting the active motion level.</summary>
    public void PlayUnfold(bool animate = true)
    {
        var motion = ArcThemeManager.Peek().MotionLevel;
        if (!animate || !IsMounted || Root?.Clock is null || IsEmpty || motion == ArcMotionLevel.Off)
        {
            _unfold.Jump(1.0);
            _revealFade.Jump(1.0);
            InvalidateSurfacePaint();
            return;
        }
        if (motion == ArcMotionLevel.Reduced)
        {
            _unfold.Jump(1.0);
            _revealFade.Jump(0.0);
            _revealFade.AnimateTo(1.0, RadarChartMotionSpecs.FastTweenSeconds);
            EnsureLoop();
            InvalidateSurfacePaint();
            return;
        }
        // Full motion: unfold from center on ChartsBMath.Physical(0.8, 0.06)
        _revealFade.Jump(1.0);
        _unfold.Jump(0.0);
        _unfold.AnimateTo(1.0);
        EnsureLoop();
        InvalidateSurfacePaint();
    }

    // ---- lifecycle & Build -------------------------------------------------------------------------------------

    private string EffectiveTitle => !string.IsNullOrEmpty(Label) ? Label : (!string.IsNullOrEmpty(Title) ? Title : "Radar chart");
    private bool EffectiveShowLegend => IsLegendVisible ?? ShowLegend;
    private double EffectiveMaximum => Maximum is > 0 ? Maximum.Value : (MaxValue > 0 ? MaxValue : DefaultMaximum);
    private bool IsFullMotion => IsMounted && Root?.Clock is not null && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
    private bool IsReducedMotion => IsMounted && Root?.Clock is not null && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Reduced;

    private int ActiveIndex
        => _activeAxisKey is { } key && !IsEmpty && _axisIndex.TryGetValue(key, out int idx) ? idx : -1;

    protected override void OnMount()
    {
        if (AnimateOnMount && !IsEmpty)
        {
            PlayUnfold(animate: true);
        }
        else
        {
            _unfold.Jump(1.0);
            _revealFade.Jump(1.0);
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
        _isPointerCaptured = false;
        _isWebFocused = false;
        _focusVisible = false;
        _legendHoverIndex = -1;
        _legendFocusIndex = -1;
    }

    protected override Node Build()
    {
        _buildCount++;
        var tokens = ArcThemeManager.Tokens;

        // Sync controlled ActiveAxis prop if it changed
        if (!_activeAxisInitialized)
        {
            _activeAxisInitialized = true;
            _lastPropActiveAxis = ActiveAxis;
            _activeAxisKey = ActiveAxis;
        }
        else if (!string.Equals(_lastPropActiveAxis, ActiveAxis, StringComparison.Ordinal))
        {
            _lastPropActiveAxis = ActiveAxis;
            SetActiveInternal(ActiveAxis, notify: false);
        }

        // Subscribe only to discrete legend toggle state (NEVER to animation ticks or hover state!)
        var hidden = _hiddenIds.Value;

        SyncDataIfNeeded();

        // Compute deterministic surface height bounded by Size so the card + legend fit cleanly inside host viewports
        double maxDiameter = Math.Max(48.0, Size);
        double probeWidth = _surfaceBox.Width > 1f
            ? _surfaceBox.Width
            : maxDiameter + 2.0 * (LabelGap + LabelWidth + RadarChartRenderer.Inset);
        double preferredWebHeight = IsEmpty
            ? 160.0
            : _renderer.ComputePreferredHeight(
                _lastTextEngine,
                tokens,
                _axes,
                _unitX,
                _unitY,
                probeWidth,
                maxDiameter,
                LabelGap,
                CompactLabelGap,
                LabelWidth,
                CompactLabelWidth);
        float surfaceHeight = IsEmpty
            ? 160f
            : (float)Math.Max(180.0, Math.Min(maxDiameter, preferredWebHeight));

        if (_surfaceBox.Width <= 1f)
        {
            _surfaceBox = new Rect(0f, 0f, (float)probeWidth, surfaceHeight);
        }

        RefreshLayout(_lastTextEngine, tokens, _surfaceBox);
        SyncTooltip(tokens, jumpIfClosed: true);

        _paintDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnSurfaceBoxChanged;

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Height = surfaceHeight,
            ClipToBounds = false,
            TabIndex = IsEmpty ? null : 0,
            OnContentBoxChanged = _boxChangedDelegate,
            Style = string.Format(CultureInfo.InvariantCulture, "width: 100%; height: {0:0.##}px;", surfaceHeight),
            Class = "block w-full select-none outline-none cursor-crosshair",
            OnPointerMove = OnSurfacePointerMove,
            OnPointerDown = OnSurfacePointerDown,
            OnPointerUp = OnSurfacePointerUp,
            OnPointerCancel = OnSurfacePointerCancel,
            OnPointerLeave = OnSurfacePointerLeave,
            OnFocus = OnSurfaceFocus,
            OnBlur = OnSurfaceBlur,
            OnKeyDown = OnSurfaceKeyDown,
        };
        surface.Attributes["data-slot"] = "arc-radar-stage";
        surface.Attributes["role"] = "group";
        surface.Attributes["aria-label"] = IsEmpty
            ? $"{EffectiveTitle}. {EmptyLabel}."
            : (Reading ?? $"{EffectiveTitle}. Arrow keys move between the axes, Home and End go to the first and last, Escape clears.");

        var rootChildren = new NodeList(3);
        if (!string.IsNullOrEmpty(Title) || !string.IsNullOrEmpty(Description))
        {
            var header = new Div { Class = "flex flex-col gap-0.5" };
            if (!string.IsNullOrEmpty(Title))
            {
                header.Children.Add(new UIText(Title) { Class = "text-sm font-semibold text-foreground" });
            }
            if (!string.IsNullOrEmpty(Description))
            {
                header.Children.Add(new UIText(Description) { Class = "text-xs text-secondary" });
            }
            rootChildren.Add(header);
        }

        rootChildren.Add(surface);

        if (EffectiveShowLegend && !IsEmpty)
        {
            rootChildren.Add(BuildLegend(tokens, hidden));
        }

        var rootDiv = new Div { Children = rootChildren };
        rootDiv.Attributes["data-empty"] = IsEmpty ? "true" : "false";
        rootDiv.Attributes["data-grid-shape"] = GridShape == RadarGridShape.Polygon ? "polygon" : "circle";

        string defaultClasses = Frameless
            ? "flex w-full flex-col gap-3 text-foreground"
            : "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground";

        return AdvChartParts.Style(rootDiv, "arc-radar-chart", defaultClasses, Class, Rest);
    }

    private Node BuildLegend(ArcDesignTokens tokens, HashSet<string> hidden)
    {
        var items = new NodeList(_shapes.Count);
        float keyW = MathF.Max(14f, (float)LineKeyWidth);
        float strokeT = MathF.Max(1f, (float)StrokeThickness);

        for (int i = 0; i < _shapes.Count; i++)
        {
            var shape = _shapes[i];
            int idx = i;
            string serKey = shape.Series.Key;
            bool isHidden = hidden.Contains(serKey);
            var hue = RadarChartRenderer.SeriesColor(tokens, shape.Index, shape.Series.Color);
            var lineStroke = RadarChartRenderer.CreateLineKeyStroke(shape.Index, strokeT);
            var capturedColor = isHidden ? Oklch.WithAlpha(hue, 0.35) : hue;

            var lineKeySurface = new DrawingSurface(ctx =>
            {
                float cy = ctx.ContentBox.Top + ctx.ContentBox.Height * 0.5f;
                ctx.DrawingContext.DrawLine(
                    new Point(ctx.ContentBox.Left + 1f, cy),
                    new Point(ctx.ContentBox.Right - 1f, cy),
                    capturedColor,
                    lineStroke);
            })
            {
                Width = keyW,
                Height = 12f,
                PaintVersion = (idx + 1) * 17 + (isHidden ? 1 : 0) + (tokens.IsDark ? 1000 : 0),
                Class = "block shrink-0 pointer-events-none",
                Style = string.Format(CultureInfo.InvariantCulture, "width: {0:0.##}px; height: 12px;", keyW),
            };

            var btn = new UIButton
            {
                Key = serKey,
                Class = AdvChartParts.Cn(
                    "inline-flex h-7 items-center gap-[7px] rounded-[8px] border-0 bg-transparent px-1.5 text-xs transition-colors cursor-pointer outline-none hover:bg-foreground/5 focus-visible:ring-2 focus-visible:ring-focus-ring",
                    isHidden ? "text-muted opacity-50 line-through" : "text-secondary hover:text-foreground"),
                OnPointerEnter = _ => SetLegendHover(idx, entered: true),
                OnPointerLeave = _ => SetLegendHover(idx, entered: false),
                OnFocus = _ => SetLegendFocus(idx, focused: true),
                OnBlur = _ => SetLegendFocus(idx, focused: false),
                OnClick = _ => ToggleSeries(serKey),
                Children =
                [
                    lineKeySurface,
                    new UIText(shape.Series.Label) { Class = "whitespace-nowrap" },
                ],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-radar-legend-item";
            btn.Attributes["aria-pressed"] = isHidden ? "false" : "true";
            btn.Attributes["aria-label"] = $"{shape.Series.Label}, {LineKeyName(shape.Index)} line";
            items.Add(btn);
        }

        var row = new Div
        {
            Class = "flex flex-wrap items-center justify-center gap-x-1.5 gap-y-0.5",
            Style = string.Format(CultureInfo.InvariantCulture, "margin-top: {0:0.##}px;", Math.Max(0.0, LegendGap - 12.0)),
            Children = items,
        };
        row.Attributes["data-slot"] = "arc-radar-legend";
        return row;
    }

    // ---- data normalization & morph preparation (1:1 with TKCode.Arc) -----------------------------------------

    private void SyncDataIfNeeded()
    {
        int fp = ComputeDataFingerprint();
        if (_hasInitialData && fp == _lastDataFingerprint)
        {
            return;
        }
        bool hadInitial = _hasInitialData;
        _hasInitialData = true;
        _lastDataFingerprint = fp;

        // 1. Deduplicate axes (first key wins)
        var axes = new List<RadarAxis>();
        var axisIndex = new Dictionary<string, int>(StringComparer.Ordinal);
        if (AxisDefinitions is { Count: > 0 } defs)
        {
            for (int i = 0; i < defs.Count; i++)
            {
                var axis = defs[i];
                if (axis is not null && axisIndex.TryAdd(axis.Key, axes.Count))
                {
                    axes.Add(axis);
                }
            }
        }
        else if (Axes is { Count: > 0 } names)
        {
            for (int i = 0; i < names.Count; i++)
            {
                string label = names[i] ?? string.Empty;
                if (axisIndex.TryAdd(label, axes.Count))
                {
                    axes.Add(new RadarAxis(label, label));
                }
            }
        }

        // 2. Deduplicate series (first key wins)
        var series = new List<RadarSeries>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        if (Series is { Count: > 0 } rawSeries)
        {
            for (int i = 0; i < rawSeries.Count; i++)
            {
                var s = rawSeries[i];
                if (s is not null && keys.Add(s.Key))
                {
                    series.Add(s);
                }
            }
        }

        // 3. Polar unit vectors clockwise from 12 o'clock
        var unitX = new double[axes.Count];
        var unitY = new double[axes.Count];
        for (int i = 0; i < axes.Count; i++)
        {
            double angle = i * 2.0 * Math.PI / axes.Count;
            unitX[i] = Math.Sin(angle);
            unitY[i] = -Math.Cos(angle);
        }

        // 4. Build shapes with TKCode.Arc's identity + positional slot-takeover morphing rule
        var previous = _shapes;
        var previousIndex = _axisIndex;
        var byKey = new Dictionary<string, RadarChartShape>(previous.Count, StringComparer.Ordinal);
        for (int i = 0; i < previous.Count; i++)
        {
            byKey[previous[i].Series.Key] = previous[i];
        }

        var shapes = new List<RadarChartShape>(series.Count);
        for (int s = 0; s < series.Count; s++)
        {
            var shape = new RadarChartShape(series[s], s, axes.Count);
            if (!byKey.TryGetValue(series[s].Key, out var origin)
                && s < previous.Count
                && !keys.Contains(previous[s].Series.Key))
            {
                origin = previous[s];
            }

            for (int a = 0; a < axes.Count; a++)
            {
                double val = series[s].ValueOf(axes[a].Key, a);
                double ratio = ComputeRatio(val, axes[a]);
                shape.Values[a] = val;
                shape.ToX[a] = unitX[a] * ratio;
                shape.ToY[a] = unitY[a] * ratio;
                if (origin is not null && previousIndex.TryGetValue(axes[a].Key, out int fromIdx))
                {
                    shape.FromX[a] = origin.NowX[fromIdx];
                    shape.FromY[a] = origin.NowY[fromIdx];
                }
                else
                {
                    shape.FromX[a] = 0.0;
                    shape.FromY[a] = 0.0;
                }
            }
            shapes.Add(shape);
        }

        _axes = axes;
        _series = series;
        _axisIndex = axisIndex;
        _unitX = unitX;
        _unitY = unitY;
        _shapes = shapes;
        _layoutDirty = true;
        _tooltipSignature = null;

        if (_forwardIndex >= _shapes.Count)
        {
            _forwardIndex = -1;
            _legendHoverIndex = -1;
            _legendFocusIndex = -1;
            _dim.Jump(0.0);
        }

        if (hadInitial && IsFullMotion && !IsEmpty)
        {
            _morphing = true;
            _morph.Jump(0.0);
            _morph.AnimateTo(1.0);
            AdvanceShapes(0.0);
            EnsureLoop();
        }
        else
        {
            FinishMorph();
        }

        SyncMarkers(glide: false);
    }

    private int ComputeDataFingerprint()
    {
        var hc = new HashCode();
        hc.Add(EffectiveMaximum);
        if (AxisDefinitions is { Count: > 0 } defs)
        {
            hc.Add(1);
            hc.Add(defs.Count);
            for (int i = 0; i < defs.Count; i++)
            {
                var a = defs[i];
                hc.Add(a.Key);
                hc.Add(a.Label);
                hc.Add(a.Maximum);
            }
        }
        else if (Axes is { Count: > 0 } names)
        {
            hc.Add(2);
            hc.Add(names.Count);
            for (int i = 0; i < names.Count; i++)
            {
                hc.Add(names[i]);
            }
        }
        if (Series is { Count: > 0 } ser)
        {
            hc.Add(ser.Count);
            for (int s = 0; s < ser.Count; s++)
            {
                var item = ser[s];
                hc.Add(item.Key);
                hc.Add(item.Label);
                hc.Add(item.Color);
                if (item.AxisValues is { Count: > 0 } map)
                {
                    hc.Add(map.Count);
                    foreach (var (k, v) in map)
                    {
                        hc.Add(k);
                        hc.Add(double.IsNaN(v) ? 0x7FF8000000000000L : BitConverter.DoubleToInt64Bits(v));
                    }
                }
                else if (item.Values is { Count: > 0 } vals)
                {
                    hc.Add(vals.Count);
                    for (int i = 0; i < vals.Count; i++)
                    {
                        double v = vals[i];
                        hc.Add(double.IsNaN(v) ? 0x7FF8000000000000L : BitConverter.DoubleToInt64Bits(v));
                    }
                }
            }
        }
        return hc.ToHashCode();
    }

    private double ComputeRatio(double value, RadarAxis axis)
    {
        if (!double.IsFinite(value))
        {
            return 0.0;
        }
        double max = axis.Maximum is > 0 ? axis.Maximum.Value : EffectiveMaximum;
        return Math.Clamp(value / max, 0.0, 1.0);
    }

    private void AdvanceShapes(double t)
    {
        for (int i = 0; i < _shapes.Count; i++)
        {
            _shapes[i].Advance(t);
            _shapes[i].Sync(_layout.Center, _layout.Radius);
        }
    }

    private void FinishMorph()
    {
        _morphing = false;
        _morph.Jump(1.0);
        AdvanceShapes(1.0);
    }

    // ---- layout & painting -------------------------------------------------------------------------------------

    private void RefreshLayout(TextEngine? textEngine, ArcDesignTokens tokens, Rect box)
    {
        if (IsEmpty || box.Width <= 1f || box.Height <= 1f)
        {
            _labels.Clear();
            return;
        }
        _layout = _renderer.ComputeLayout(
            textEngine,
            tokens,
            _axes,
            _unitX,
            _unitY,
            box.Width,
            box.Height,
            Math.Max(48.0, Size),
            LabelGap,
            CompactLabelGap,
            LabelWidth,
            CompactLabelWidth,
            _labels);
        for (int i = 0; i < _shapes.Count; i++)
        {
            _shapes[i].Sync(_layout.Center, _layout.Radius);
        }
        _layoutDirty = false;
        _lastPaintedBox = box;
    }

    private void OnSurfaceBoxChanged(Rect box, float scale)
    {
        if (box.Width <= 1f || box.Height <= 1f)
        {
            return;
        }
        if (_surfaceBox != box)
        {
            _surfaceBox = box;
            _layoutDirty = true;
            var tokens = ArcThemeManager.Tokens;
            RefreshLayout(_lastTextEngine, tokens, box);
            SyncTooltip(tokens, jumpIfClosed: true);
            InvalidateSurfacePaint();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.Tokens;
        var box = ctx.ContentBox;
        bool engineChanged = !ReferenceEquals(_lastTextEngine, ctx.TextEngine);
        if (engineChanged)
        {
            _lastTextEngine = ctx.TextEngine;
            _layoutDirty = true;
            _tooltipSignature = null;
        }
        if (box.Width > 1f && box.Height > 1f && (_layoutDirty || _lastPaintedBox != box))
        {
            _surfaceBox = box;
            RefreshLayout(ctx.TextEngine, tokens, box);
            SyncTooltip(tokens, jumpIfClosed: true);
        }

        var state = new RadarChartRenderer.PaintState
        {
            Tokens = tokens,
            IsEmpty = IsEmpty,
            EmptyLabel = EmptyLabel,
            GridShape = GridShape,
            Rings = Math.Max(1, Rings),
            FillOpacity = Math.Clamp(FillOpacity, 0.0, 1.0),
            StrokeThickness = Math.Max(0.5, StrokeThickness),
            MarkerRadius = Math.Max(2.0, MarkerRadius),
            LineKeyWidth = Math.Max(10.0, LineKeyWidth),
            Layout = _layout,
            UnitX = _unitX,
            UnitY = _unitY,
            Shapes = _shapes,
            HiddenSeries = _hiddenIds.Peek(),
            Labels = _labels,
            RevealFade = _revealFade.Value,
            Unfold = _unfold.Value,
            Dim = _dim.Value,
            ForwardIndex = _forwardIndex,
            ActiveAxisIndex = ActiveIndex,
            AxisPosition = _axisPosition.Value,
            MarkerFade = _markerFade.Value,
            ShowFocusRing = _isWebFocused && _focusVisible && !IsEmpty,
            TooltipRows = _tooltipRows,
            TooltipOrigin = _tooltipPosition.Value,
            TooltipSize = _tooltipSize,
            TooltipPresence = _tooltipPresence.Value,
        };

        _renderer.Paint(ctx, in state);
    }

    private void InvalidateSurfacePaint()
    {
        if (_surfaceRef.Current is DrawingSurfaceElement el)
        {
            el.InvalidatePaint();
        }
    }

    // ---- zero-DOM-rebuild UIClock animation loop ---------------------------------------------------------------

    private void EnsureLoop()
    {
        if (_loopTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _loopTimer = clock.Schedule(RadarChartMotionSpecs.FrameInterval, OnMotionTick);
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private void OnMotionTick()
    {
        _loopTimer = null;
        if (!IsMounted)
        {
            return;
        }

        var motion = ArcThemeManager.Peek().MotionLevel;
        if (motion == ArcMotionLevel.Off)
        {
            SnapMotionToTargets();
            InvalidateSurfacePaint();
            return;
        }

        double dt = RadarChartMotionSpecs.FrameInterval.TotalSeconds;
        if (Root?.Clock is { } clock)
        {
            var now = clock.Now;
            if (_hasLastTickTime)
            {
                double elapsed = (now - _lastTickTime).TotalSeconds;
                if (elapsed > 1e-6) dt = elapsed;
            }
            _lastTickTime = now;
            _hasLastTickTime = true;
        }

        double clampedDt = Math.Clamp(dt, 0.0, RadarChartMotionSpecs.MaxFrameDt);
        bool moving = false;

        if (motion == ArcMotionLevel.Reduced)
        {
            // Reduced motion: only short fade on reveal; all springs snap immediately
            if (_unfold.IsAnimating) _unfold.Jump(_unfold.Target);
            if (_morphing) FinishMorph();
            if (_axisPosition.IsAnimating) _axisPosition.Jump(_axisPosition.Target);
            if (_markerFade.IsAnimating) _markerFade.Jump(_markerFade.Target);
            if (_dim.IsAnimating) _dim.Jump(_dim.Target);
            if (_tooltipPosition.IsAnimating) _tooltipPosition.Jump(_tooltipPosition.Target);
            if (_tooltipPresence.IsAnimating) _tooltipPresence.Jump(_tooltipPresence.Target);
            moving |= _revealFade.Step(clampedDt);
        }
        else
        {
            moving |= _revealFade.Step(clampedDt);
            moving |= _unfold.Step(RadarChartMotionSpecs.UnfoldSpring, clampedDt);

            if (_morphing)
            {
                bool morphStillMoving = _morph.Step(RadarChartMotionSpecs.MorphSpring, clampedDt);
                AdvanceShapes(_morph.Value);
                if (!morphStillMoving)
                {
                    FinishMorph();
                }
                else
                {
                    moving = true;
                }
            }

            moving |= _axisPosition.Step(RadarChartMotionSpecs.SnappySpring, clampedDt);
            moving |= _markerFade.Step(clampedDt);
            moving |= _dim.Step(clampedDt);
            moving |= _tooltipPosition.Step(RadarChartMotionSpecs.SnappySpring, clampedDt);
            moving |= _tooltipPresence.Step(clampedDt);
        }

        InvalidateSurfacePaint();

        if (moving && Root?.Clock is { } nextClock)
        {
            _loopTimer = nextClock.Schedule(RadarChartMotionSpecs.FrameInterval, OnMotionTick);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private void SnapMotionToTargets()
    {
        _revealFade.Jump(_revealFade.Target);
        _unfold.Jump(_unfold.Target);
        if (_morphing)
        {
            FinishMorph();
        }
        _axisPosition.Jump(_axisPosition.Target);
        _markerFade.Jump(_markerFade.Target);
        _dim.Jump(_dim.Target);
        _tooltipPosition.Jump(_tooltipPosition.Target);
        _tooltipPresence.Jump(_tooltipPresence.Target);
    }

    // ---- active axis reading, markers & comparative floating tooltip -------------------------------------------

    private string Format(double value, RadarAxis axis)
    {
        if (ValueFormatter is { } vf)
        {
            return vf(value, axis);
        }
        if (FormatValue is { } fv)
        {
            return fv(value);
        }
        return value.ToString("#,0.#", s_enUs).Replace("-", "−");
    }

    private string Spoken(double value, RadarAxis axis)
        => double.IsFinite(value) ? Format(value, axis) : "no value";

    private void SetActiveInternal(string? key, bool notify)
    {
        if (string.Equals(_activeAxisKey, key, StringComparison.Ordinal))
        {
            return;
        }
        _activeAxisKey = key;
        _tooltipSignature = null;
        SyncMarkers(glide: true);
        SyncTooltip(ArcThemeManager.Tokens, jumpIfClosed: false);
        InvalidateSurfacePaint();

        if (notify)
        {
            int idx = ActiveIndex;
            var axis = idx >= 0 ? _axes[idx] : null;
            OnActiveAxisChanged?.Invoke(_activeAxisKey, axis);
            ActiveAxisChanged?.Invoke(new RadarChartActiveAxisChangedEventArgs(_activeAxisKey, axis, idx));
        }
    }

    private void SyncMarkers(bool glide)
    {
        int idx = ActiveIndex;
        bool full = IsFullMotion;
        if (idx < 0 || _axes.Count < 3)
        {
            if (full)
            {
                _markerFade.AnimateTo(0.0);
                if (_markerFade.IsAnimating) EnsureLoop();
            }
            else
            {
                _markerFade.Jump(0.0);
            }
            return;
        }

        int count = _axes.Count;
        if (!full || !glide || _markerFade.Value <= 0.001)
        {
            _axisPosition.Jump(idx);
        }
        else
        {
            // Shortest angular wrap-around (1:1 with TKCode.Arc RadarChart.SyncMarkers)
            double at = _axisPosition.Target;
            double turn = (idx - at) % count;
            if (turn > count * 0.5)
            {
                turn -= count;
            }
            else if (turn < -count * 0.5)
            {
                turn += count;
            }
            _axisPosition.AnimateTo(at + turn);
            if (_axisPosition.IsAnimating) EnsureLoop();
        }

        if (full)
        {
            _markerFade.AnimateTo(1.0);
            if (_markerFade.IsAnimating) EnsureLoop();
        }
        else
        {
            _markerFade.Jump(1.0);
        }
    }

    private void SyncTooltip(ArcDesignTokens tokens, bool jumpIfClosed)
    {
        int idx = ActiveIndex;
        bool full = IsFullMotion;
        if (!ShowTooltip || idx < 0 || IsEmpty || _surfaceBox.Width <= 1f || idx >= _labels.Count)
        {
            _tooltipLines.Clear();
            _tooltipRect = default;
            if (_tooltipOpen)
            {
                _tooltipOpen = false;
                if (full)
                {
                    _tooltipPresence.AnimateTo(0.0);
                    if (_tooltipPresence.IsAnimating) EnsureLoop();
                }
                else
                {
                    _tooltipPresence.Jump(0.0);
                }
            }
            return;
        }

        BuildTooltipRows(tokens, idx);
        _tooltipSize = _renderer.MeasureTooltip(_lastTextEngine, _tooltipRows, _surfaceBox.Width);
        var place = RadarChartRenderer.PlaceTooltip(
            idx,
            _unitX,
            _unitY,
            _labels,
            _tooltipSize,
            new Size(_surfaceBox.Width, _surfaceBox.Height),
            TooltipGap);
        _tooltipRect = new Rect(place.X, place.Y, _tooltipSize.Width, _tooltipSize.Height);

        bool opening = !_tooltipOpen;
        _tooltipOpen = true;
        if ((opening && (jumpIfClosed || _tooltipPresence.Value <= 0.001)) || !full)
        {
            _tooltipPosition.Jump(place);
            if (full)
            {
                _tooltipPresence.AnimateTo(1.0);
                if (_tooltipPresence.IsAnimating) EnsureLoop();
            }
            else
            {
                _tooltipPresence.Jump(1.0);
            }
        }
        else
        {
            _tooltipPosition.AnimateTo(place);
            _tooltipPresence.AnimateTo(1.0);
            if (_tooltipPosition.IsAnimating || _tooltipPresence.IsAnimating)
            {
                EnsureLoop();
            }
        }
    }

    private void BuildTooltipRows(ArcDesignTokens tokens, int axisIdx)
    {
        var axis = _axes[axisIdx];
        var hidden = _hiddenIds.Peek();
        var sigSb = new StringBuilder();
        sigSb.Append(axisIdx).Append('|').Append(axis.Label).Append('|').Append(tokens.IsDark).Append('|').Append(hidden.Count);
        for (int s = 0; s < _shapes.Count; s++)
        {
            var sh = _shapes[s];
            if (hidden.Contains(sh.Series.Key)) continue;
            sigSb.Append('|').Append(sh.Series.Key).Append(':').Append(sh.Values[axisIdx]);
        }
        string sig = sigSb.ToString();
        if (sig == _tooltipSignature && _tooltipRows.Count > 0)
        {
            return;
        }
        _tooltipSignature = sig;

        float xs = (float)tokens.TypeXS;
        float sm = (float)tokens.TypeSM;
        double indent = LineKeyWidth + RadarChartRenderer.LineKeyGap;

        _tooltipRows.Clear();
        _tooltipLines.Clear();
        _tooltipRows.Add(new RadarTooltipRow
        {
            LeftText = axis.Label,
            LeftSize = xs,
            LeftWeight = FontWeight.Normal,
            LeftColor = tokens.TextSecondary,
            MinHeight = xs * 1.5,
        });
        _tooltipLines.Add(axis.Label);

        for (int s = 0; s < _shapes.Count; s++)
        {
            var shape = _shapes[s];
            if (hidden.Contains(shape.Series.Key))
            {
                continue;
            }
            double val = shape.Values[axisIdx];
            string formatted = double.IsFinite(val) ? Format(val, axis) : "—";
            var hue = RadarChartRenderer.SeriesColor(tokens, shape.Index, shape.Series.Color);
            _tooltipRows.Add(new RadarTooltipRow
            {
                Indent = indent,
                MarginTop = 2.0,
                MinHeight = xs * 1.5,
                LineKeyColor = hue,
                LineKeyPatternIndex = shape.Index,
                LeftText = shape.Series.Label,
                LeftSize = xs,
                LeftWeight = FontWeight.Normal,
                LeftColor = tokens.TextSecondary,
                RightText = formatted,
                RightSize = sm,
                RightWeight = FontWeight.Medium,
                RightColor = tokens.Foreground,
                RightTabular = true,
            });
            _tooltipLines.Add($"{shape.Series.Label} {formatted}");
        }
    }

    // ---- legend hover/focus isolation & click toggle -----------------------------------------------------------

    private void SetLegendHover(int index, bool entered)
    {
        if (entered)
        {
            _legendHoverIndex = index;
        }
        else if (_legendHoverIndex == index)
        {
            _legendHoverIndex = -1;
        }
        UpdateForwardDim();
    }

    private void SetLegendFocus(int index, bool focused)
    {
        if (focused)
        {
            _legendFocusIndex = index;
        }
        else if (_legendFocusIndex == index)
        {
            _legendFocusIndex = -1;
        }
        UpdateForwardDim();
    }

    private void UpdateForwardDim()
    {
        int next = _legendHoverIndex >= 0 ? _legendHoverIndex : _legendFocusIndex;
        if (next >= 0 && next < _shapes.Count && !_hiddenIds.Peek().Contains(_shapes[next].Series.Key))
        {
            _forwardIndex = next;
            AnimateDim(1.0);
        }
        else
        {
            AnimateDim(0.0);
        }
        InvalidateSurfacePaint();
    }

    private void AnimateDim(double target)
    {
        if (IsFullMotion)
        {
            _dim.AnimateTo(target);
            if (_dim.IsAnimating) EnsureLoop();
        }
        else
        {
            _dim.Jump(target);
        }
    }

    private void ToggleSeries(string key)
    {
        var next = new HashSet<string>(_hiddenIds.Peek(), StringComparer.Ordinal);
        if (!next.Remove(key))
        {
            next.Add(key);
        }
        _hiddenIds.Value = next;
        _tooltipSignature = null;
        if (_forwardIndex >= 0 && _forwardIndex < _shapes.Count && next.Contains(_shapes[_forwardIndex].Series.Key))
        {
            _legendHoverIndex = -1;
            _legendFocusIndex = -1;
            AnimateDim(0.0);
        }
        SyncTooltip(ArcThemeManager.Tokens, jumpIfClosed: false);
        InvalidateSurfacePaint();
    }

    // ---- pointer & keyboard input ------------------------------------------------------------------------------

    private Point ToLocalPoint(PointerEvent e)
    {
        if (_surfaceRef.Current is { } el)
        {
            var rect = el.BoundingRect;
            if (!rect.IsFinite || rect.Width <= 0f)
            {
                rect = el.GetBoundingClientRect();
            }
            return new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
        }
        return e.Position;
    }

    /// <summary>Exact port of TKCode.Arc's <c>AxisAt(Point)</c>: nearest axis clockwise from top, or null outside the web.</summary>
    internal string? AxisAtLocalPoint(Point point)
    {
        if (IsEmpty)
        {
            return null;
        }
        double dx = point.X - _layout.Center.X;
        double dy = point.Y - _layout.Center.Y;
        double reach = _layout.Radius + _layout.LabelGap + 22.0;
        if (dx * dx + dy * dy > reach * reach || !_layout.WebRect.Contains(point))
        {
            return null;
        }
        int count = _axes.Count;
        double turn = Math.Atan2(dx, -dy) / (2.0 * Math.PI);
        int index = (int)Math.Round(turn * count);
        index = ((index % count) + count) % count;
        return _axes[index].Key;
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (IsEmpty)
        {
            return;
        }
        if (e.PointerType == PointerType.Mouse || _isPointerCaptured)
        {
            SetActiveInternal(AxisAtLocalPoint(ToLocalPoint(e)), notify: true);
        }
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (IsEmpty)
        {
            return;
        }
        _focusVisible = false;
        if (e.PointerType != PointerType.Mouse)
        {
            _isPointerCaptured = true;
        }
        SetActiveInternal(AxisAtLocalPoint(ToLocalPoint(e)), notify: true);
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        _isPointerCaptured = false;
    }

    private void OnSurfacePointerCancel(PointerEvent e)
    {
        _isPointerCaptured = false;
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && !_isWebFocused)
        {
            SetActiveInternal(null, notify: true);
        }
    }

    private void OnSurfaceFocus(FocusEvent e)
    {
        _isWebFocused = true;
        _focusVisible = true;
        if (!IsEmpty && ActiveIndex < 0)
        {
            SetActiveInternal(_axes[0].Key, notify: true);
        }
        InvalidateSurfacePaint();
    }

    private void OnSurfaceBlur(FocusEvent e)
    {
        _isWebFocused = false;
        _focusVisible = false;
        SetActiveInternal(null, notify: true);
        InvalidateSurfacePaint();
    }

    private void OnSurfaceKeyDown(KeyEvent e)
    {
        if (e.DefaultPrevented || IsEmpty)
        {
            return;
        }
        _focusVisible = true;
        int count = _axes.Count;
        int at = ActiveIndex;
        switch (e.Key)
        {
            case "ArrowRight":
            case "ArrowDown":
                e.PreventDefault();
                SetActiveInternal(_axes[at < 0 ? 0 : (at + 1) % count].Key, notify: true);
                break;
            case "ArrowLeft":
            case "ArrowUp":
                e.PreventDefault();
                SetActiveInternal(_axes[at < 0 ? count - 1 : (at + count - 1) % count].Key, notify: true);
                break;
            case "Home":
                e.PreventDefault();
                SetActiveInternal(_axes[0].Key, notify: true);
                break;
            case "End":
                e.PreventDefault();
                SetActiveInternal(_axes[count - 1].Key, notify: true);
                break;
            case "Escape":
                if (_activeAxisKey is not null)
                {
                    e.PreventDefault();
                    SetActiveInternal(null, notify: true);
                }
                break;
        }
    }
}
