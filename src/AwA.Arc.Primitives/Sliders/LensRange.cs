using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// A named reference stop on a <see cref="LensRange"/> scale.
/// Use <see cref="LensRangePreset(double, string)"/> for official Arc single-value magnetic stops
/// (a dragged thumb is magnetically drawn into the stop within <see cref="LensRange.MagnetRadius"/>,
/// and clicking its label moves the nearest thumb there), or <see cref="LensRangePreset(string, double, double)"/>
/// for a quick-select range preset that updates both bounds at once.
/// </summary>
public sealed record LensRangePreset
{
    /// <summary>Initializes a single-value magnetic preset stop on the scale (official Arc API).</summary>
    /// <param name="value">Exact numeric value of the preset stop on the scale.</param>
    /// <param name="label">Short label displayed beneath the stop and announced to assistive technology.</param>
    public LensRangePreset(double value, string label)
    {
        Value = value;
        Label = label ?? string.Empty;
        Start = value;
        End = value;
        IsRangePreset = false;
    }

    /// <summary>Initializes a range preset that updates both <see cref="Start"/> and <see cref="End"/> bounds.</summary>
    /// <param name="label">Display label of the range preset chip.</param>
    /// <param name="start">Target lower bound.</param>
    /// <param name="end">Target upper bound.</param>
    public LensRangePreset(string label, double start, double end)
    {
        Label = label ?? string.Empty;
        Start = start;
        End = end;
        Value = (start + end) * 0.5;
        IsRangePreset = true;
    }

    /// <summary>Short label displayed beneath the stop or on the preset chip.</summary>
    public string Label { get; init; }

    /// <summary>Exact numeric value of a single-value magnetic stop (or midpoint for range presets).</summary>
    public double Value { get; init; }

    /// <summary>Lower bound for range presets (equals <see cref="Value"/> for single-value stops).</summary>
    public double Start { get; init; }

    /// <summary>Upper bound for range presets (equals <see cref="Value"/> for single-value stops).</summary>
    public double End { get; init; }

    /// <summary>True when created via the legacy <c>(label, start, end)</c> range preset constructor.</summary>
    public bool IsRangePreset { get; init; }

    /// <inheritdoc />
    public override string ToString()
        => string.IsNullOrEmpty(Label) ? Value.ToString(CultureInfo.InvariantCulture) : Label;
}

