using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Arc's sparkline: a compact inline trend chart for KPI cards, metric blocks, and table rows,
/// reproducing TKCode.Arc's <c>Sparkline</c> 1:1 on a retained <see cref="DrawingSurface"/> with
/// zero per-frame DOM rebuilds and cached <see cref="VectorPath"/> curves/areas.
/// Features Fritsch–Carlson monotone-cubic / linear / step interpolation, translucent vertical
/// gradient area wash, crisp baseline and optional dashed reference line, optional min/max
/// highlights, glowing end-dot / scrub handle, 840 ms pen-stroke mount reveal, 161-point
/// shared-grid spring morphing on data updates, interactive pointer &amp; keyboard scrubbing
/// with dimmed future trail, optional rolling caption / floating tooltip pill, Light/Dark OKLCH
/// tokens, and full <see cref="ArcMotionLevel"/> compliance.
/// </summary>
public sealed partial class Sparkline : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly SparklineRenderer _renderer = new();

    // Normalized data state (updated only on actual data/domain change)
    private IReadOnlyList<double>? _lastValuesRef;
    private double[] _cleanValues = Array.Empty<double>();
    private double _min;
    private double _max;
    private int _minIndex = -1;
    private int _maxIndex = -1;
    private double? _referenceUnitY;

    // Motion state (plain fields -> ZERO per-frame DOM rebuilds!)
    private readonly SparklineMath.SingleLineMorph _morph = new();
    private SparklineMath.ScalarTween _reveal = new(1.0);
    private SparklineMath.ScalarTween _revealFade = new(1.0);
    private SparklineMath.ScalarSpring _crosshair = new(1.0);
    private SparklineMath.ScalarTween _scrub = new(0.0);
    private SparklineMath.ScalarTween _trail = new(0.0);
    private SparklineMath.ScalarSpring _dot = new(SparklineMath.DotRestDiameter);
    private SparklineMath.ScalarTween _dotOpacity = new(1.0);
    private SparklineMath.ScalarTween _captionRoll = new(1.0);
    private int _captionDirection = 1;
    private bool _landed = true;

    // Cached plot-local VectorPaths & reusable scratch buffers (rebuilt ONLY on morph/data/size change)
    private Point[] _points = Array.Empty<Point>();
    private double[] _lengths = Array.Empty<double>();
    private VectorPath? _linePath;
    private VectorPath? _areaPath;
    private Point _minPoint;
    private Point _maxPoint;
    private bool _geometryDirty = true;
    private float _geoWidth = -1f;
    private float _geoHeight = -1f;
    private float _surfaceWidth;

    // Interactive scrubbing & focus state (plain fields -> ZERO DOM rebuilds!)
    private int? _activeIndex;
    private int? _lastIndex;
    private bool _focused;
    private bool _showFocusRing;
    private bool _pointerCaptured;
    private long _capturedPointerId = -1;
    private string _announcement = string.Empty;

    // Prop change tracking
    private bool _initialized;
    private ChartCurve _lastCurve = ChartCurve.Smooth;
    private ChartTone _lastTone = ChartTone.Accent;
    private AwAUI.Color? _lastStrokeColor;
    private float _lastStrokeWidth = SparklineMath.StrokeWidth;
    private bool _lastShowArea = true;
    private bool _lastShowEndDot = true;
    private bool _lastShowBaseline = true;
    private bool _lastShowMinMax;
    private bool _lastShowTooltip;
    private bool _lastIsInteractive = true;
    private double? _lastYMin;
    private double? _lastYMax;
    private double? _lastReferenceValue;
    private string? _lastReferenceLabel;
    private AwAUI.Color? _lastReferenceColor;
    private string? _lastLabel;
    private string? _lastValue;
    private string? _lastChange;
    private ArcDesignTokens? _lastTokens;
    private int _paintVersion;

    // Diagnostics / perf counters
    private int _buildCount;
    private int _geometryRebuildCount;
    private int _paintCount;

    // UIClock animation driver (zero idle timers when settled)
    private IDisposable? _loopTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private Action<Rect, float>? _boxChangedDelegate;

    #region Public API

    /// <summary>Ordered numeric values plotted along the horizontal axis.</summary>
    public IReadOnlyList<double> Values { get; set; } = Array.Empty<double>();

    /// <summary>Width in logical pixels (default 140). Set to 0 or negative for responsive container width.</summary>
    public float Width { get; set; } = 140f;

    /// <summary>Plot height in logical pixels (default 36).</summary>
    public float Height { get; set; } = 36f;

    private AwAUI.Color? _strokeColor;

    /// <summary>Optional explicit stroke/accent override color; takes precedence over <see cref="Tone"/>.</summary>
    public AwAUI.Color? StrokeColor
    {
        get => _strokeColor;
        set => _strokeColor = value;
    }

    /// <summary>Alias for <see cref="StrokeColor"/> for ergonomic inline styling.</summary>
    public AwAUI.Color? Color
    {
        get => _strokeColor;
        set => _strokeColor = value;
    }

    /// <summary>Semantic tone for the line, area wash, end dot, and resting change caption (default <see cref="ChartTone.Accent"/>).</summary>
    public ChartTone Tone { get; set; } = ChartTone.Accent;

    /// <summary>Curve interpolation mode: <see cref="ChartCurve.Smooth"/> (Fritsch–Carlson monotone cubic), <see cref="ChartCurve.Linear"/>, or <see cref="ChartCurve.Step"/>.</summary>
    public ChartCurve Curve { get; set; } = ChartCurve.Smooth;

    /// <summary>Stroke thickness in logical pixels (default 2.5 matching TKCode.Arc <c>SparklineToken</c>).</summary>
    public float StrokeWidth { get; set; } = SparklineMath.StrokeWidth;

    /// <summary>Renders a translucent vertical gradient area wash beneath the line (default true).</summary>
    public bool ShowArea { get; set; } = true;

    /// <summary>Renders a crisp glowing end dot at the latest value (default true).</summary>
    public bool ShowEndDot { get; set; } = true;

    /// <summary>Renders the 1 px hairline baseline along the bottom of the plot (default true, matching TKCode.Arc).</summary>
    public bool ShowBaseline { get; set; } = true;

    /// <summary>Highlights the minimum and maximum extrema along the curve with crisp markers (default false).</summary>
    public bool ShowMinMax { get; set; }

    /// <summary>Optional horizontal dashed reference / target value plotted across the sparkline.</summary>
    public double? ReferenceValue { get; set; }

    /// <summary>Optional compact label shown beside <see cref="ReferenceValue"/>.</summary>
    public string? ReferenceLabel { get; set; }

    /// <summary>Optional color override for the dashed reference line.</summary>
    public AwAUI.Color? ReferenceColor { get; set; }

    /// <summary>Optional fixed minimum bound for vertical normalization.</summary>
    public double? YMinimum { get; set; }

    /// <summary>Optional fixed maximum bound for vertical normalization.</summary>
    public double? YMaximum { get; set; }

    /// <summary>Optional caption label (e.g. "Revenue") shown above the plot on the left.</summary>
    public string? Label { get; set; }

    /// <summary>Optional headline at rest (e.g. "$48.2K"); rolls to the scrubbed point value while scrubbing.</summary>
    public string? Value { get; set; }

    /// <summary>Optional aside at rest (e.g. "+4.1%") in the tone color; rolls to the point label while scrubbing.</summary>
    public string? Change { get; set; }

    /// <summary>Optional per-point labels (such as dates) displayed in the caption aside or tooltip while scrubbing.</summary>
    public IReadOnlyList<string>? PointLabels { get; set; }

    /// <summary>Optional custom formatter for scrubbed values (defaults to <c>#,##0.###</c>).</summary>
    public Func<double, string>? FormatValue { get; set; }

    /// <summary>Enables pointer and keyboard scrubbing (default true). Disable in dense tables to drop the tab stop and pointer overhead.</summary>
    public bool IsInteractive { get; set; } = true;

    /// <summary>Displays a compact floating value tooltip pill above the scrub handle while scrubbing (default false).</summary>
    public bool ShowTooltip { get; set; }

    /// <summary>Plays the 840 ms pen-stroke draw-on reveal on initial mount under Full motion (default false for high-density table performance).</summary>
    public bool AnimateOnMount { get; set; }

    /// <summary>Invoked when the active scrubbed point index changes (null when released).</summary>
    public Action<int?>? OnActiveIndexChanged { get; set; }

    /// <summary>Invoked with the active point index and numeric value during scrubbing (both null when released).</summary>
    public Action<int?, double?>? OnScrubChanged { get; set; }

    public string? Class { get; set; }
    public AttributeDictionary? Rest { get; set; }

    /// <summary>Currently active scrubbed point index (pointer or keyboard), or null at rest.</summary>
    public int? ActiveIndex => _activeIndex;

    /// <summary>Numeric value at <see cref="ActiveIndex"/>, or null at rest.</summary>
    public double? ActiveValue => _activeIndex is { } idx && idx >= 0 && idx < _cleanValues.Length ? _cleanValues[idx] : null;

    /// <summary>Live accessible summary of the current value or scrubbed reading.</summary>
    public string Announcement => _announcement;

    /// <summary>True while any spring or tween animation is actively advancing on the UI clock.</summary>
    public bool IsMotionRunning => _loopTimer is not null;

    internal int BuildCount => _buildCount;
    internal int GeometryRebuildCount => _geometryRebuildCount;
    internal int PaintCount => _paintCount;
    internal double RevealProgress => _reveal.Value;
    internal double RevealFade => _revealFade.Value;
    internal double CrosshairFraction => _crosshair.Value;
    internal double ScrubOpacity => _scrub.Value;
    internal double TrailOpacity => _trail.Value;
    internal double DotDiameter => _dot.Value;
    internal double DotOpacity => _dotOpacity.Value;
    internal bool IsMorphAnimating => _morph.IsAnimating;
    internal bool HasCachedPaths => _linePath is not null;

    /// <summary>
    /// Replays the 840 ms pen-stroke mount reveal (or subtle fade under Reduced motion) with zero DOM rebuilds.
    /// </summary>
    public void PlayReveal()
    {
        StartReveal(forcePlay: true);
        KickMotion();
        InvalidateSurfacePaint();
    }

    #endregion

    #region Lifecycle & Build

    protected override void OnMount()
    {
        if (HasActiveMotion())
        {
            KickMotion();
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
    }

    protected override Node Build()
    {
        _buildCount++;

        var tokens = ArcThemeManager.Tokens;
        bool themeChanged = !ReferenceEquals(_lastTokens, tokens);
        if (themeChanged)
        {
            _lastTokens = tokens;
            _paintVersion++;
        }

        bool hasExplicitWidth = float.IsFinite(Width) && Width > 0f;
        float explicitWidth = hasExplicitWidth ? MathF.Max(16f, Width) : 0f;
        float plotHeight = MathF.Max(12f, float.IsFinite(Height) ? Height : 36f);
        bool hasCaption = HasCaptionHeader();
        float plotTop = hasCaption ? SparklineMath.CaptionRowHeight + SparklineMath.CaptionGap : 0f;
        float totalHeight = plotHeight + plotTop;

        bool dataChanged = SyncDataFromProps(allowMorph: _initialized);

        if (!_initialized)
        {
            _initialized = true;
            CapturePropSnapshots();
            StartReveal(forcePlay: AnimateOnMount);
            UpdateAnnouncement();
            if (HasActiveMotion())
            {
                KickMotion();
            }
        }
        else
        {
            bool visualChanged = false;

            if (_lastShowArea != ShowArea)
            {
                _lastShowArea = ShowArea;
                if (ShowArea && _areaPath is null)
                {
                    _geometryDirty = true;
                }
                visualChanged = true;
            }

            if (_lastShowEndDot != ShowEndDot)
            {
                _lastShowEndDot = ShowEndDot;
                if (_landed)
                {
                    _dotOpacity.AnimateTo(TargetDotOpacity(), SparklineMath.FadeFastSec, AllowOpacityFades);
                }
                visualChanged = true;
            }

            if (_lastIsInteractive != IsInteractive)
            {
                _lastIsInteractive = IsInteractive;
                if (!IsInteractive)
                {
                    SetActiveIndex(null);
                    _focused = false;
                    _showFocusRing = false;
                }
                visualChanged = true;
            }

            if (_lastTone != Tone
                || _lastStrokeColor != StrokeColor
                || MathF.Abs(_lastStrokeWidth - StrokeWidth) > 0.001f
                || _lastShowBaseline != ShowBaseline
                || _lastShowMinMax != ShowMinMax
                || _lastShowTooltip != ShowTooltip
                || !string.Equals(_lastReferenceLabel, ReferenceLabel, StringComparison.Ordinal)
                || _lastReferenceColor != ReferenceColor
                || !string.Equals(_lastLabel, Label, StringComparison.Ordinal)
                || !string.Equals(_lastValue, Value, StringComparison.Ordinal)
                || !string.Equals(_lastChange, Change, StringComparison.Ordinal))
            {
                CapturePropSnapshots();
                UpdateAnnouncement();
                visualChanged = true;
            }

            if (dataChanged || visualChanged)
            {
                _paintVersion++;
            }

            if (HasActiveMotion())
            {
                KickMotion();
            }
        }

        _drawDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnSurfaceBoxChanged;

        string surfaceClasses = IsInteractive
            ? (hasExplicitWidth ? "block select-none touch-none cursor-crosshair" : "block w-full select-none touch-none cursor-crosshair")
            : (hasExplicitWidth ? "block select-none" : "block w-full select-none");

        var surface = new DrawingSurface(_drawDelegate)
        {
            Ref = _surfaceRef,
            Height = totalHeight,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            OnContentBoxChanged = _boxChangedDelegate,
            Class = surfaceClasses,
        };

        if (IsInteractive)
        {
            surface.OnPointerMove = OnSurfacePointerMove;
            surface.OnPointerDown = OnSurfacePointerDown;
            surface.OnPointerUp = OnSurfacePointerUp;
            surface.OnPointerCancel = OnSurfacePointerCancel;
            surface.OnPointerLeave = OnSurfacePointerLeave;
        }

        if (hasExplicitWidth)
        {
            surface.Width = explicitWidth;
            surface.Style = FormattableString.Invariant($"width: {explicitWidth:0.##}px; height: {totalHeight:0.##}px;");
        }
        else
        {
            surface.Style = FormattableString.Invariant($"height: {totalHeight:0.##}px;");
        }
        surface.Attributes["data-slot"] = "arc-sparkline-surface";

        var root = new Div
        {
            Ref = _rootRef,
            Children = [surface],
        };

        if (IsInteractive)
        {
            root.TabIndex = 0;
            root.Role = Role.Slider;
            root.OnKeyDown = OnPlotKeyDown;
            root.OnFocus = _ => OnPlotFocusChanged(true);
            root.OnBlur = _ => OnPlotFocusChanged(false);
            string accessibleName = !string.IsNullOrEmpty(Label) ? $"{Label}, explore values" : "Sparkline, explore values";
            root.Attributes["aria-label"] = accessibleName;
            if (!string.IsNullOrEmpty(_announcement))
            {
                root.Attributes["aria-valuetext"] = _announcement;
            }
        }
        else if (!string.IsNullOrEmpty(_announcement))
        {
            root.Role = Role.Group;
            root.Attributes["aria-label"] = _announcement;
        }

        string baseClasses = hasExplicitWidth
            ? "inline-flex items-center outline-none"
            : "flex w-full items-center outline-none";

        var styled = ArcParts.Style(root, "arc-sparkline", baseClasses, Class, Rest);
        styled.Attributes["data-tone"] = Tone.ToString().ToLowerInvariant();
        styled.Attributes["data-curve"] = Curve.ToString().ToLowerInvariant();
        return styled;
    }

    private void CapturePropSnapshots()
    {
        _lastCurve = Curve;
        _lastTone = Tone;
        _lastStrokeColor = StrokeColor;
        _lastStrokeWidth = StrokeWidth;
        _lastShowArea = ShowArea;
        _lastShowEndDot = ShowEndDot;
        _lastShowBaseline = ShowBaseline;
        _lastShowMinMax = ShowMinMax;
        _lastShowTooltip = ShowTooltip;
        _lastIsInteractive = IsInteractive;
        _lastYMin = YMinimum;
        _lastYMax = YMaximum;
        _lastReferenceValue = ReferenceValue;
        _lastReferenceLabel = ReferenceLabel;
        _lastReferenceColor = ReferenceColor;
        _lastLabel = Label;
        _lastValue = Value;
        _lastChange = Change;
    }

    #endregion

    #region Data & Geometry Caching

    private int LastIndex => Math.Max(0, _cleanValues.Length - 1);

    private bool HasCaptionHeader()
        => !string.IsNullOrEmpty(Label) || !string.IsNullOrEmpty(Value) || !string.IsNullOrEmpty(Change);

    private bool SyncDataFromProps(bool allowMorph)
    {
        var raw = Values;
        bool configChanged = _lastCurve != Curve
            || _lastYMin != YMinimum
            || _lastYMax != YMaximum
            || _lastReferenceValue != ReferenceValue;

        if (!configChanged && _initialized && IsSameValues(raw))
        {
            return false;
        }

        _lastValuesRef = raw;
        _lastCurve = Curve;
        _lastYMin = YMinimum;
        _lastYMax = YMaximum;
        _lastReferenceValue = ReferenceValue;

        var normalized = SparklineMath.Normalize(raw, YMinimum, YMaximum, ReferenceValue);
        _cleanValues = normalized.CleanValues;
        _min = normalized.Min;
        _max = normalized.Max;
        _minIndex = normalized.MinIndex;
        _maxIndex = normalized.MaxIndex;
        _referenceUnitY = normalized.ReferenceUnitY;

        if (normalized.IsEmpty)
        {
            _morph.Clear();
            _linePath = null;
            _areaPath = null;
            _geometryDirty = true;
            if (_activeIndex is not null)
            {
                SetActiveIndex(null);
            }
            UpdateAnnouncement();
            return true;
        }

        var (xs, ys) = SparklineMath.SampleLine(normalized.UnitValues, Curve, SparklineMath.SampleBudget);
        bool animateMorph = allowMorph && IsFullMotion && _morph.HasShape;
        _morph.SetTarget(xs, ys, SparklineMath.UniformMorphPoints, animateMorph, SparklineMath.SmoothSpring);
        _geometryDirty = true;

        if (_activeIndex is { } idx && idx > LastIndex)
        {
            SetActiveIndex(null);
        }

        UpdateAnnouncement();
        return true;
    }

    private bool IsSameValues(IReadOnlyList<double>? incoming)
    {
        if (incoming is null || incoming.Count == 0)
        {
            return _cleanValues.Length == 0;
        }

        // Fast exact-value comparison (tiny loop over sparkline points prevents redundant morph/path rebuilds on parent re-renders)
        int cleanIdx = 0;
        for (int i = 0; i < incoming.Count; i++)
        {
            double v = incoming[i];
            if (double.IsNaN(v) || double.IsInfinity(v)) continue;
            if (cleanIdx >= _cleanValues.Length) return false;
            if (BitConverter.DoubleToInt64Bits(v) != BitConverter.DoubleToInt64Bits(_cleanValues[cleanIdx]))
            {
                return false;
            }
            cleanIdx++;
        }
        return cleanIdx == _cleanValues.Length;
    }

    private void RebuildGeometry(float plotW, float plotH)
    {
        _geometryDirty = false;
        _geoWidth = plotW;
        _geoHeight = plotH;
        _geometryRebuildCount++;

        var grid = _morph.Grid;
        if (grid.Length == 0)
        {
            _linePath = null;
            _areaPath = null;
            return;
        }

        if (_points.Length != grid.Length)
        {
            _points = new Point[grid.Length];
            _lengths = new double[grid.Length];
        }

        var values = _morph.Values;
        for (int k = 0; k < grid.Length; k++)
        {
            float px = (float)(grid[k] * plotW);
            float py = (float)SparklineMath.ToY(values[k], plotH);
            _points[k] = new Point(px, py);
        }

        SparklineMath.ComputeCumulativeLengths(_points, _lengths);
        _linePath = SparklineRenderer.BuildLinePath(_points);
        _areaPath = ShowArea ? SparklineRenderer.BuildAreaPath(_points, plotH) : null;

        if (_minIndex >= 0 && _maxIndex >= 0 && _cleanValues.Length > 0)
        {
            int last = LastIndex;
            double minFrac = last > 0 ? (double)_minIndex / last : 0.5;
            double maxFrac = last > 0 ? (double)_maxIndex / last : 0.5;
            _minPoint = new Point((float)(minFrac * plotW), (float)SparklineMath.ToY(_morph.ValueAt(minFrac), plotH));
            _maxPoint = new Point((float)(maxFrac * plotW), (float)SparklineMath.ToY(_morph.ValueAt(maxFrac), plotH));
        }
    }

    #endregion

    #region Reveal & Scrubbing

    private double TargetDotOpacity() => (ShowEndDot || _activeIndex is not null) ? 1.0 : 0.0;
    private double TargetDotDiameter() => _activeIndex is null ? SparklineMath.DotRestDiameter : SparklineMath.DotScrubDiameter;

    private void StartReveal(bool forcePlay)
    {
        if (!forcePlay || _cleanValues.Length == 0)
        {
            _landed = true;
            _reveal.Jump(1.0);
            _revealFade.Jump(1.0);
            _dotOpacity.Jump(TargetDotOpacity());
            _dot.Jump(TargetDotDiameter());
            _trail.Jump(_activeIndex is not null ? 1.0 : 0.0);
            return;
        }

        var level = CurrentMotionLevel;
        if (level == ArcMotionLevel.Full)
        {
            _landed = false;
            _reveal.Jump(0.0);
            _reveal.AnimateTo(1.0, SparklineMath.RevealDurationSec, allowMotion: true, useInOut: true);
            _revealFade.Jump(1.0);
            _dot.Jump(0.0);
            _dotOpacity.Jump(0.0);
            _trail.Jump(0.0);
        }
        else if (level == ArcMotionLevel.Reduced)
        {
            _landed = true;
            _reveal.Jump(1.0);
            _revealFade.Jump(0.0);
            _revealFade.AnimateTo(1.0, SparklineMath.FadeFastSec, allowMotion: true);
            _dotOpacity.Jump(TargetDotOpacity());
            _dot.Jump(TargetDotDiameter());
            _trail.Jump(_activeIndex is not null ? 1.0 : 0.0);
        }
        else
        {
            _landed = true;
            _reveal.Jump(1.0);
            _revealFade.Jump(1.0);
            _dotOpacity.Jump(TargetDotOpacity());
            _dot.Jump(TargetDotDiameter());
            _trail.Jump(_activeIndex is not null ? 1.0 : 0.0);
        }
    }

    private void OnRevealCompleted()
    {
        if (_landed) return;
        _landed = true;
        bool full = IsFullMotion;
        _dotOpacity.AnimateTo(TargetDotOpacity(), SparklineMath.FadeFastSec, AllowOpacityFades);
        _dot.AnimateTo(TargetDotDiameter(), SparklineMath.SnappySpring, full);
        UpdateTrail();
    }

    private void UpdateTrail()
    {
        _trail.AnimateTo(_activeIndex is not null && _landed ? 1.0 : 0.0, SparklineMath.FadeFastSec, AllowOpacityFades);
    }

    private void SetActiveIndex(int? next)
    {
        if (next is { } idx && (_cleanValues.Length == 0 || idx < 0 || idx >= _cleanValues.Length))
        {
            next = _cleanValues.Length > 0 ? Math.Clamp(idx, 0, LastIndex) : null;
        }

        if (_activeIndex == next)
        {
            return;
        }

        int? previous = _activeIndex;
        _activeIndex = next;

        int last = LastIndex;
        double targetFraction = next is { } active && last > 0 ? (double)Math.Min(active, last) / last : 1.0;
        bool full = IsFullMotion;

        _crosshair.AnimateTo(targetFraction, SparklineMath.SnappySpring, full);
        _scrub.AnimateTo(next is null ? 0.0 : 1.0, SparklineMath.FadeFastSec, AllowOpacityFades);

        if (_landed)
        {
            _dotOpacity.AnimateTo(TargetDotOpacity(), SparklineMath.FadeFastSec, AllowOpacityFades);
            _dot.AnimateTo(TargetDotDiameter(), SparklineMath.SnappySpring, full);
        }

        UpdateTrail();

        int direction = next is null || _lastIndex is null
            ? 1
            : (Math.Sign(next.Value - _lastIndex.Value) is var s && s != 0 ? s : 1);
        _lastIndex = next;

        if (HasCaptionHeader())
        {
            _captionDirection = direction;
            if (AllowOpacityFades)
            {
                _captionRoll.Jump(0.0);
                _captionRoll.AnimateTo(1.0, SparklineMath.FadeFastSec, allowMotion: true);
            }
            else
            {
                _captionRoll.Jump(1.0);
            }
        }

        UpdateAnnouncement();
        OnActiveIndexChanged?.Invoke(next);
        OnScrubChanged?.Invoke(next, ActiveValue);

        KickMotion();
        InvalidateSurfacePaint();
    }

    private string? PointLabelAt(int index)
    {
        if (PointLabels is { } labels && index >= 0 && index < labels.Count)
        {
            return labels[index];
        }
        return null;
    }

    private string FormatPoint(int index)
    {
        if (_cleanValues.Length == 0)
        {
            return SparklineMath.FormatPointValue(0.0, FormatValue);
        }
        int clamped = Math.Clamp(index, 0, _cleanValues.Length - 1);
        return SparklineMath.FormatPointValue(_cleanValues[clamped], FormatValue);
    }

    private void UpdateAnnouncement()
    {
        if (_cleanValues.Length == 0)
        {
            _announcement = string.IsNullOrEmpty(Label) ? "No data" : $"{Label}: No data";
            return;
        }

        int at = _activeIndex ?? LastIndex;
        string val = _activeIndex is null && !string.IsNullOrEmpty(Value) ? Value! : FormatPoint(at);
        string? when = PointLabelAt(at);
        if (_activeIndex is not null)
        {
            string ctx = when ?? $"Point {at + 1} of {_cleanValues.Length}";
            _announcement = string.IsNullOrEmpty(Label) ? $"{ctx}: {val}" : $"{Label}, {ctx}: {val}";
        }
        else
        {
            string changeSuffix = string.IsNullOrEmpty(Change) ? string.Empty : $". {Change}";
            _announcement = string.IsNullOrEmpty(Label) ? $"{val}{changeSuffix}" : $"{Label}: {val}{changeSuffix}";
        }
    }

    #endregion

    #region Painting

    private void OnSurfaceBoxChanged(Rect box, float dpr)
    {
        if (box.Width > 1f && MathF.Abs(_surfaceWidth - box.Width) > 0.25f)
        {
            _surfaceWidth = box.Width;
            _geometryDirty = true;
            InvalidateSurfacePaint();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        _paintCount++;

        var bounds = ctx.ContentBox;
        if (bounds.Width <= 1f || bounds.Height <= 1f)
        {
            return;
        }

        if (MathF.Abs(_surfaceWidth - bounds.Width) > 0.25f)
        {
            _surfaceWidth = bounds.Width;
        }

        bool hasCaption = HasCaptionHeader();
        float plotTop = hasCaption ? SparklineMath.CaptionRowHeight + SparklineMath.CaptionGap : 0f;
        float plotW = MathF.Max(1f, bounds.Width);
        float plotH = MathF.Max(1f, bounds.Height - plotTop);

        if (_geometryDirty || MathF.Abs(_geoWidth - plotW) > 0.25f || MathF.Abs(_geoHeight - plotH) > 0.25f)
        {
            RebuildGeometry(plotW, plotH);
        }

        var tokens = ArcThemeManager.PeekTokens();
        var toneColor = SparklineMath.ResolveToneColor(tokens, Tone, StrokeColor);
        var toneTextColor = SparklineMath.ResolveToneTextColor(tokens, Tone, StrokeColor);

        double progress = _reveal.Value;
        Point tip = SparklineMath.TipAt(_points, _lengths, progress);
        double at = _crosshair.Value;
        float cy = _morph.HasShape
            ? (float)SparklineMath.ToY(_morph.ValueAt(at), plotH)
            : plotH * 0.5f;

        bool scrubbing = _activeIndex is not null;
        int activeOrLast = _activeIndex ?? LastIndex;
        string? captionHeadline = null;
        string? captionAside = null;
        if (hasCaption)
        {
            string pointText = FormatPoint(activeOrLast);
            string? when = PointLabelAt(activeOrLast);
            if (!string.IsNullOrEmpty(Value))
            {
                captionHeadline = scrubbing ? pointText : Value;
            }
            captionAside = !scrubbing
                ? Change
                : string.IsNullOrEmpty(Value)
                    ? (!string.IsNullOrEmpty(when) ? $"{pointText} · {when}" : pointText)
                    : (when ?? $"{activeOrLast + 1} of {Math.Max(1, _cleanValues.Length)}");
        }

        string? tipValue = null;
        string? tipLabel = null;
        if (ShowTooltip && _scrub.Value > 0.001 && _cleanValues.Length > 0)
        {
            tipValue = FormatPoint(activeOrLast);
            tipLabel = PointLabelAt(activeOrLast);
        }

        var state = new SparklineRenderer.PaintState
        {
            Tokens = tokens,
            PlotTop = plotTop,
            PlotWidth = plotW,
            PlotHeight = plotH,
            HasData = _cleanValues.Length > 0,
            ToneColor = toneColor,
            ToneTextColor = toneTextColor,
            StrokeWidth = StrokeWidth,
            ShowArea = ShowArea,
            ShowBaseline = ShowBaseline,
            ShowMinMax = ShowMinMax,
            ShowTooltip = ShowTooltip,
            ShowFocusRing = _showFocusRing && IsInteractive,
            LinePath = _linePath,
            LinePoints = _points,
            AreaPath = _areaPath,
            TipPoint = tip,
            RevealProgress = progress,
            RevealFade = _revealFade.Value,
            CrosshairFraction = at,
            CrosshairY = cy,
            ScrubOpacity = _scrub.Value,
            TrailOpacity = _trail.Value,
            DotDiameter = _dot.Value,
            DotOpacity = _dotOpacity.Value,
            ReferenceUnitY = _referenceUnitY,
            ReferenceLabel = ReferenceLabel,
            ReferenceColor = ReferenceColor,
            HasMinMaxPoints = _minIndex >= 0 && _maxIndex >= 0 && _cleanValues.Length >= 2 && _minIndex != _maxIndex,
            MinPoint = _minPoint,
            MaxPoint = _maxPoint,
            HasCaption = hasCaption,
            IsScrubbing = scrubbing,
            CaptionLabel = Label,
            CaptionHeadline = captionHeadline,
            CaptionAside = captionAside,
            CaptionRoll = _captionRoll.Value,
            CaptionDirection = _captionDirection,
            TooltipValue = tipValue,
            TooltipLabel = tipLabel,
        };

        _renderer.Render(ctx.DrawingContext, ctx.TextEngine, bounds, in state);
    }

    #endregion

    #region Pointer & Keyboard Input (Zero DOM Rebuilds)

    private bool TryGetLocalPoint(PointerEvent e, out Point local)
    {
        local = default;
        if (_surfaceRef.Current is not { IsAttached: true } el)
        {
            return false;
        }
        var box = el.GetBoundingClientRect();
        if (!box.IsFinite || box.Width <= 1f) box = el.BoundingRect;
        if (!box.IsFinite || box.Width <= 1f)
        {
            return false;
        }
        _surfaceWidth = box.Width;
        local = new Point(e.Position.X - box.X, e.Position.Y - box.Y);
        return true;
    }

    private int PointAt(double localX)
    {
        double width = _surfaceWidth > 1f ? _surfaceWidth : Math.Max(1.0, Width);
        int last = LastIndex;
        return width > 0.0 && last > 0
            ? Math.Clamp((int)Math.Round(localX / width * last), 0, last)
            : last;
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (!IsInteractive || _cleanValues.Length == 0 || !TryGetLocalPoint(e, out var pt))
        {
            return;
        }

        if (e.PointerType != PointerType.Mouse && _surfaceRef.Current is { } el)
        {
            el.SetPointerCapture(e.PointerId);
            _pointerCaptured = true;
            _capturedPointerId = e.PointerId;
        }

        SetActiveIndex(PointAt(pt.X));
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (!IsInteractive || _cleanValues.Length == 0 || !TryGetLocalPoint(e, out var pt))
        {
            return;
        }

        if (e.PointerType == PointerType.Mouse || _pointerCaptured || (e.Buttons & PointerButtons.Left) != 0)
        {
            SetActiveIndex(PointAt(pt.X));
        }
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        if (_pointerCaptured && _capturedPointerId == e.PointerId)
        {
            _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
            _pointerCaptured = false;
            _capturedPointerId = -1;
            if (e.PointerType != PointerType.Mouse)
            {
                SetActiveIndex(null);
            }
        }
    }

    private void OnSurfacePointerCancel(PointerEvent e)
    {
        if (_pointerCaptured && _capturedPointerId == e.PointerId)
        {
            _surfaceRef.Current?.ReleasePointerCapture(e.PointerId);
            _pointerCaptured = false;
            _capturedPointerId = -1;
            SetActiveIndex(null);
        }
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        if (e.PointerType == PointerType.Mouse && !_pointerCaptured)
        {
            SetActiveIndex(null);
        }
    }

    private void OnPlotFocusChanged(bool focused)
    {
        if (!IsInteractive) return;
        _focused = focused;
        _showFocusRing = focused;
        if (!focused)
        {
            SetActiveIndex(null);
        }
        InvalidateSurfacePaint();
    }

    private void OnPlotKeyDown(KeyEvent e)
    {
        if (!IsInteractive || _cleanValues.Length == 0)
        {
            return;
        }

        if (e.Key == "Escape" || e.PhysicalKey == PhysicalKey.Escape)
        {
            if (_activeIndex is not null)
            {
                e.PreventDefault();
                SetActiveIndex(null);
            }
            return;
        }

        int last = LastIndex;
        int from = _activeIndex ?? last;
        int page = Math.Max(1, (int)Math.Round((last + 1) / 6.0));
        int? next = e.Key switch
        {
            "ArrowLeft" or "ArrowDown" => from - 1,
            "ArrowRight" or "ArrowUp" => from + 1,
            "PageDown" => from - page,
            "PageUp" => from + page,
            "Home" => 0,
            "End" => last,
            _ => null,
        };

        if (next is not { } target)
        {
            return;
        }

        e.PreventDefault();
        _showFocusRing = true;
        SetActiveIndex(Math.Clamp(target, 0, last));
    }

    #endregion

    #region Animation Loop (Zero DOM Rebuilds, Zero Idle Timers)

    private static ArcMotionLevel CurrentMotionLevel => ArcThemeManager.Peek().MotionLevel;
    private static bool IsFullMotion => CurrentMotionLevel == ArcMotionLevel.Full;
    private static bool AllowOpacityFades => CurrentMotionLevel != ArcMotionLevel.Off;

    private void InvalidateSurfacePaint()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private void KickMotion()
    {
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        if (_loopTimer is not null || !HasActiveMotion())
        {
            return;
        }

        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        ScheduleNextTick(clock);
    }

    private void ScheduleNextTick(UIClock clock)
    {
        _loopTimer = clock.Schedule(s_frameInterval, OnAnimationFrame);
    }

    private void OnAnimationFrame()
    {
        _loopTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 0.016;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0005 || dt > 0.08) dt = 0.016;

        bool stillMoving = false;

        if (_reveal.IsAnimating)
        {
            bool revealRunning = _reveal.Advance(dt);
            stillMoving |= revealRunning;
            if (!revealRunning && !_landed)
            {
                OnRevealCompleted();
            }
        }

        if (_revealFade.IsAnimating) stillMoving |= _revealFade.Advance(dt);

        if (_morph.IsAnimating)
        {
            stillMoving |= _morph.Advance(dt);
            _geometryDirty = true;
        }

        if (_crosshair.IsAnimating) stillMoving |= _crosshair.Advance(dt);
        if (_scrub.IsAnimating) stillMoving |= _scrub.Advance(dt);
        if (_trail.IsAnimating) stillMoving |= _trail.Advance(dt);
        if (_dot.IsAnimating) stillMoving |= _dot.Advance(dt);
        if (_dotOpacity.IsAnimating) stillMoving |= _dotOpacity.Advance(dt);
        if (_captionRoll.IsAnimating) stillMoving |= _captionRoll.Advance(dt);

        InvalidateSurfacePaint();

        if (stillMoving || HasActiveMotion())
        {
            ScheduleNextTick(clock);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private bool HasActiveMotion()
        => _reveal.IsAnimating
        || _revealFade.IsAnimating
        || _morph.IsAnimating
        || _crosshair.IsAnimating
        || _scrub.IsAnimating
        || _trail.IsAnimating
        || _dot.IsAnimating
        || _dotOpacity.IsAnimating
        || _captionRoll.IsAnimating;

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    #endregion
}