/// <summary>
/// Dual-thumb range input on a fine tick scale that magnifies like a dock under each thumb,
/// with magnetic preset detents and floating value bubbles that trail on springs and fuse into one pill when they meet.
/// All motion and vector rendering execute directly on <see cref="DrawingSurface"/> via
/// <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class LensRange : Component
{
    private static readonly CultureInfo s_culture = global::AwA.Arc.ArcCulture.Get("en-US");
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);

    private Ref<Element> _rootRef => field ??= new();
    private Ref<Element> _surfaceRef => field ??= new();
    private Ref<Element> _startThumbRef => field ??= new();
    private Ref<Element> _endThumbRef => field ??= new();
    private List<Ref<Element>> _magneticPresetRefs => field ??= new();
    private LensRangeRenderer _renderer => field ??= new();
    private List<LensRangePreset> _magneticPresets => field ??= new();
    private List<LensRangePreset> _rangePresets => field ??= new();

    // Logical state (owned directly by the component so drag/spring frames cause ZERO DOM rebuilds)
    private double[] _values => field ??= [25.0, 75.0];
    private bool _initialized;
    private int _decimals;
    private string _format = "N0";
    private int _lastActive = 1;
    private int _paintVersion;
    private bool _primed;
    private double _surfaceWidth;

    // Coupled 240 Hz spring states (exact TKCode.Arc LensRange.Motion.cs architecture)
    private LensRangeMath.LensSpring[] _thumbPos => field ??= new LensRangeMath.LensSpring[2];
    private LensRangeMath.LensSpring[] _lensStrength => field ??= new LensRangeMath.LensSpring[2];
    private LensRangeMath.LensSpring[] _bubblePos => field ??= new LensRangeMath.LensSpring[2];
    private LensRangeMath.LensSpring[] _bubbleWidth => field ??= new LensRangeMath.LensSpring[2];
    private bool[] _thumbGliding => field ??= new bool[2];
    private LensRangeMath.LensSpring _fusedBubbleWidth;
    private LensRangeMath.LensSpring _fusion;
    private double[] _presetPulseProgress = [];
    private LensRangeMath.LensSpring[] _presetGlow = [];
    private bool _isFused;
    private bool _targetFused;

    // Input & focus state
    private bool _dragActive;
    private long _dragPointerId = -1;
    private int _dragIndex = -1;
    private double _dragGrab;
    private double _dragStartX;
    private int _hoveredThumb = -1;
    private bool[] _thumbFocused => field ??= new bool[2];
    private bool[] _thumbShowRing => field ??= new bool[2];
    private int[] _heldPreset => field ??= [-1, -1];

    // Animation loop state (UIClock-driven, zero State<T> mutations per frame)
    private IDisposable? _loopTimer;
    private Action? _frameTick;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;
    private Action<DrawingSurfacePaintContext>? _drawDelegate;
    private Action<Rect, float>? _boxChangedDelegate;

    // Cached theme snapshot to detect theme changes in Build()
    private ArcDesignTokens? _lastTokens;
    private Color? _lastAccentProp;
    private double _lastPropMin = double.NaN;
    private double _lastPropMax = double.NaN;
    private double _lastPropStep = double.NaN;
    private int _lastPropMinSteps = int.MinValue;
    private double? _lastControlledStart;
    private double? _lastControlledEnd;

    // Backing fields for aliased / optional properties
    private double _min;
    private double _max = 100.0;
    private double? _defaultStart;
    private double? _defaultEnd;
    private int? _explicitTickCount;

    public LensRange()
    {
        InitializeMotionDefaults();
    }

    /// <summary>Visible label above the scale. When null or empty, the header row collapses.</summary>
    public string? Label { get; set; } = "Range";

    /// <summary>Lowest value on the scale (default 0).</summary>
    public double Min { get => _min; set => _min = value; }

    /// <summary>Alias for <see cref="Min"/> matching official Arc's <c>Minimum</c> property.</summary>
    public double Minimum { get => _min; set => _min = value; }

    /// <summary>Highest value on the scale (default 100).</summary>
    public double Max { get => _max; set => _max = value; }

    /// <summary>Alias for <see cref="Max"/> matching official Arc's <c>Maximum</c> property.</summary>
    public double Maximum { get => _max; set => _max = value; }

    /// <summary>Step increment values snap to, counted from <see cref="Min"/> (default 1).</summary>
    public double Step { get; set; } = 1.0;

    /// <summary>Distance moved by Shift+Arrow, Page Up, and Page Down. Defaults to 1/10 of span rounded to <see cref="Step"/>.</summary>
    public double? LargeStep { get; set; }

    /// <summary>Minimum separation between the two thumbs in <see cref="Step"/> increments (default 0).</summary>
    public int MinStepsBetweenThumbs { get; set; }

    /// <summary>Controlled lower bound of the selected range (null = uncontrolled).</summary>
    public double? RangeStart { get; set; }

    /// <summary>Controlled upper bound of the selected range (null = uncontrolled).</summary>
    public double? RangeEnd { get; set; }

    /// <summary>Initial lower bound in uncontrolled mode (defaults to 25% of span snapped to step).</summary>
    public double DefaultStart
    {
        get => _defaultStart ?? ComputeDefaultStart();
        set => _defaultStart = value;
    }

    /// <summary>Initial upper bound in uncontrolled mode (defaults to 75% of span snapped to step).</summary>
    public double DefaultEnd
    {
        get => _defaultEnd ?? ComputeDefaultEnd();
        set => _defaultEnd = value;
    }

    /// <summary>Magnetic reference stops or quick-select range presets displayed below the scale.</summary>
    public IReadOnlyList<LensRangePreset>? Presets { get; set; }

    /// <summary>Horizontal pull radius of each magnetic preset in logical pixels (default 16; &lt;= 0 disables pull).</summary>
    public double MagnetRadius { get; set; } = 16.0;

    /// <summary>Optional value formatter for floating bubbles and accessible status.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Accessible name override for the lower thumb; defaults to <c>"{Label}, minimum"</c>.</summary>
    public string? MinThumbLabel { get; set; }

    /// <summary>Accessible name override for the upper thumb; defaults to <c>"{Label}, maximum"</c>.</summary>
    public string? MaxThumbLabel { get; set; }

    /// <summary>Optional color override for ticks inside the range and held preset dots (defaults to <c>ControlOn</c>).</summary>
    public Color? AccentColor { get; set; }

    /// <summary>
    /// Optional explicit tick count. When not explicitly assigned, tick count adapts responsively to track width
    /// (~7px spacing, matching official Arc).
    /// </summary>
    public int TickCount
    {
        get => _explicitTickCount ?? 41;
        set => _explicitTickCount = value;
    }

    /// <summary>Disables pointer, keyboard, and preset interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Raised whenever either bound changes (backwards-compatible alias for <see cref="OnValueChanged"/>).</summary>
    public Action<double, double>? RangeChanged { get; set; }

    /// <summary>Raised whenever either bound changes during drag, keyboard input, preset activation, or <see cref="SetRange"/>.</summary>
    public Action<double, double>? OnValueChanged { get; set; }

    /// <summary>Raised once a drag completes, a key changes the range, or a preset is activated.</summary>
    public Action<double, double>? OnValueCommitted { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>
    /// Atomically updates both bounds in uncontrolled mode (or emits change callbacks), normalizing and clamping
    /// to <c>[Min, Max]</c> while respecting <see cref="MinStepsBetweenThumbs"/>.
    /// </summary>
    public void SetRange(double start, double end)
    {
        RecalculateFormat();
        if (!double.IsFinite(start)) start = _values[0];
        if (!double.IsFinite(end)) end = _values[1];
        NormalizePair(start, end, out double nStart, out double nEnd);
        ApplyNormalizedRange(nStart, nEnd, raiseEvent: true, animate: true);
    }

    protected override void OnUnmount()
    {
        StopLoop();
        _dragActive = false;
        _dragPointerId = -1;
        _dragIndex = -1;
        _hoveredThumb = -1;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        RecalculateFormat();
        RebuildResolvedPresets();

        bool scaleChanged = _lastPropMin != EffectiveMin
            || _lastPropMax != EffectiveMax
            || _lastPropStep != EffectiveStep
            || _lastPropMinSteps != MinStepsBetweenThumbs;
        _lastPropMin = EffectiveMin;
        _lastPropMax = EffectiveMax;
        _lastPropStep = EffectiveStep;
        _lastPropMinSteps = MinStepsBetweenThumbs;

        if (!_initialized)
        {
            _initialized = true;
            double initStart = RangeStart ?? DefaultStart;
            double initEnd = RangeEnd ?? DefaultEnd;
            NormalizePair(initStart, initEnd, out double s0, out double s1);
            _values[0] = s0;
            _values[1] = s1;
            _lastControlledStart = RangeStart;
            _lastControlledEnd = RangeEnd;
            SnapMotionToTargets();
        }
        else if (scaleChanged)
        {
            double rawStart = RangeStart ?? _values[0];
            double rawEnd = RangeEnd ?? _values[1];
            NormalizePair(rawStart, rawEnd, out double s0, out double s1);
            _values[0] = s0;
            _values[1] = s1;
            _lastControlledStart = RangeStart;
            _lastControlledEnd = RangeEnd;
            RetargetThumbs(animate: false);
        }
        else if (RangeStart.HasValue || RangeEnd.HasValue)
        {
            bool controlledChanged = RangeStart != _lastControlledStart || RangeEnd != _lastControlledEnd;
            _lastControlledStart = RangeStart;
            _lastControlledEnd = RangeEnd;
            if (controlledChanged)
            {
                double rawStart = RangeStart ?? _values[0];
                double rawEnd = RangeEnd ?? _values[1];
                NormalizePair(rawStart, rawEnd, out double s0, out double s1);
                bool valuesChanged = s0 != _values[0] || s1 != _values[1];
                _values[0] = s0;
                _values[1] = s1;
                if (valuesChanged)
                {
                    RetargetThumbs(animate: true);
                }
            }
        }

        if (Disabled && _dragActive)
        {
            _dragActive = false;
            _dragPointerId = -1;
            _dragIndex = -1;
            _hoveredThumb = -1;
            _heldPreset[0] = -1;
            _heldPreset[1] = -1;
            KickMotion();
        }

        // Bump PaintVersion only when tokens or visual props changed in Build()
        if (!ReferenceEquals(_lastTokens, tokens) || _lastAccentProp != AccentColor)
        {
            _lastTokens = tokens;
            _lastAccentProp = AccentColor;
            _paintVersion++;
        }

        _drawDelegate ??= PaintSurface;
        _boxChangedDelegate ??= OnSurfaceBoxChanged;

        float surfaceHeight = (float)(LensRangeRenderer.BubbleLaneHeight + LensRangeRenderer.ScaleHeight);

        var surface = new DrawingSurface(_drawDelegate)
        {
            Ref = _surfaceRef,
            Height = surfaceHeight,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            OnContentBoxChanged = _boxChangedDelegate,
            Class = ArcParts.Cn("block w-full select-none touch-none", Disabled ? "cursor-not-allowed" : "cursor-pointer"),
            OnPointerDown = OnSurfacePointerDown,
            OnPointerMove = OnSurfacePointerMove,
            OnPointerUp = OnSurfacePointerUp,
            OnPointerCancel = OnSurfacePointerCancel,
            OnPointerLeave = OnSurfacePointerLeave,
        };
        surface.Attributes["data-slot"] = "arc-lens-range-surface";

        double startPct = ToPosition(_values[0]) / LensRangeMath.TrackSpan * 100.0;
        double endPct = ToPosition(_values[1]) / LensRangeMath.TrackSpan * 100.0;
        string baseLabel = string.IsNullOrEmpty(Label) ? "Range" : Label;

        var startThumbBtn = new UIButton
        {
            Ref = _startThumbRef,
            Role = Role.Slider,
            Disabled = Disabled,
            Class = "pointer-events-none absolute bottom-1 h-9 w-5 -translate-x-1/2 rounded-pill bg-transparent border-0 p-0 outline-none",
            Style = FormattableString.Invariant($"left: {startPct:0.##}%;"),
            OnKeyDown = e => HandleThumbKey(e, 0),
            OnFocus = _ => OnThumbFocusChanged(0, true),
            OnBlur = _ => OnThumbFocusChanged(0, false),
        };
        startThumbBtn.Attributes["type"] = "button";
        startThumbBtn.Attributes["aria-label"] = MinThumbLabel ?? $"{baseLabel}, minimum";
        startThumbBtn.Attributes["aria-valuemin"] = LowOf(0).ToString("R", CultureInfo.InvariantCulture);
        startThumbBtn.Attributes["aria-valuemax"] = HighOf(0).ToString("R", CultureInfo.InvariantCulture);
        startThumbBtn.Attributes["aria-valuenow"] = _values[0].ToString("R", CultureInfo.InvariantCulture);
        startThumbBtn.Attributes["aria-valuetext"] = FormatValue(_values[0]);
        startThumbBtn.Attributes["data-slot"] = "arc-lens-range-start-thumb";

        var endThumbBtn = new UIButton
        {
            Ref = _endThumbRef,
            Role = Role.Slider,
            Disabled = Disabled,
            Class = "pointer-events-none absolute bottom-1 h-9 w-5 -translate-x-1/2 rounded-pill bg-transparent border-0 p-0 outline-none",
            Style = FormattableString.Invariant($"left: {endPct:0.##}%;"),
            OnKeyDown = e => HandleThumbKey(e, 1),
            OnFocus = _ => OnThumbFocusChanged(1, true),
            OnBlur = _ => OnThumbFocusChanged(1, false),
        };
        endThumbBtn.Attributes["type"] = "button";
        endThumbBtn.Attributes["aria-label"] = MaxThumbLabel ?? $"{baseLabel}, maximum";
        endThumbBtn.Attributes["aria-valuemin"] = LowOf(1).ToString("R", CultureInfo.InvariantCulture);
        endThumbBtn.Attributes["aria-valuemax"] = HighOf(1).ToString("R", CultureInfo.InvariantCulture);
        endThumbBtn.Attributes["aria-valuenow"] = _values[1].ToString("R", CultureInfo.InvariantCulture);
        endThumbBtn.Attributes["aria-valuetext"] = FormatValue(_values[1]);
        endThumbBtn.Attributes["data-slot"] = "arc-lens-range-end-thumb";

        var children = new NodeList(4);
        if (!string.IsNullOrEmpty(Label))
        {
            var labelText = new UIText(Label)
            {
                Class = "text-sm font-medium leading-[1.4] text-foreground truncate",
            };
            labelText.Attributes["data-slot"] = "arc-lens-range-label";
            children.Add(labelText);
        }

        var surfaceWrap = new Div
        {
            Class = "relative w-full",
            Children = [surface, startThumbBtn, endThumbBtn],
        };
        children.Add(surfaceWrap);

        // Official single-value magnetic preset label row (aligned beneath stop dots with anti-overlap spacing)
        if (_magneticPresets.Count > 0)
        {
            children.Add(BuildMagneticPresetRow());
        }

        // Legacy range preset chips (backwards-compatible with ParityTrack2Tests & DemosTrack2)
        if (_rangePresets.Count > 0)
        {
            children.Add(BuildRangePresetRow());
        }

        EvaluateFusionTarget(instant: !_primed || !CanAnimate);

        var root = ArcParts.Style(
            new Div { Ref = _rootRef, Children = children },
            "arc-lens-range",
            ArcParts.Cn("flex w-full flex-col gap-2.5", Disabled ? "opacity-50" : null),
            Class,
            Rest);
        root.Attributes["data-fused"] = _targetFused ? "true" : "false";
        root.Attributes["data-dragging"] = _dragActive ? "true" : "false";
        root.Attributes["data-presets"] = (_magneticPresets.Count > 0 || _rangePresets.Count > 0) ? "true" : "false";
        root.Attributes["data-headerless"] = string.IsNullOrEmpty(Label) ? "true" : "false";
        return root;
    }

    private Node BuildMagneticPresetRow()
    {
        int count = _magneticPresets.Count;
        var nodes = new NodeList(count);
        double surfaceW = _surfaceWidth > 20.0 ? _surfaceWidth : 480.0;
        double trackLeft = LensRangeRenderer.TrackInset;
        double trackW = Math.Max(1.0, surfaceW - 2.0 * LensRangeRenderer.TrackInset);

        // Two-pass anti-overlap nudging matching LensRange.Render.cs (ArrangePresetButtons)
        Span<double> estWidths = count <= 32 ? stackalloc double[count] : new double[count];
        Span<double> lefts = count <= 32 ? stackalloc double[count] : new double[count];
        double totalW = 0.0;
        for (int i = 0; i < count; i++)
        {
            estWidths[i] = Math.Max(28.0, _magneticPresets[i].Label.Length * 7.0 + 12.0);
            totalW += estWidths[i];
        }
        double gap = count > 1 ? Math.Clamp((surfaceW - totalW) / (count - 1), 2.0, 8.0) : 8.0;
        for (int i = 0; i < count; i++)
        {
            double frac = ToPosition(_magneticPresets[i].Value) / LensRangeMath.TrackSpan;
            double centerX = trackLeft + frac * trackW;
            double x = centerX - estWidths[i] * 0.5;
            if (i > 0) x = Math.Max(x, lefts[i - 1] + estWidths[i - 1] + gap);
            lefts[i] = Math.Max(0.0, x);
        }
        for (int i = count - 1; i >= 0; i--)
        {
            double limit = i == count - 1 ? surfaceW - estWidths[i] : lefts[i + 1] - gap - estWidths[i];
            lefts[i] = Math.Min(lefts[i], limit);
        }
        for (int i = 0; i < count; i++)
        {
            double floor = i == 0 ? 0.0 : lefts[i - 1] + estWidths[i - 1] + gap;
            lefts[i] = Math.Max(lefts[i], floor);
        }

        while (_magneticPresetRefs.Count < count)
        {
            _magneticPresetRefs.Add(new Ref<Element>());
        }

        for (int i = 0; i < count; i++)
        {
            var preset = _magneticPresets[i];
            if (string.IsNullOrEmpty(preset.Label)) continue;
            int idx = i;
            bool held = IsPresetHeld(idx);
            bool inRange = preset.Value >= _values[0] - 1e-9 && preset.Value <= _values[1] + 1e-9;
            double centerPct = ((lefts[i] + estWidths[i] * 0.5) / surfaceW) * 100.0;

            var btn = new UIButton(preset.Label)
            {
                Ref = _magneticPresetRefs[i],
                Disabled = Disabled,
                Class = ArcParts.Cn(
                    "absolute top-0 inline-flex h-6 -translate-x-1/2 items-center justify-center rounded-[6px] border-0 bg-transparent px-1.5 text-xs transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring whitespace-nowrap",
                    Disabled ? "cursor-not-allowed" : "cursor-pointer",
                    held ? "font-medium text-control-on" : inRange ? "text-secondary hover:text-foreground" : "text-muted hover:text-foreground"),
                Style = FormattableString.Invariant($"left: {Math.Clamp(centerPct, 4.0, 96.0):0.##}%;"),
                OnClick = _ => ActivateMagneticPreset(idx),
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["aria-label"] = $"{preset.Label}, {FormatValue(preset.Value)}";
            btn.Attributes["data-slot"] = "arc-lens-range-preset";
            nodes.Add(btn);
        }

        return new Div
        {
            Class = "relative h-6 w-full",
            Children = nodes,
        };
    }

    private Node BuildRangePresetRow()
    {
        var nodes = new NodeList(_rangePresets.Count);
        for (int i = 0; i < _rangePresets.Count; i++)
        {
            var preset = _rangePresets[i];
            int idx = i;
            bool active = Math.Abs(_values[0] - preset.Start) < 1e-6 && Math.Abs(_values[1] - preset.End) < 1e-6;
            var btn = new UIButton(preset.Label)
            {
                Disabled = Disabled,
                Class = ArcParts.Cn(
                    "inline-flex h-7 items-center rounded-pill border px-2.5 text-xs font-medium transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40",
                    Disabled ? "cursor-not-allowed" : "cursor-pointer",
                    active
                        ? "border-accent bg-accent-subtle text-accent"
                        : "border-border bg-surface text-secondary hover:border-border-strong hover:text-foreground"),
                OnClick = _ => ActivateRangePreset(idx),
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = "arc-lens-range-preset";
            nodes.Add(btn);
        }
        return new Div { Class = "flex flex-wrap items-center gap-1.5 pt-1", Children = nodes };
    }

    #region Painting & Geometry

    private void OnSurfaceBoxChanged(Rect box, float scale)
    {
        if (box.Width > 1f)
        {
            _surfaceWidth = box.Width;
            if (!_primed)
            {
                _primed = true;
                SnapMotionToTargets();
            }
            else
            {
                EvaluateFusionTarget(instant: !CanAnimate);
                KickMotion();
            }
            InvalidateSurfacePaint();
        }
    }

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.Tokens;
        var box = ctx.ContentBox;
        if (box.Width <= 2f || box.Height <= 2f)
        {
            return;
        }

        _surfaceWidth = box.Width;
        bool textsChanged = _renderer.EnsureBubbleLayouts(
            ctx.TextEngine,
            FormatValue(_values[0]),
            FormatValue(_values[1]),
            FormatFusedRange(),
            tokens.Background);

        bool firstPrime = !_primed;
        if (firstPrime)
        {
            _primed = true;
            SetBubbleWidthTargets(_renderer.MeasuredMinWidth, _renderer.MeasuredMaxWidth, _renderer.MeasuredFusedWidth, instant: true);
            SnapMotionToTargets();
        }
        else if (textsChanged)
        {
            SetBubbleWidthTargets(_renderer.MeasuredMinWidth, _renderer.MeasuredMaxWidth, _renderer.MeasuredFusedWidth, instant: !CanAnimate);
        }

        Color accent = AccentColor ?? tokens.ControlOn;
        var paintState = new LensRangeRenderer.PaintState
        {
            Tokens = tokens,
            Accent = accent,
            ExplicitTickCount = _explicitTickCount,
            Thumb0Pos = _thumbPos[0].Value,
            Thumb1Pos = _thumbPos[1].Value,
            Bubble0Pos = _bubblePos[0].Value,
            Bubble1Pos = _bubblePos[1].Value,
            Bubble0Width = _bubbleWidth[0].Value,
            Bubble1Width = _bubbleWidth[1].Value,
            FusedBubbleWidth = _fusedBubbleWidth.Value,
            LensStrength0 = _lensStrength[0].Value,
            LensStrength1 = _lensStrength[1].Value,
            Fusion = _fusion.Value,
            LastActiveThumb = _lastActive,
            Thumb0ShowRing = _thumbFocused[0] && _thumbShowRing[0],
            Thumb1ShowRing = _thumbFocused[1] && _thumbShowRing[1],
            Value0 = _values[0],
            Value1 = _values[1],
            ValueToPosition = ToPosition,
            MagneticPresets = _magneticPresets,
            PresetGlow = PresetGlowOf,
            PresetPulseScale = PresetPulseScale,
        };

        _renderer.Render(ctx.DrawingContext, box, in paintState);
    }

    private void InvalidateSurfacePaint()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
    }

    private double TrackWidth => Math.Max(1.0, (_surfaceWidth > 2.0 ? _surfaceWidth : 480.0) - 2.0 * LensRangeRenderer.TrackInset);

    private double ToPixel(double position)
        => LensRangeRenderer.TrackInset + (position / LensRangeMath.TrackSpan) * TrackWidth;

    private double ToPositionFromPixel(double pixelX)
        => ((pixelX - LensRangeRenderer.TrackInset) / TrackWidth) * LensRangeMath.TrackSpan;

    private bool TryGetLocalPoint(PointerEvent e, out Point localPoint)
    {
        localPoint = default;
        if (_surfaceRef.Current is not { IsAttached: true } el)
        {
            return false;
        }
        var rect = el.GetBoundingClientRect();
        if (!rect.IsFinite || rect.Width <= 1f)
        {
            return false;
        }
        _surfaceWidth = rect.Width;
        localPoint = new Point(e.Position.X - rect.X, e.Position.Y - rect.Y);
        return true;
    }

    #endregion

    #region Scale & Value Math

    internal double EffectiveMin => double.IsFinite(_min) ? _min : 0.0;

    internal double EffectiveMax
    {
        get
        {
            double min = EffectiveMin;
            double max = double.IsFinite(_max) ? _max : min;
            return Math.Max(min, max);
        }
    }

    internal double EffectiveStep => Step > 0.0 && double.IsFinite(Step) ? Step : 1.0;

    internal double EffectiveLargeStep
    {
        get
        {
            double step = EffectiveStep;
            if (LargeStep is { } explicitLarge && explicitLarge > 0.0 && double.IsFinite(explicitLarge))
            {
                double snapped = Math.Round(explicitLarge / step) * step;
                return Math.Max(step, Math.Round(snapped, Math.Clamp(_decimals, 0, 15)));
            }
            return LensRangeMath.DefaultLargeStep(EffectiveMin, EffectiveMax, step, _decimals);
        }
    }

    internal double Gap => Math.Max(0, MinStepsBetweenThumbs) * EffectiveStep;

    internal double ToPosition(double value)
    {
        double min = EffectiveMin;
        double max = EffectiveMax;
        if (max <= min) return 0.0;
        return Math.Clamp((value - min) / (max - min), 0.0, 1.0) * LensRangeMath.TrackSpan;
    }

    internal double ValueAt(double position)
    {
        double min = EffectiveMin;
        double max = EffectiveMax;
        if (max <= min) return min;
        return min + (position / LensRangeMath.TrackSpan) * (max - min);
    }

    internal double LowOf(int index) => index == 1 ? Math.Min(EffectiveMax, _values[0] + Gap) : EffectiveMin;

    internal double HighOf(int index) => index == 0 ? Math.Max(EffectiveMin, _values[1] - Gap) : EffectiveMax;

    internal double Settle(int index, double input)
    {
        double min = EffectiveMin;
        double max = EffectiveMax;
        double snapped = LensRangeMath.Snap(Math.Clamp(input, min, max), min, EffectiveStep, _decimals);
        double low = LowOf(index);
        double high = HighOf(index);
        if (high < low) return Math.Clamp(low, min, max);
        return Math.Clamp(snapped, low, high);
    }

    internal string FormatValue(double value)
    {
        if (ValueFormatter is { } formatter)
        {
            return formatter(value) ?? string.Empty;
        }
        return value.ToString(_format, s_culture);
    }

    internal string FormatFusedRange() => $"{FormatValue(_values[0])} – {FormatValue(_values[1])}";

    private void RecalculateFormat()
    {
        _decimals = Math.Clamp(Math.Max(LensRangeMath.DecimalsOf(EffectiveStep), LensRangeMath.DecimalsOf(EffectiveMin)), 0, 15);
        _format = "N" + _decimals.ToString(CultureInfo.InvariantCulture);
    }

    private double ComputeDefaultStart()
    {
        double min = EffectiveMin;
        double max = EffectiveMax;
        if (max <= min) return min;
        return LensRangeMath.Snap(min + (max - min) * 0.25, min, EffectiveStep, _decimals);
    }

    private double ComputeDefaultEnd()
    {
        double min = EffectiveMin;
        double max = EffectiveMax;
        if (max <= min) return min;
        return LensRangeMath.Snap(min + (max - min) * 0.75, min, EffectiveStep, _decimals);
    }

    private void NormalizePair(double rawStart, double rawEnd, out double start, out double end)
    {
        double min = EffectiveMin;
        double max = EffectiveMax;
        double lo = Math.Clamp(Math.Min(rawStart, rawEnd), min, max);
        double hi = Math.Clamp(Math.Max(rawStart, rawEnd), min, max);
        double gap = Gap;
        if (hi - lo < gap)
        {
            hi = Math.Min(max, lo + gap);
            if (hi - lo < gap)
            {
                lo = Math.Max(min, hi - gap);
            }
        }
        start = lo;
        end = hi;
    }

    private void RebuildResolvedPresets()
    {
        _magneticPresets.Clear();
        _rangePresets.Clear();
        double min = EffectiveMin;
        double max = EffectiveMax;
        if (Presets is { Count: > 0 } list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                var p = list[i];
                if (p is null) continue;
                if (p.IsRangePreset)
                {
                    _rangePresets.Add(p);
                }
                else if (double.IsFinite(p.Value) && p.Value >= min && p.Value <= max)
                {
                    _magneticPresets.Add(p);
                }
            }
            _magneticPresets.Sort(static (a, b) => a.Value.CompareTo(b.Value));
        }

        if (_presetPulseProgress.Length != _magneticPresets.Count)
        {
            _presetPulseProgress = _magneticPresets.Count == 0 ? [] : new double[_magneticPresets.Count];
            _presetGlow = _magneticPresets.Count == 0 ? [] : new LensRangeMath.LensSpring[_magneticPresets.Count];
            _heldPreset[0] = -1;
            _heldPreset[1] = -1;
        }
    }

    private void ApplyNormalizedRange(double start, double end, bool raiseEvent, bool animate)
    {
        bool changed = start != _values[0] || end != _values[1];
        _values[0] = start;
        _values[1] = end;
        RetargetThumbs(animate);
        EvaluateFusionTarget(instant: !CanAnimate);
        SyncImperativeAttributes();
        InvalidateSurfacePaint();
        if (changed && raiseEvent)
        {
            RaiseChanged(start, end);
        }
    }

    private bool CommitThumb(int index, double next)
    {
        if (_values[index] == next)
        {
            return false;
        }
        _values[index] = next;
        EvaluateFusionTarget(instant: !CanAnimate);
        SyncImperativeAttributes();
        InvalidateSurfacePaint();
        RaiseChanged(_values[0], _values[1]);
        return true;
    }

    private void RaiseChanged(double start, double end)
    {
        RangeChanged?.Invoke(start, end);
        OnValueChanged?.Invoke(start, end);
    }

    private void RaiseCommitted()
    {
        OnValueCommitted?.Invoke(_values[0], _values[1]);
    }

    private void SyncImperativeAttributes()
    {
        if (_rootRef.Current is { IsAttached: true } rootEl)
        {
            rootEl.SetAttributeOverride("data-fused", _targetFused ? "true" : "false");
            rootEl.SetAttributeOverride("data-dragging", _dragActive ? "true" : "false");
        }
        if (_startThumbRef.Current is { IsAttached: true } t0)
        {
            t0.SetAttributeOverride("aria-valuemin", LowOf(0).ToString("R", CultureInfo.InvariantCulture));
            t0.SetAttributeOverride("aria-valuemax", HighOf(0).ToString("R", CultureInfo.InvariantCulture));
            t0.SetAttributeOverride("aria-valuenow", _values[0].ToString("R", CultureInfo.InvariantCulture));
            t0.SetAttributeOverride("aria-valuetext", FormatValue(_values[0]));
        }
        if (_endThumbRef.Current is { IsAttached: true } t1)
        {
            t1.SetAttributeOverride("aria-valuemin", LowOf(1).ToString("R", CultureInfo.InvariantCulture));
            t1.SetAttributeOverride("aria-valuemax", HighOf(1).ToString("R", CultureInfo.InvariantCulture));
            t1.SetAttributeOverride("aria-valuenow", _values[1].ToString("R", CultureInfo.InvariantCulture));
            t1.SetAttributeOverride("aria-valuetext", FormatValue(_values[1]));
        }

        if (_magneticPresets.Count > 0)
        {
            var tokens = _lastTokens ?? ArcDesignTokens.Compute(ArcThemeManager.Peek());
            Color accent = AccentColor ?? tokens.ControlOn;
            string accentCss = Oklch.ToCssHex(accent);
            string inRangeCss = Oklch.ToCssHex(tokens.TextSecondary);
            string mutedCss = Oklch.ToCssHex(tokens.TextMuted);
            int limit = Math.Min(_magneticPresets.Count, _magneticPresetRefs.Count);
            for (int i = 0; i < limit; i++)
            {
                if (_magneticPresetRefs[i].Current is not { IsAttached: true } btnEl) continue;
                bool held = IsPresetHeld(i);
                bool inRange = _magneticPresets[i].Value >= _values[0] - 1e-9 && _magneticPresets[i].Value <= _values[1] + 1e-9;
                btnEl.SetStyleOverride("color", held ? accentCss : inRange ? inRangeCss : mutedCss);
                btnEl.SetStyleOverride("font-weight", held ? "600" : "400");
            }
        }
    }

    #endregion

    #region Motion & Spring Solver

    private bool CanAnimate => IsMounted && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

    private void InitializeMotionDefaults()
    {
        double p0 = ToPosition(_values[0]);
        double p1 = ToPosition(_values[1]);
        _thumbPos[0].Jump(p0);
        _thumbPos[1].Jump(p1);
        _bubblePos[0].Jump(p0);
        _bubblePos[1].Jump(p1);
        _lensStrength[0].Jump(LensRangeMath.LensStrengthRest);
        _lensStrength[1].Jump(LensRangeMath.LensStrengthRest);
        _bubbleWidth[0].Jump(LensRangeRenderer.BubbleMinWidth);
        _bubbleWidth[1].Jump(LensRangeRenderer.BubbleMinWidth);
        _fusedBubbleWidth.Jump(84.0);
        _fusion.Jump(0.0);
    }

    private void UpdateLensTargets()
    {
        for (int i = 0; i < 2; i++)
        {
            double target;
            if (_dragActive && _dragIndex == i)
            {
                target = LensRangeMath.LensStrengthDrag;
            }
            else if (_hoveredThumb == i || _thumbFocused[i])
            {
                target = LensRangeMath.LensStrengthHover;
            }
            else
            {
                target = LensRangeMath.LensStrengthRest;
            }
            _lensStrength[i].Target = target;
        }
    }

    private void UpdatePresetGlowTargets()
    {
        for (int i = 0; i < _presetGlow.Length; i++)
        {
            _presetGlow[i].Target = IsPresetHeld(i) ? 1.0 : 0.0;
        }
    }

    private void RetargetThumbs(bool animate)
    {
        double p0 = ToPosition(_values[0]);
        double p1 = ToPosition(_values[1]);
        if (!(_dragActive && _dragIndex == 0))
        {
            _thumbPos[0].Target = p0;
            _thumbGliding[0] = animate && CanAnimate && _primed;
            if (!_thumbGliding[0])
            {
                _thumbPos[0].Jump(p0);
                _bubblePos[0].Target = p0;
                if (!CanAnimate || !_primed) _bubblePos[0].Jump(p0);
            }
        }
        if (!(_dragActive && _dragIndex == 1))
        {
            _thumbPos[1].Target = p1;
            _thumbGliding[1] = animate && CanAnimate && _primed;
            if (!_thumbGliding[1])
            {
                _thumbPos[1].Jump(p1);
                _bubblePos[1].Target = p1;
                if (!CanAnimate || !_primed) _bubblePos[1].Jump(p1);
            }
        }
        EvaluateFusionTarget(instant: !CanAnimate || !_primed);
        KickMotion();
    }

    private void SetBubbleWidthTargets(double minWidth, double maxWidth, double fusedWidth, bool instant)
    {
        _bubbleWidth[0].Target = minWidth;
        _bubbleWidth[1].Target = maxWidth;
        _fusedBubbleWidth.Target = fusedWidth;
        if (instant || !CanAnimate || !_primed)
        {
            _bubbleWidth[0].Jump(minWidth);
            _bubbleWidth[1].Jump(maxWidth);
            _fusedBubbleWidth.Jump(fusedWidth);
        }
        EvaluateFusionTarget(instant: instant || !CanAnimate || !_primed);
        KickMotion();
    }

    private bool ComputeShouldFuse(double pos0, double pos1, bool currentState)
    {
        double surfaceW = _surfaceWidth > 2.0 ? _surfaceWidth : 480.0;
        double trackW = Math.Max(1.0, surfaceW - 2.0 * LensRangeRenderer.TrackInset);
        double w0 = Math.Max(LensRangeRenderer.BubbleMinWidth, _bubbleWidth[0].Target);
        double w1 = Math.Max(LensRangeRenderer.BubbleMinWidth, _bubbleWidth[1].Target);
        double raw0 = LensRangeRenderer.TrackInset + (pos0 / LensRangeMath.TrackSpan) * trackW;
        double raw1 = LensRangeRenderer.TrackInset + (pos1 / LensRangeMath.TrackSpan) * trackW;
        double c0 = Math.Clamp(raw0, w0 * 0.5, Math.Max(w0 * 0.5, surfaceW - w0 * 0.5));
        double c1 = Math.Clamp(raw1, w1 * 0.5, Math.Max(w1 * 0.5, surfaceW - w1 * 0.5));
        double gap = (c1 - w1 * 0.5) - (c0 + w0 * 0.5);
        return currentState ? gap < LensRangeMath.UnfuseGapPx : gap < LensRangeMath.FuseGapPx;
    }

    private void EvaluateFusionTarget(bool instant)
    {
        _targetFused = ComputeShouldFuse(ToPosition(_values[0]), ToPosition(_values[1]), _targetFused);
        bool visualShouldFuse = ComputeShouldFuse(_bubblePos[0].Value, _bubblePos[1].Value, _isFused);
        if (visualShouldFuse != _isFused)
        {
            _isFused = visualShouldFuse;
        }
        _fusion.Target = visualShouldFuse ? 1.0 : 0.0;
        if (instant)
        {
            _isFused = _targetFused;
            _fusion.Jump(_targetFused ? 1.0 : 0.0);
        }
    }

    private void PulsePreset(int resolvedIndex)
    {
        if (!CanAnimate || resolvedIndex < 0 || resolvedIndex >= _presetPulseProgress.Length)
        {
            return;
        }
        _presetPulseProgress[resolvedIndex] = 0.0001;
        KickMotion();
    }

    private void KickMotion()
    {
        UpdateLensTargets();
        UpdatePresetGlowTargets();
        if (!CanAnimate)
        {
            SnapMotionToTargets();
            InvalidateSurfacePaint();
            return;
        }
        if (IsAnySpringMoving())
        {
            EnsureLoop();
        }
        else
        {
            InvalidateSurfacePaint();
        }
    }

    private void SnapMotionToTargets()
    {
        UpdateLensTargets();
        UpdatePresetGlowTargets();
        for (int i = 0; i < 2; i++)
        {
            double pos = _dragActive && _dragIndex == i ? _thumbPos[i].Target : ToPosition(_values[i]);
            _thumbPos[i].Jump(pos);
            _thumbGliding[i] = false;
            _bubblePos[i].Jump(pos);
            _lensStrength[i].Jump(_lensStrength[i].Target);
            _bubbleWidth[i].Jump(_bubbleWidth[i].Target);
        }
        _fusedBubbleWidth.Jump(_fusedBubbleWidth.Target);
        EvaluateFusionTarget(instant: true);
        _fusion.Jump(_fusion.Target);
        for (int i = 0; i < _presetGlow.Length; i++)
        {
            _presetGlow[i].Jump(_presetGlow[i].Target);
            _presetPulseProgress[i] = 0.0;
        }
    }

    private void EnsureLoop()
    {
        if (_loopTimer is not null || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _loopTimer = clock.ScheduleFrame(_frameTick ??= OnMotionTick);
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
        if (!CanAnimate)
        {
            SnapMotionToTargets();
            InvalidateSurfacePaint();
            return;
        }

        double dt = s_frameInterval.TotalSeconds;
        if (Root?.Clock is { } clock)
        {
            TimeSpan now = clock.Now;
            if (_hasLastTickTime)
            {
                double elapsed = (now - _lastTickTime).TotalSeconds;
                if (elapsed > 1e-6) dt = elapsed;
            }
            _lastTickTime = now;
            _hasLastTickTime = true;
        }

        double clampedDt = Math.Clamp(dt, 0.0, LensRangeMath.MaxFrameDt);
        double remaining = clampedDt;
        bool stillMoving = false;
        while (remaining > 1e-6)
        {
            double step = Math.Min(remaining, LensRangeMath.FixedDt);
            remaining -= step;
            stillMoving = StepAllSprings(step);
        }
        if (clampedDt <= 1e-6)
        {
            stillMoving = IsAnySpringMoving();
        }

        InvalidateSurfacePaint();

        if (stillMoving && Root?.Clock is { } nextClock)
        {
            _loopTimer = nextClock.ScheduleFrame(_frameTick ??= OnMotionTick);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    private bool StepAllSprings(double dt)
    {
        bool moving = false;
        for (int i = 0; i < 2; i++)
        {
            bool directLocked = _dragActive && _dragIndex == i && !_thumbGliding[i];
            if (!directLocked)
            {
                bool thumbMoving = _thumbPos[i].Step(LensRangeMath.ThumbSpring, dt, posEps: 0.05, velEps: 0.5);
                if (!thumbMoving && _thumbGliding[i])
                {
                    _thumbGliding[i] = false;
                }
                moving |= thumbMoving;
            }
            moving |= _lensStrength[i].Step(LensRangeMath.LensStrengthSpring, dt, posEps: 0.001, velEps: 0.005);
            _bubblePos[i].Target = _thumbPos[i].Value;
            moving |= _bubblePos[i].Step(LensRangeMath.BubbleTrailSpring, dt, posEps: 0.05, velEps: 0.5);
            moving |= _bubbleWidth[i].Step(LensRangeMath.BubbleWidthSpring, dt, posEps: 0.05, velEps: 0.5);
        }
        moving |= _fusedBubbleWidth.Step(LensRangeMath.BubbleWidthSpring, dt, posEps: 0.05, velEps: 0.5);
        EvaluateFusionTarget(instant: false);
        moving |= _fusion.Step(LensRangeMath.FusionSpring, dt, posEps: 0.001, velEps: 0.005);
        for (int i = 0; i < _presetGlow.Length; i++)
        {
            moving |= _presetGlow[i].Step(LensRangeMath.PresetGlowSpring, dt, posEps: 0.002, velEps: 0.01);
            double p = _presetPulseProgress[i];
            if (p > 0.0)
            {
                p += dt / LensRangeMath.PulseDurationSeconds;
                if (p >= 1.0)
                {
                    _presetPulseProgress[i] = 0.0;
                }
                else
                {
                    _presetPulseProgress[i] = p;
                    moving = true;
                }
            }
        }
        return moving;
    }

    private bool IsAnySpringMoving()
    {
        for (int i = 0; i < 2; i++)
        {
            if (_thumbPos[i].IsMoving(0.05, 0.5)
                || _lensStrength[i].IsMoving(0.001, 0.005)
                || _bubblePos[i].IsMoving(0.05, 0.5)
                || _bubbleWidth[i].IsMoving(0.05, 0.5))
            {
                return true;
            }
        }
        if (_fusedBubbleWidth.IsMoving(0.05, 0.5) || _fusion.IsMoving(0.001, 0.005))
        {
            return true;
        }
        for (int i = 0; i < _presetGlow.Length; i++)
        {
            if (_presetGlow[i].IsMoving(0.002, 0.01) || _presetPulseProgress[i] > 0.0)
            {
                return true;
            }
        }
        return false;
    }

    #endregion

    #region Pointer, Keyboard & Preset Input

    private int NearestThumb(double position)
    {
        double p0 = ToPosition(_values[0]);
        double p1 = ToPosition(_values[1]);
        double d0 = Math.Abs(position - p0);
        double d1 = Math.Abs(position - p1);
        if (Math.Abs(d0 - d1) < 1e-9)
        {
            return position <= p0 ? 0 : 1;
        }
        return d0 < d1 ? 0 : 1;
    }

    private bool IsOverThumb(int index, Point point)
    {
        if (point.Y < LensRangeRenderer.BubbleLaneHeight - 6.0 || point.Y > LensRangeRenderer.ScaleBottomY + 12.0)
        {
            return false;
        }
        double thumbX = ToPixel(_thumbPos[index].Value);
        return Math.Abs(point.X - thumbX) <= LensRangeMath.ThumbHitHalfWidth;
    }

    private int GrabbedThumb(Point point)
    {
        int other = 1 - _lastActive;
        if (IsOverThumb(_lastActive, point)) return _lastActive;
        if (IsOverThumb(other, point)) return other;
        return -1;
    }

    private int FindMagneticPreset(double clampedPx, double lowValue, double highValue)
    {
        double radius = MagnetRadius;
        if (radius <= 0.0 || !double.IsFinite(radius) || _magneticPresets.Count == 0)
        {
            return -1;
        }
        int best = -1;
        double bestDist = radius + 1.0;
        for (int i = 0; i < _magneticPresets.Count; i++)
        {
            double value = _magneticPresets[i].Value;
            if (value < lowValue || value > highValue) continue;
            double presetPx = ToPixel(ToPosition(value));
            double dist = Math.Abs(clampedPx - presetPx);
            if (dist <= radius && dist < bestDist)
            {
                best = i;
                bestDist = dist;
            }
        }
        return best;
    }

    private void OnSurfacePointerDown(PointerEvent e)
    {
        if (Disabled || (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left))
        {
            return;
        }
        if (!TryGetLocalPoint(e, out var point))
        {
            return;
        }
        if (point.Y > LensRangeRenderer.ScaleBottomY + 14.0)
        {
            return;
        }

        double at = ToPositionFromPixel(point.X);
        int grabbed = GrabbedThumb(point);
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        e.PreventDefault();

        _dragActive = true;
        _dragPointerId = e.PointerId;
        _dragIndex = -1;
        _dragGrab = 0.0;
        _dragStartX = point.X;

        if (grabbed >= 0 && _values[1] - _values[0] <= Gap)
        {
            // Stacked thumbs wait for horizontal drag direction before picking which thumb moves.
            FocusThumb(grabbed, showRing: false);
            return;
        }

        int index = grabbed >= 0 ? grabbed : NearestThumb(at);
        BeginDrag(index, at, pressOnScale: grabbed < 0);
    }

    private void BeginDrag(int index, double at, bool pressOnScale)
    {
        _dragIndex = index;
        double from = _thumbPos[index].Value;
        _dragGrab = pressOnScale ? 0.0 : at - from;
        _lastActive = index;
        FocusThumb(index, showRing: false);
        SyncImperativeAttributes();

        if (pressOnScale)
        {
            _thumbGliding[index] = CanAnimate;
            FollowDrag(at, isInitialScalePress: true);
        }
        else
        {
            _thumbGliding[index] = false;
            KickMotion();
            InvalidateSurfacePaint();
        }
    }

    private void FollowDrag(double at, bool isInitialScalePress = false)
    {
        int index = _dragIndex;
        if (index < 0) return;

        double rawPos = at - _dragGrab;
        double lowVal = LowOf(index);
        double highVal = HighOf(index);
        double lowPos = ToPosition(lowVal);
        double highPos = ToPosition(highVal);
        double clampedPos = Math.Clamp(rawPos, Math.Min(lowPos, highPos), Math.Max(lowPos, highPos));
        double clampedPx = ToPixel(clampedPos);
        int presetIdx = FindMagneticPreset(clampedPx, lowVal, highVal);

        if (presetIdx >= 0)
        {
            double presetVal = _magneticPresets[presetIdx].Value;
            double presetPos = ToPosition(presetVal);
            double presetPx = ToPixel(presetPos);
            double distPx = clampedPx - presetPx;
            double visualPos;
            if (CanAnimate)
            {
                double radius = Math.Max(1.0, MagnetRadius);
                double u = Math.Clamp(Math.Abs(distPx) / radius, 0.0, 1.0);
                double visualPx = presetPx + Math.Sign(distPx) * radius * LensRangeMath.DetentVisualTravel * Math.Pow(u, LensRangeMath.DetentPower);
                visualPos = ToPositionFromPixel(visualPx);
            }
            else
            {
                visualPos = presetPos;
            }

            bool newlyCaught = _heldPreset[index] != presetIdx;
            _heldPreset[index] = presetIdx;
            if (newlyCaught)
            {
                PulsePreset(presetIdx);
                if (CanAnimate) _thumbGliding[index] = true;
            }

            if ((_thumbGliding[index] || isInitialScalePress) && CanAnimate)
            {
                _thumbPos[index].Target = visualPos;
            }
            else
            {
                _thumbPos[index].Jump(visualPos);
                _thumbGliding[index] = false;
            }
            _bubblePos[index].Target = _thumbPos[index].Value;
            CommitThumb(index, presetVal);
        }
        else
        {
            bool brokeFree = _heldPreset[index] >= 0;
            _heldPreset[index] = -1;
            if (brokeFree && CanAnimate)
            {
                _thumbGliding[index] = true;
            }
            if ((_thumbGliding[index] || isInitialScalePress) && CanAnimate)
            {
                _thumbPos[index].Target = clampedPos;
            }
            else
            {
                _thumbPos[index].Jump(clampedPos);
                _thumbGliding[index] = false;
            }
            _bubblePos[index].Target = _thumbPos[index].Value;
            CommitThumb(index, Settle(index, ValueAt(clampedPos)));
        }

        EvaluateFusionTarget(instant: !CanAnimate);
        KickMotion();
        InvalidateSurfacePaint();
    }

    private void OnSurfacePointerMove(PointerEvent e)
    {
        if (!TryGetLocalPoint(e, out var point))
        {
            return;
        }

        if (_dragActive && e.PointerId == _dragPointerId)
        {
            double at = ToPositionFromPixel(point.X);
            if (_dragIndex < 0)
            {
                double dx = point.X - _dragStartX;
                if (Math.Abs(dx) < LensRangeMath.StackedPickDistance)
                {
                    return;
                }
                int chosen = dx < 0.0 ? 0 : 1;
                double startAt = ToPositionFromPixel(_dragStartX);
                BeginDrag(chosen, startAt, pressOnScale: false);
            }
            FollowDrag(at);
            return;
        }

        if (Disabled || e.PointerType == PointerType.Touch)
        {
            if (_hoveredThumb != -1)
            {
                _hoveredThumb = -1;
                KickMotion();
            }
            return;
        }

        int hovered = GrabbedThumb(point);
        if (hovered != _hoveredThumb)
        {
            _hoveredThumb = hovered;
            KickMotion();
        }
    }

    private void OnSurfacePointerUp(PointerEvent e)
    {
        if (!_dragActive || e.PointerId != _dragPointerId) return;
        TryGetLocalPoint(e, out var pt);
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        EndDrag(pt);
    }

    private void OnSurfacePointerCancel(PointerEvent e)
    {
        if (!_dragActive || e.PointerId != _dragPointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        EndDrag(null);
    }

    private void OnSurfacePointerLeave(PointerEvent e)
    {
        if (_hoveredThumb != -1)
        {
            _hoveredThumb = -1;
            KickMotion();
        }
    }

    private void EndDrag(Point? releasePoint)
    {
        _dragActive = false;
        _dragPointerId = -1;
        int index = _dragIndex;
        _dragIndex = -1;

        _hoveredThumb = releasePoint is { } pt && !Disabled ? GrabbedThumb(pt) : -1;
        SyncImperativeAttributes();

        if (index < 0)
        {
            KickMotion();
            return;
        }

        _heldPreset[index] = -1;
        double finalPos = ToPosition(_values[index]);
        _thumbPos[index].Target = finalPos;
        _thumbGliding[index] = CanAnimate;
        if (!CanAnimate)
        {
            _thumbPos[index].Jump(finalPos);
            _bubblePos[index].Jump(finalPos);
        }
        else
        {
            _bubblePos[index].Target = _thumbPos[index].Value;
        }

        EvaluateFusionTarget(instant: !CanAnimate);
        KickMotion();
        InvalidateSurfacePaint();
        RaiseCommitted();
    }

    private void FocusThumb(int index, bool showRing)
    {
        _thumbShowRing[index] = showRing;
        var el = index == 0 ? _startThumbRef.Current : _endThumbRef.Current;
        if (el is { IsAttached: true })
        {
            el.Focus();
        }
    }

    private void OnThumbFocusChanged(int index, bool focused)
    {
        if (index < 0 || index >= 2) return;
        if (!focused)
        {
            _thumbShowRing[index] = false;
        }
        if (_thumbFocused[index] != focused)
        {
            _thumbFocused[index] = focused;
            KickMotion();
            InvalidateSurfacePaint();
        }
    }

    private void HandleThumbKey(KeyEvent e, int index)
    {
        if (Disabled) return;
        if ((e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta | KeyModifiers.AltGraph)) != 0)
        {
            return;
        }

        double now = _values[index];
        bool shift = (e.Modifiers & KeyModifiers.Shift) != 0;
        double step = EffectiveStep;
        double large = EffectiveLargeStep;
        double wanted;

        switch (e.Key)
        {
            case "ArrowRight" or "ArrowUp":
                wanted = now + (shift ? large : step);
                break;
            case "ArrowLeft" or "ArrowDown":
                wanted = now - (shift ? large : step);
                break;
            case "PageUp":
                wanted = now + large;
                break;
            case "PageDown":
                wanted = now - large;
                break;
            case "Home":
                wanted = LowOf(index);
                break;
            case "End":
                wanted = HighOf(index);
                break;
            default:
                return;
        }

        e.PreventDefault();
        _lastActive = index;
        _thumbShowRing[index] = true;
        double next = Settle(index, wanted);
        if (next == now)
        {
            int toward = Math.Sign(wanted - now);
            if (toward != 0 && CanAnimate)
            {
                _thumbPos[index].Velocity += toward * LensRangeMath.LimitBumpVelocity;
                _thumbGliding[index] = true;
                KickMotion();
            }
            InvalidateSurfacePaint();
            return;
        }

        CommitThumb(index, next);
        double targetPos = ToPosition(next);
        _thumbPos[index].Target = targetPos;
        _thumbGliding[index] = CanAnimate;
        if (!CanAnimate)
        {
            _thumbPos[index].Jump(targetPos);
            _bubblePos[index].Jump(targetPos);
        }
        EvaluateFusionTarget(instant: !CanAnimate);
        KickMotion();
        InvalidateSurfacePaint();
        RaiseCommitted();
    }

    private void ActivateMagneticPreset(int resolvedIndex)
    {
        if (Disabled || resolvedIndex < 0 || resolvedIndex >= _magneticPresets.Count)
        {
            return;
        }

        double targetValue = Math.Clamp(_magneticPresets[resolvedIndex].Value, EffectiveMin, EffectiveMax);
        double d0 = Math.Abs(targetValue - _values[0]);
        double d1 = Math.Abs(targetValue - _values[1]);
        int index;
        if (d0 < d1)
        {
            index = targetValue <= HighOf(0) ? 0 : (targetValue >= LowOf(1) ? 1 : 0);
        }
        else if (d1 < d0)
        {
            index = targetValue >= LowOf(1) ? 1 : (targetValue <= HighOf(0) ? 0 : 1);
        }
        else
        {
            index = targetValue <= _values[0] ? 0 : 1;
        }

        double low = LowOf(index);
        double high = HighOf(index);
        double clampedTarget = high < low ? low : Math.Clamp(targetValue, low, high);
        _lastActive = index;
        PulsePreset(resolvedIndex);

        if (!CommitThumb(index, clampedTarget))
        {
            return;
        }

        double targetPos = ToPosition(clampedTarget);
        _thumbPos[index].Target = targetPos;
        _thumbGliding[index] = CanAnimate;
        if (!CanAnimate)
        {
            _thumbPos[index].Jump(targetPos);
            _bubblePos[index].Jump(targetPos);
        }
        EvaluateFusionTarget(instant: !CanAnimate);
        KickMotion();
        InvalidateSurfacePaint();
        RaiseCommitted();
    }

    private void ActivateRangePreset(int rangeIndex)
    {
        if (Disabled || rangeIndex < 0 || rangeIndex >= _rangePresets.Count)
        {
            return;
        }
        var p = _rangePresets[rangeIndex];
        NormalizePair(p.Start, p.End, out double nStart, out double nEnd);
        ApplyNormalizedRange(nStart, nEnd, raiseEvent: true, animate: true);
        RaiseCommitted();
    }

    #endregion

    #region Internal Inspection (for Fidelity Tests)

    internal double CurrentStart => _values[0];
    internal double CurrentEnd => _values[1];
    internal double ThumbVisualPosition(int index) => _thumbPos[index].Value;
    internal double BubbleVisualPosition(int index) => _bubblePos[index].Value;
    internal double LensStrengthOf(int index) => _lensStrength[index].Value;
    internal double FusionProgress => _fusion.Value;
    internal bool IsFused => _isFused;
    internal bool IsTargetFused => _targetFused;
    internal bool IsMotionRunning => _loopTimer is not null;
    internal int HeldPresetIndex(int thumbIndex) => _heldPreset[thumbIndex];
    internal bool IsPresetHeld(int resolvedIndex) => resolvedIndex >= 0 && (_heldPreset[0] == resolvedIndex || _heldPreset[1] == resolvedIndex);
    internal double PresetGlowOf(int index) => index >= 0 && index < _presetGlow.Length ? Math.Clamp(_presetGlow[index].Value, 0.0, 1.0) : 0.0;
    internal double PresetPulseScale(int index) => index >= 0 && index < _presetPulseProgress.Length ? LensRangeMath.EvaluatePresetPulseScale(_presetPulseProgress[index]) : 1.0;
    internal double SurfaceWidth => _surfaceWidth;

    #endregion
}
