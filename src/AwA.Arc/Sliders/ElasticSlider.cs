using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.Svg;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Arc's signature elastic slider: a single-value slider made of something that gives. The thumb swells to 1.28x
/// under the finger, the track thickens on press (+45%) and stretches like rubber up to 26 px past either end while
/// thinning vertically to conserve volume (-32%), snapping back with release velocity on a lively spring
/// (0.5 s, bounce 0.42). End icons push outward with the stretch, a floating value tag hangs off the thumb on a soft
/// follower spring and sways up to 11 degrees with speed, and optional <see cref="Marks"/> act as magnetic detents
/// within 7 px with a 1 -> 2.1 -> 1 tick pop and clickable labels under the track. Rendered via
/// <see cref="DrawingSurface"/> + <see cref="DrawingSurfaceElement.InvalidatePaint"/> with zero per-frame DOM rebuilds.
/// </summary>
public sealed partial class ElasticSlider : Component
{
    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly TimeSpan s_lingerInterval = TimeSpan.FromMilliseconds(ElasticSliderPhysics.LingerMs);

    private readonly Ref<Element> _rootRef = new();
    private readonly Ref<Element> _controlRef = new();
    private readonly Ref<Element> _railRef = new();
    private readonly Ref<Element> _readoutRef = new();
    private readonly Ref<Element> _marksRef = new();
    private readonly Ref<Element> _leadingRef = new();
    private readonly Ref<Element> _trailingRef = new();

    private readonly ElasticSliderRailRenderer _railRenderer = new();
    private readonly ElasticSliderReadoutRenderer _readoutRenderer = new();
    private readonly ElasticSliderMarksRenderer _marksRenderer = new();
    private readonly ElasticSliderPhysics.VelocityTracker _tracker = new();
    private readonly ElasticSliderPhysics.VelocityTracker _overTracker = new();

    // Motion channels (all value types -> zero heap allocation per frame)
    private ElasticSliderPhysics.SpringChannel _position = new(0.0, restDelta: 0.05, restSpeed: 0.5);
    private ElasticSliderPhysics.SpringChannel _lag = new(0.0, restDelta: 0.05, restSpeed: 0.5);
    private ElasticSliderPhysics.SpringChannel _over = new(0.0, restDelta: 0.02, restSpeed: 0.2);
    private ElasticSliderPhysics.SpringChannel _press = new(0.0, restDelta: 0.002, restSpeed: 0.01);
    private ElasticSliderPhysics.SpringChannel _lift = new(1.0, restDelta: 0.002, restSpeed: 0.01);
    private ElasticSliderPhysics.SwayFollower _sway;
    private ElasticSliderPhysics.TweenChannel _tagOpacity = new(0.0);
    private ElasticSliderPhysics.SpringChannel _tagScaleSpring = new(1.0, restDelta: 0.002, restSpeed: 0.01);
    private ElasticSliderPhysics.TweenChannel _tagScaleTween = new(1.0);
    private bool _tagScaleUsesSpring;
    private ElasticSliderPhysics.SpringChannel _tagLiftSpring = new(0.0, restDelta: 0.05, restSpeed: 0.2);
    private ElasticSliderPhysics.TweenChannel _tagLiftTween = new(0.0);
    private bool _tagLiftUsesSpring;
    private ElasticSliderPhysics.TweenChannel _tagBlur = new(0.0);
    private ElasticSliderPhysics.TweenChannel _readoutOpacity = new(1.0);
    private ElasticSliderPhysics.TweenChannel[] _pulses = [];

    // Backing fields for aliased range/icon/state properties
    private double _min;
    private double _max = 100.0;
    private double _step = 1.0;
    private double? _largeChange;
    private SvgDocument? _leadingIcon;
    private SvgDocument? _trailingIcon;
    private bool _disabled;

    // Lifecycle & prop change tracking
    private bool _initialized;
    private double _latest;
    private double _goal = double.NaN;
    private int _decimals;
    private int _paintVersion;
    private int _buildCount;
    private ArcDesignTokens? _lastTokens;
    private double _lastPropMin = double.NaN;
    private double _lastPropMax = double.NaN;
    private double _lastPropStep = double.NaN;
    private Func<double, string>? _lastPropFormatter;
    private double? _lastControlledValue;
    private IReadOnlyList<SliderMark>? _lastMarks;
    private int _lastMarksCount = -1;

    // Interaction state (plain fields -> zero DOM rebuilds during interaction)
    private long _pointerId = -1;
    private double _grab;
    private double _edge;
    private int _detent = -1;
    private bool _dragging;
    private bool _keyed;
    private bool _linger;
    private bool _tagShown;
    private bool _showFocusRing;
    private bool _pointerFocusing;
    private bool _isCoarsePointer;
    private int _hoverMark = -1;
    private int _pressedMark = -1;
    private string? _lastLeadingTransform;
    private string? _lastTrailingTransform;

    // Timers on UIClock
    private IDisposable? _loopTimer;
    private IDisposable? _lingerTimer;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    // Cached delegates (zero per-frame allocation)
    private Action<DrawingSurfacePaintContext>? _paintRailDelegate;
    private Action<DrawingSurfacePaintContext>? _paintReadoutDelegate;
    private Func<DrawingSurfaceMeasureContext, Size>? _measureReadoutDelegate;
    private Action<DrawingSurfacePaintContext>? _paintMarksDelegate;
    private Func<double, double>? _valueToPosDelegate;
    private Func<int, double>? _tickScaleDelegate;

    #region Public Properties

    /// <summary>Controlled numeric value (omit for uncontrolled mode).</summary>
    public double? Value { get; set; }

    /// <summary>Initial uncontrolled numeric value.</summary>
    public double? DefaultValue { get; set; }

    /// <summary>Invoked whenever the value changes during dragging, keyboard stepping, or mark clicks.</summary>
    public Action<double>? ValueChanged { get; set; }

    /// <summary>Invoked once when a drag is released, a key changes the value, or a mark label is clicked.</summary>
    public Action<double>? ValueCommitted { get; set; }

    /// <summary>Minimum bound (default 0).</summary>
    public double Min { get => _min; set => _min = value; }

    /// <summary>Alias for <see cref="Min"/> matching official Arc's <c>Minimum</c> property.</summary>
    public double Minimum { get => _min; set => _min = value; }

    /// <summary>Maximum bound (default 100).</summary>
    public double Max { get => _max; set => _max = value; }

    /// <summary>Alias for <see cref="Max"/> matching official Arc's <c>Maximum</c> property.</summary>
    public double Maximum { get => _max; set => _max = value; }

    /// <summary>Step the value snaps to (default 1).</summary>
    public double Step { get => _step; set => _step = value; }

    /// <summary>Alias for <see cref="Step"/> matching official Arc's <c>SmallChange</c> property.</summary>
    public double SmallChange { get => _step; set => _step = value; }

    /// <summary>Step for Shift+Arrow and PageUp/PageDown (defaults to a tenth of the range on the step grid).</summary>
    public double? LargeChange { get => _largeChange; set => _largeChange = value; }

    /// <summary>Alias for <see cref="LargeChange"/>.</summary>
    public double? LargeStep { get => _largeChange; set => _largeChange = value; }

    /// <summary>Visible label above the track; also serves as the slider's accessible name.</summary>
    public string? Label { get; set; }

    /// <summary>Formats the value in the readout, floating value tag, and spoken accessibility text.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Shows the value readout beside the label (default true). Fades out while the floating tag rides the thumb.</summary>
    public bool IsValueVisible { get; set; } = true;

    /// <summary>Shows the floating velocity-swaying value tag above the thumb while dragging or keying (default true).</summary>
    public bool IsBubbleVisible { get; set; } = true;

    /// <summary>Diameter of the thumb disc in device-independent pixels (default 24).</summary>
    public double ThumbDiameter { get; set; } = ElasticSliderPhysics.DefaultThumbDiameter;

    /// <summary>Thickness of the track pill in device-independent pixels (default 8).</summary>
    public double TrackThickness { get => _trackThickness; set => _trackThickness = value; }
    private double _trackThickness = ElasticSliderPhysics.DefaultTrackThickness;

    /// <summary>Icon before the track; pushed outward when stretched past minimum.</summary>
    public SvgDocument? LeadingIcon { get => _leadingIcon; set => _leadingIcon = value; }

    /// <summary>Alias for <see cref="LeadingIcon"/> matching official Arc's <c>StartIcon</c> property.</summary>
    public SvgDocument? StartIcon { get => _leadingIcon; set => _leadingIcon = value; }

    /// <summary>Icon after the track; pushed outward when stretched past maximum.</summary>
    public SvgDocument? TrailingIcon { get => _trailingIcon; set => _trailingIcon = value; }

    /// <summary>Alias for <see cref="TrailingIcon"/> matching official Arc's <c>EndIcon</c> property.</summary>
    public SvgDocument? EndIcon { get => _trailingIcon; set => _trailingIcon = value; }

    /// <summary>Magnetic detents along the track; marks with labels also print clickable labels under the track.</summary>
    public IReadOnlyList<SliderMark>? Marks { get; set; }

    /// <summary>Disables interaction, removes from tab order, and renders at 50% opacity.</summary>
    public bool Disabled { get => _disabled; set => _disabled = value; }

    /// <summary>Inverse alias for <see cref="Disabled"/> matching official Arc's <c>IsEnabled</c>.</summary>
    public bool IsEnabled { get => !_disabled; set => _disabled = !value; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    #endregion

    protected override void OnUnmount()
    {
        StopLoop();
        CancelLinger();
        _pointerId = -1;
        _dragging = false;
        _keyed = false;
        _linger = false;
        _tagShown = false;
    }

    protected override Node Build()
    {
        _buildCount++;
        var tokens = ArcThemeManager.Tokens;

        double min = EffectiveMin;
        double max = EffectiveMax;
        double step = EffectiveStep;
        _decimals = Math.Clamp(
            Math.Max(ElasticSliderPhysics.DecimalsOf(step), ElasticSliderPhysics.DecimalsOf(min)),
            0,
            15);

        bool scaleChanged = _lastPropMin != min
            || _lastPropMax != max
            || _lastPropStep != step
            || !ReferenceEquals(_lastPropFormatter, ValueFormatter);

        _lastPropMin = min;
        _lastPropMax = max;
        _lastPropStep = step;
        _lastPropFormatter = ValueFormatter;

        int markCount = Marks?.Count ?? 0;
        bool marksChanged = scaleChanged
            || !ReferenceEquals(_lastMarks, Marks)
            || _lastMarksCount != markCount;
        if (marksChanged)
        {
            _lastMarks = Marks;
            _lastMarksCount = markCount;
            _pulses = new ElasticSliderPhysics.TweenChannel[markCount];
            _marksRenderer.SyncMarks(Marks, min, max);
            _hoverMark = -1;
            _pressedMark = -1;
            _paintVersion++;
        }

        if (!_initialized)
        {
            _initialized = true;
            double initial = ClampToRange(Value ?? DefaultValue ?? min);
            _latest = initial;
            _lastControlledValue = Value;
            double pos = ToPosition(initial);
            _goal = pos;
            _position.Jump(pos);
            _lag.Jump(0.0);
            _sway.Jump(pos);
            _over.Jump(0.0);
            _press.Jump(0.0);
            _lift.Jump(1.0);
            _tagOpacity.Jump(0.0);
            _readoutOpacity.Jump(1.0);
        }
        else if (scaleChanged)
        {
            double baseVal = ClampToRange(Value ?? _latest);
            _latest = baseVal;
            _lastControlledValue = Value;
            _goal = double.NaN;
            SyncThumb(animate: false);
            _paintVersion++;
        }
        else if (Value.HasValue)
        {
            bool controlledChanged = _lastControlledValue != Value;
            _lastControlledValue = Value;
            if (controlledChanged)
            {
                double external = ClampToRange(Value.Value);
                if (external != _latest)
                {
                    _latest = external;
                    SyncThumb(animate: !_dragging);
                    _paintVersion++;
                }
            }
        }
        else
        {
            _lastControlledValue = null;
        }

        if (Disabled && (_dragging || _pointerId >= 0))
        {
            CancelDragImmediate();
        }
        if (!IsBubbleVisible && (_linger || _tagShown))
        {
            CancelLinger();
            UpdateBubble();
        }

        if (!ReferenceEquals(_lastTokens, tokens))
        {
            _lastTokens = tokens;
            _paintVersion++;
        }

        _paintRailDelegate ??= PaintRailSurface;
        _paintReadoutDelegate ??= PaintReadoutSurface;
        _measureReadoutDelegate ??= MeasureReadoutSurface;
        _paintMarksDelegate ??= PaintMarksSurface;
        _valueToPosDelegate ??= ToPosition;
        _tickScaleDelegate ??= TickScale;

        double rowHeight = Math.Max(EffectiveThumbDiameter, tokens.ControlSizeMD);
        bool hasLabel = !string.IsNullOrEmpty(Label);
        bool hasHeader = hasLabel || IsValueVisible;
        bool hasMarkLabels = _marksRenderer.Entries.Count > 0;
        string valueText = FormatValue(_latest);

        var rootChildren = new NodeList(2);

        if (hasHeader)
        {
            var headerChildren = new NodeList(2);
            if (hasLabel)
            {
                var labelNode = new UIText(Label!)
                {
                    Class = "min-w-0 flex-1 truncate text-sm font-medium leading-[19.6px] text-foreground",
                };
                labelNode.Attributes["data-slot"] = "arc-elastic-slider-label";
                headerChildren.Add(labelNode);
            }

            if (IsValueVisible)
            {
                var readoutSurface = new DrawingSurface(_paintReadoutDelegate)
                {
                    Ref = _readoutRef,
                    Measure = _measureReadoutDelegate,
                    ClipToBounds = false,
                    PaintVersion = _paintVersion,
                    LayoutVersion = _paintVersion,
                    Class = ArcParts.Cn("block shrink-0 pointer-events-none select-none", hasLabel ? "ml-4" : null),
                };
                readoutSurface.Attributes["data-slot"] = "arc-elastic-slider-readout";
                readoutSurface.Attributes["aria-hidden"] = "true";
                headerChildren.Add(readoutSurface);
            }

            var header = new Div
            {
                Class = ArcParts.Cn(
                    "mb-2 flex w-full items-center",
                    hasLabel ? "justify-between" : "justify-end"),
                Children = headerChildren,
            };
            header.Attributes["data-slot"] = "arc-elastic-slider-header";
            rootChildren.Add(header);
        }

        // Control row: [LeadingIcon] [Rail + optional Marks column] [TrailingIcon]
        string rowHeightStyle = FormattableString.Invariant($"height: {rowHeight:0.##}px;");
        var rowChildren = new NodeList(3);

        if (LeadingIcon is not null)
        {
            var leadingWrap = new Div
            {
                Ref = _leadingRef,
                Class = "mr-3 flex shrink-0 items-center justify-center text-muted",
                Style = rowHeightStyle,
                Children = [ArcParts.Glyph(LeadingIcon, "size-4 pointer-events-none")],
            };
            leadingWrap.Attributes["data-slot"] = "arc-elastic-slider-leading";
            rowChildren.Add(leadingWrap);
        }

        var railSurface = new DrawingSurface(_paintRailDelegate)
        {
            Ref = _railRef,
            Height = (float)rowHeight,
            ClipToBounds = false,
            PaintVersion = _paintVersion,
            Class = ArcParts.Cn(
                "block w-full h-full select-none touch-none",
                Disabled ? "cursor-not-allowed" : "cursor-pointer"),
            OnPointerDown = OnRailPointerDown,
            OnPointerMove = OnRailPointerMove,
            OnPointerUp = OnRailPointerUp,
            OnPointerCancel = OnRailPointerCancel,
        };
        railSurface.Attributes["data-slot"] = "arc-elastic-slider-rail";

        var controlHost = new Div
        {
            Ref = _controlRef,
            Role = Role.Slider,
            TabIndex = Disabled ? -1 : 0,
            Class = ArcParts.Cn(
                "relative w-full select-none touch-none outline-none",
                Disabled ? "cursor-not-allowed" : "cursor-pointer"),
            Style = rowHeightStyle,
            OnKeyDown = OnControlKeyDown,
            OnFocus = OnControlFocus,
            OnBlur = OnControlBlur,
            Children = [railSurface],
        };
        controlHost.Attributes["data-slot"] = "arc-elastic-slider-control";
        controlHost.Attributes["data-state"] = Disabled ? "disabled" : _dragging ? "dragging" : "idle";
        controlHost.Attributes["aria-orientation"] = "horizontal";
        controlHost.Attributes["aria-valuemin"] = min.ToString("R", CultureInfo.InvariantCulture);
        controlHost.Attributes["aria-valuemax"] = max.ToString("R", CultureInfo.InvariantCulture);
        controlHost.Attributes["aria-valuenow"] = _latest.ToString("R", CultureInfo.InvariantCulture);
        controlHost.Attributes["aria-valuetext"] = valueText;
        if (hasLabel) controlHost.Attributes["aria-label"] = Label;
        if (Disabled) controlHost.Attributes["aria-disabled"] = "true";

        var centerColumnChildren = new NodeList(hasMarkLabels ? 2 : 1) { controlHost };
        if (hasMarkLabels)
        {
            var marksSurface = new DrawingSurface(_paintMarksDelegate)
            {
                Ref = _marksRef,
                Height = (float)ElasticSliderPhysics.MarksHeight,
                ClipToBounds = false,
                PaintVersion = _paintVersion,
                Class = "block w-full select-none",
                OnPointerMove = OnMarksPointerMove,
                OnPointerLeave = OnMarksPointerLeave,
                OnPointerDown = OnMarksPointerDown,
                OnPointerUp = OnMarksPointerUp,
            };
            marksSurface.Attributes["data-slot"] = "arc-elastic-slider-marks";
            marksSurface.Attributes["aria-hidden"] = "true";
            centerColumnChildren.Add(marksSurface);
        }

        var centerColumn = new Div
        {
            Class = "flex min-w-0 flex-1 flex-col",
            Children = centerColumnChildren,
        };
        rowChildren.Add(centerColumn);

        if (TrailingIcon is not null)
        {
            var trailingWrap = new Div
            {
                Ref = _trailingRef,
                Class = "ml-3 flex shrink-0 items-center justify-center text-muted",
                Style = rowHeightStyle,
                Children = [ArcParts.Glyph(TrailingIcon, "size-4 pointer-events-none")],
            };
            trailingWrap.Attributes["data-slot"] = "arc-elastic-slider-trailing";
            rowChildren.Add(trailingWrap);
        }

        var controlRow = new Div
        {
            Class = "flex w-full items-start",
            Children = rowChildren,
        };
        rootChildren.Add(controlRow);

        var root = ArcParts.Style(
            new Div { Ref = _rootRef, Children = rootChildren },
            "arc-elastic-slider",
            ArcParts.Cn("flex w-full flex-col", Disabled ? "opacity-50" : null),
            Class,
            Rest);
        root.Attributes["data-dragging"] = _dragging ? "true" : "false";
        root.Attributes["data-tag"] = _tagShown ? "true" : "false";
        if (Disabled) root.Attributes["data-disabled"] = "true";
        if (!hasHeader) root.Attributes["data-headerless"] = "true";
        return root;
    }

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

    internal double EffectiveStep => double.IsFinite(_step) && _step > 0.0 ? _step : 1.0;

    internal double EffectiveLargeStep
        => _largeChange is { } lc && double.IsFinite(lc) && lc > 0.0
            ? lc
            : ElasticSliderPhysics.DefaultLargeStep(EffectiveMin, EffectiveMax, EffectiveStep, _decimals);

    internal double EffectiveThumbDiameter => double.IsFinite(ThumbDiameter) && ThumbDiameter > 0.0
        ? ThumbDiameter
        : ElasticSliderPhysics.DefaultThumbDiameter;

    internal double EffectiveTrackThickness => double.IsFinite(_trackThickness) && _trackThickness > 0.0
        ? _trackThickness
        : ElasticSliderPhysics.DefaultTrackThickness;

    private double Span
    {
        get
        {
            double s = EffectiveMax - EffectiveMin;
            return s > 0.0 ? s : 1.0;
        }
    }

    internal double ToPosition(double value) => (value - EffectiveMin) / Span * ElasticSliderPhysics.TrackSpan;

    private double ValueAt(double position) => EffectiveMin + position / ElasticSliderPhysics.TrackSpan * Span;

    private double ClampToRange(double value)
        => double.IsNaN(value) ? EffectiveMin : Math.Clamp(value, EffectiveMin, EffectiveMax);

    private double Snap(double value)
        => ElasticSliderPhysics.Snap(value, EffectiveMin, EffectiveMax, EffectiveStep, _decimals);

    internal string FormatValue(double value)
        => ElasticSliderPhysics.FormatValue(ClampToRange(value), _decimals, ValueFormatter);

    private ArcMotionLevel MotionLevel => ArcThemeManager.Peek().MotionLevel;

    private bool IsFullMotion => IsMounted && MotionLevel == ArcMotionLevel.Full;

    internal double ShownPosition => _position.Value + _lag.Value;

    internal double Over => _over.Value;

    internal double Press => _press.Value;

    internal double ThumbScale => _lift.Value;

    internal double TagScaleValue => _tagScaleUsesSpring ? _tagScaleSpring.Value : _tagScaleTween.Value;

    internal double TagLiftValue => _tagLiftUsesSpring ? _tagLiftSpring.Value : _tagLiftTween.Value;

    internal double TickScale(int index)
    {
        if (index < 0 || index >= _pulses.Length || !_pulses[index].IsRunning)
        {
            return 1.0;
        }
        return ElasticSliderPhysics.ComputePulseScale(_pulses[index].Value);
    }

    #endregion

    #region Painting & DOM Style/Attr Overrides (Zero Rebuilds)

    private Size MeasureReadoutSurface(DrawingSurfaceMeasureContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        float fontSize = (float)tokens.TypeSM;
        float wMin = _readoutRenderer.MeasureWidth(ctx.TextEngine, FormatValue(EffectiveMin), fontSize);
        float wMax = _readoutRenderer.MeasureWidth(ctx.TextEngine, FormatValue(EffectiveMax), fontSize);
        float wCur = _readoutRenderer.MeasureWidth(ctx.TextEngine, FormatValue(_latest), fontSize);
        float width = MathF.Max(MathF.Max(wMin, wMax), wCur) + 4f;
        return new Size(width, 20f);
    }

    private void PaintReadoutSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        _readoutRenderer.Render(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, tokens, FormatValue(_latest), _readoutOpacity.Value);
    }

    private void PaintRailSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        var paintState = new ElasticSliderRailRenderer.RailPaintState
        {
            Tokens = tokens,
            ThumbDiameter = EffectiveThumbDiameter,
            TrackThickness = EffectiveTrackThickness,
            ShownPosition = ShownPosition,
            Over = _over.Value,
            Press = _press.Value,
            Lift = _lift.Value,
            CurrentValue = _latest,
            Minimum = EffectiveMin,
            Maximum = EffectiveMax,
            Marks = Marks,
            ValueToPosition = _valueToPosDelegate ?? ToPosition,
            TickScale = _tickScaleDelegate ?? TickScale,
            ShowFocusRing = _showFocusRing && !Disabled,
            FullMotion = IsFullMotion,
            IsCoarsePointer = _isCoarsePointer,
            ValueText = FormatValue(_latest),
            SwayPosition = _sway.Position,
            SwayVelocity = _sway.Velocity,
            TagOpacity = _tagOpacity.Value,
            TagScale = TagScaleValue,
            TagLift = TagLiftValue,
            TagBlur = _tagBlur.Value,
        };
        _railRenderer.Render(ctx.DrawingContext, ctx.TextEngine, ctx.ContentBox, in paintState);
    }

    private void PaintMarksSurface(DrawingSurfacePaintContext ctx)
    {
        var tokens = ArcThemeManager.PeekTokens();
        _marksRenderer.Render(
            ctx.DrawingContext,
            ctx.TextEngine,
            ctx.ContentBox,
            tokens,
            EffectiveMin,
            EffectiveMax,
            EffectiveThumbDiameter,
            _latest,
            _hoverMark);
    }

    private void InvalidateSurfaces(bool includeMarks = false)
    {
        (_railRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        (_readoutRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (includeMarks)
        {
            (_marksRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void SyncIconTransforms()
    {
        double over = _over.Value;
        string? leadingTf = null;
        string? trailingTf = null;

        if (over < -0.01)
        {
            double scale = 1.0 + Math.Abs(over) / 220.0;
            leadingTf = FormattableString.Invariant($"translateX({over:0.##}px) scale({scale:0.###})");
        }
        else if (over > 0.01)
        {
            double scale = 1.0 + Math.Abs(over) / 220.0;
            trailingTf = FormattableString.Invariant($"translateX({over:0.##}px) scale({scale:0.###})");
        }

        if (!string.Equals(_lastLeadingTransform, leadingTf, StringComparison.Ordinal))
        {
            _lastLeadingTransform = leadingTf;
            _leadingRef.Current?.SetStyleOverride("transform", leadingTf);
        }
        if (!string.Equals(_lastTrailingTransform, trailingTf, StringComparison.Ordinal))
        {
            _lastTrailingTransform = trailingTf;
            _trailingRef.Current?.SetStyleOverride("transform", trailingTf);
        }
    }

    private void SyncLiveAttributes()
    {
        if (_rootRef.Current is { IsAttached: true } rootEl)
        {
            rootEl.SetAttributeOverride("data-dragging", _dragging ? "true" : "false");
            rootEl.SetAttributeOverride("data-tag", _tagShown ? "true" : "false");
        }
        if (_controlRef.Current is { IsAttached: true } ctrlEl)
        {
            ctrlEl.SetAttributeOverride("data-state", Disabled ? "disabled" : _dragging ? "dragging" : "idle");
            ctrlEl.SetAttributeOverride("aria-valuenow", _latest.ToString("R", CultureInfo.InvariantCulture));
            ctrlEl.SetAttributeOverride("aria-valuetext", FormatValue(_latest));
        }
    }

    #endregion

    #region Motion & Value Emission

    private void Emit(double next)
    {
        double clamped = ClampToRange(next);
        if (clamped == _latest)
        {
            return;
        }
        _latest = clamped;
        SyncLiveAttributes();
        InvalidateSurfaces(includeMarks: true);
        ValueChanged?.Invoke(clamped);
    }

    private void RaiseCommitted() => ValueCommitted?.Invoke(_latest);

    private void SyncThumb(bool animate)
    {
        double target = ToPosition(ClampToRange(_latest));
        if (_dragging || _goal == target)
        {
            InvalidateSurfaces(includeMarks: true);
            return;
        }
        bool placed = !double.IsNaN(_goal);
        _goal = target;
        double from = ShownPosition;
        _lag.Jump(0.0);
        if (!animate || !placed || !IsFullMotion)
        {
            _position.Jump(target);
            _sway.Jump(target);
        }
        else
        {
            _position.Jump(from);
            _position.AnimateTo(target, ElasticSliderPhysics.ThumbSpring, initialVelocity: 0.0);
            _sway.Follow(ShownPosition, animate: true);
            EnsureLoopRunning();
        }
        SyncIconTransforms();
        InvalidateSurfaces(includeMarks: true);
    }

    private void Glide(double placed, bool full)
    {
        double from = ShownPosition;
        _position.Jump(placed);
        if (!full)
        {
            _lag.Jump(0.0);
            return;
        }
        _lag.Jump(from - placed);
        _lag.AnimateTo(0.0, ElasticSliderPhysics.ThumbSpring, initialVelocity: 0.0);
        EnsureLoopRunning();
    }

    private void Pulse(int markIndex)
    {
        if (markIndex < 0 || markIndex >= _pulses.Length || !IsFullMotion)
        {
            return;
        }
        _pulses[markIndex].Jump(0.0);
        _pulses[markIndex].AnimateTo(1.0, ElasticSliderPhysics.PulseDurationSec, ElasticSliderPhysics.EaseKind.Linear);
        EnsureLoopRunning();
    }

    private void UpdateBubble()
    {
        bool shown = IsBubbleVisible && !Disabled && (_dragging || _keyed || _linger);
        if (_tagShown == shown)
        {
            SyncLiveAttributes();
            return;
        }
        _tagShown = shown;
        SyncLiveAttributes();

        var level = IsMounted ? MotionLevel : ArcMotionLevel.Off;
        if (level == ArcMotionLevel.Off)
        {
            _tagOpacity.Jump(shown ? 1.0 : 0.0);
            _tagScaleUsesSpring = false;
            _tagScaleTween.Jump(1.0);
            _tagLiftUsesSpring = false;
            _tagLiftTween.Jump(0.0);
            _tagBlur.Jump(0.0);
            _readoutOpacity.Jump(shown ? 0.0 : 1.0);
            InvalidateSurfaces();
            return;
        }

        if (level == ArcMotionLevel.Reduced)
        {
            _tagScaleUsesSpring = false;
            _tagScaleTween.Jump(1.0);
            _tagLiftUsesSpring = false;
            _tagLiftTween.Jump(0.0);
            _tagBlur.Jump(0.0);
            double dur = shown ? ElasticSliderPhysics.ReducedEnterDurationSec : ElasticSliderPhysics.InstantDurationSec;
            _tagOpacity.AnimateTo(shown ? 1.0 : 0.0, dur, ElasticSliderPhysics.EaseKind.Standard);
            _readoutOpacity.Jump(shown ? 0.0 : 1.0);
            EnsureLoopRunning();
            InvalidateSurfaces();
            return;
        }

        // Full motion: exact TKCode.Arc SliderBubble enter/exit + readout fade
        if (shown)
        {
            if (_tagOpacity.Value <= 0.001)
            {
                _tagScaleSpring.Jump(ElasticSliderPhysics.TagEnterScale);
                _tagLiftSpring.Jump(ElasticSliderPhysics.TagEnterLiftPx);
                _tagBlur.Jump(ElasticSliderPhysics.TagBlurRadiusPx);
            }
            else
            {
                _tagScaleSpring.Jump(TagScaleValue);
                _tagLiftSpring.Jump(TagLiftValue);
            }
            _tagScaleUsesSpring = true;
            _tagLiftUsesSpring = true;
            _tagOpacity.AnimateTo(1.0, ElasticSliderPhysics.FastDurationSec, ElasticSliderPhysics.EaseKind.Enter);
            _tagBlur.AnimateTo(0.0, ElasticSliderPhysics.FastDurationSec, ElasticSliderPhysics.EaseKind.Enter);
            _tagScaleSpring.AnimateTo(1.0, ElasticSliderPhysics.ThumbSpring, initialVelocity: 0.0);
            _tagLiftSpring.AnimateTo(0.0, ElasticSliderPhysics.ThumbSpring, initialVelocity: 0.0);
            _readoutOpacity.AnimateTo(0.0, ElasticSliderPhysics.FastDurationSec, ElasticSliderPhysics.EaseKind.Standard);
        }
        else
        {
            _tagScaleTween.Jump(TagScaleValue);
            _tagLiftTween.Jump(TagLiftValue);
            _tagScaleUsesSpring = false;
            _tagLiftUsesSpring = false;
            _tagOpacity.AnimateTo(0.0, ElasticSliderPhysics.InstantDurationSec, ElasticSliderPhysics.EaseKind.Standard);
            _tagBlur.AnimateTo(ElasticSliderPhysics.TagBlurRadiusPx, ElasticSliderPhysics.InstantDurationSec, ElasticSliderPhysics.EaseKind.Standard);
            _tagScaleTween.AnimateTo(ElasticSliderPhysics.TagExitScale, ElasticSliderPhysics.InstantDurationSec, ElasticSliderPhysics.EaseKind.Standard);
            _tagLiftTween.AnimateTo(ElasticSliderPhysics.TagExitLiftPx, ElasticSliderPhysics.InstantDurationSec, ElasticSliderPhysics.EaseKind.Standard);
            _readoutOpacity.AnimateTo(1.0, ElasticSliderPhysics.FastDurationSec, ElasticSliderPhysics.EaseKind.Standard);
        }

        EnsureLoopRunning();
        InvalidateSurfaces();
    }

    private void HoldBubble()
    {
        if (!IsBubbleVisible) return;
        CancelLinger();
        _linger = true;
        UpdateBubble();
        if (Root?.Clock is { } clock)
        {
            _lingerTimer = clock.Schedule(s_lingerInterval, () =>
            {
                _lingerTimer = null;
                _linger = false;
                if (IsMounted)
                {
                    UpdateBubble();
                }
            });
        }
    }

    private void CancelLinger()
    {
        _lingerTimer?.Dispose();
        _lingerTimer = null;
        _linger = false;
    }

    private bool AnyChannelRunning()
    {
        if (_position.IsRunning || _lag.IsRunning || _over.IsRunning || _press.IsRunning || _lift.IsRunning
            || _sway.IsRunning || _tagOpacity.IsRunning || _tagBlur.IsRunning || _readoutOpacity.IsRunning)
        {
            return true;
        }
        if (_tagScaleUsesSpring ? _tagScaleSpring.IsRunning : _tagScaleTween.IsRunning) return true;
        if (_tagLiftUsesSpring ? _tagLiftSpring.IsRunning : _tagLiftTween.IsRunning) return true;
        for (int i = 0; i < _pulses.Length; i++)
        {
            if (_pulses[i].IsRunning) return true;
        }
        return false;
    }

    private void EnsureLoopRunning()
    {
        if (_loopTimer is not null) return;
        if (Root?.Clock is { } clock)
        {
            _lastTickTime = clock.Now;
            _hasLastTickTime = true;
            _loopTimer = clock.Schedule(s_frameInterval, OnMotionTick);
        }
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
        if (!IsMounted) return;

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

        double clampedDt = Math.Clamp(dt, 0.0, ElasticSliderPhysics.MaxFrameDt);

        _position.Step(clampedDt);
        _lag.Step(clampedDt);
        _over.Step(clampedDt);
        _press.Step(clampedDt);
        _lift.Step(clampedDt);
        _sway.Follow(ShownPosition, IsFullMotion);
        _sway.Step(clampedDt);
        _tagOpacity.Step(clampedDt);
        if (_tagScaleUsesSpring) _tagScaleSpring.Step(clampedDt);
        else _tagScaleTween.Step(clampedDt);
        if (_tagLiftUsesSpring) _tagLiftSpring.Step(clampedDt);
        else _tagLiftTween.Step(clampedDt);
        _tagBlur.Step(clampedDt);
        _readoutOpacity.Step(clampedDt);

        for (int i = 0; i < _pulses.Length; i++)
        {
            _pulses[i].Step(clampedDt);
        }

        SyncIconTransforms();
        InvalidateSurfaces();

        if (AnyChannelRunning() && Root?.Clock is { } nextClock)
        {
            _loopTimer = nextClock.Schedule(s_frameInterval, OnMotionTick);
        }
        else
        {
            _hasLastTickTime = false;
        }
    }

    #endregion

    #region Pointer Input (Rail & Marks)

    private double GetTimeMs(Event e)
    {
        if (e.Timestamp > TimeSpan.Zero)
        {
            return e.Timestamp.TotalMilliseconds;
        }
        return Root?.Clock?.Now.TotalMilliseconds ?? 0.0;
    }

    private bool TryGetRailLocalX(PointerEvent e, out double localX, out double railWidth)
    {
        localX = 0.0;
        railWidth = 0.0;
        if (_railRef.Current is not { IsAttached: true } rail) return false;
        var bounds = rail.BoundingRect;
        if (!bounds.IsFinite || bounds.Width <= 1f) return false;
        var pos = e.Position;
        if (rail.Root?.Pipeline is RenderPipeline pipeline && !pipeline.TryMapToElement(rail, pos, out pos))
        {
            return false;
        }
        localX = pos.X - bounds.Left;
        railWidth = bounds.Width;
        return double.IsFinite(localX);
    }

    private double RailTrackWidth(double railWidth) => Math.Max(1.0, railWidth - EffectiveThumbDiameter);

    private double RailTrackLeft => EffectiveThumbDiameter * 0.5;

    private double PixelToPosition(double localX, double railWidth)
        => (localX - RailTrackLeft) / RailTrackWidth(railWidth) * ElasticSliderPhysics.TrackSpan;

    private double PositionToPixel(double pos, double railWidth)
        => RailTrackLeft + pos / ElasticSliderPhysics.TrackSpan * RailTrackWidth(railWidth);

    private int MarkIndexOf(double value)
    {
        if (Marks is not { Count: > 0 } marks) return -1;
        for (int i = 0; i < marks.Count; i++)
        {
            if (Math.Abs(marks[i].Value - value) < 1e-9)
            {
                return i;
            }
        }
        return -1;
    }

    private int DetentAt(double position, double trackWidth)
    {
        if (Marks is not { Count: > 0 } marks) return -1;
        int best = -1;
        double gap = ElasticSliderPhysics.DetentPixels + 1.0;
        double min = EffectiveMin;
        double max = EffectiveMax;
        for (int i = 0; i < marks.Count; i++)
        {
            double val = marks[i].Value;
            if (val < min || val > max) continue;
            double distance = Math.Abs((position - ToPosition(val)) / ElasticSliderPhysics.TrackSpan * trackWidth);
            if (distance <= ElasticSliderPhysics.DetentPixels && distance < gap)
            {
                best = i;
                gap = distance;
            }
        }
        return best;
    }

    private void OnRailPointerDown(PointerEvent e)
    {
        if (Disabled || !e.IsPrimary) return;
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;
        if (!TryGetRailLocalX(e, out double x, out double railWidth)) return;

        _isCoarsePointer = e.PointerType != PointerType.Mouse;
        double at = PixelToPosition(x, railWidth);
        double from = ShownPosition;
        bool grabbed = Math.Abs(x - PositionToPixel(from, railWidth))
            <= EffectiveThumbDiameter * 0.5 + ElasticSliderPhysics.ThumbReach;

        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        e.PreventDefault();

        _pointerFocusing = true;
        _showFocusRing = false;
        _controlRef.Current?.Focus();
        _pointerFocusing = false;

        _lag.Jump(0.0);
        _position.Jump(from);
        _pointerId = e.PointerId;
        _grab = grabbed ? at - from : 0.0;
        _detent = -1;
        _edge = from;
        _tracker.Reset();
        _overTracker.Reset();
        _dragging = true;
        CancelLinger();

        if (IsFullMotion)
        {
            _press.AnimateTo(1.0, ElasticSliderPhysics.ThumbSpring);
            _lift.AnimateTo(ElasticSliderPhysics.LiftedScale, ElasticSliderPhysics.ThumbSpring);
            EnsureLoopRunning();
        }
        else
        {
            _press.Jump(1.0);
            _lift.Jump(ElasticSliderPhysics.LiftedScale);
        }

        UpdateBubble();
        Follow(grabbed ? from + _grab : at, railWidth, GetTimeMs(e), first: true);
    }

    private void Follow(double at, double railWidth, double timeMs, bool first = false)
    {
        double trackWidth = RailTrackWidth(railWidth);
        bool full = IsFullMotion;
        double raw = at - _grab;
        double edge = Math.Clamp(raw, 0.0, ElasticSliderPhysics.TrackSpan);
        double overValue = full
            ? ElasticSliderPhysics.Rubber((raw - edge) / ElasticSliderPhysics.TrackSpan * trackWidth, ElasticSliderPhysics.Stretch)
            : 0.0;

        _over.Jump(overValue);
        _overTracker.Add(timeMs, overValue);

        int detent = DetentAt(edge, trackWidth);
        double placed = detent >= 0 ? ToPosition(Marks![detent].Value) : edge;
        if (first || detent != _detent)
        {
            if (detent >= 0 && !first)
            {
                Pulse(detent);
            }
            Glide(placed, full);
        }
        else
        {
            _position.Jump(placed);
        }

        _detent = detent;
        _edge = edge;
        _tracker.Add(timeMs, placed);
        _sway.Follow(ShownPosition, full);
        if (full && _sway.IsRunning)
        {
            EnsureLoopRunning();
        }

        SyncIconTransforms();
        InvalidateSurfaces();
        Emit(detent >= 0 ? Marks![detent].Value : Snap(ValueAt(edge)));
    }

    private void OnRailPointerMove(PointerEvent e)
    {
        if (Disabled || !_dragging || _pointerId != e.PointerId) return;
        if (e.CurrentTarget is { } target && !target.HasPointerCapture(e.PointerId))
        {
            EndDrag(0.0, release: false);
            return;
        }
        if (TryGetRailLocalX(e, out double x, out double railWidth))
        {
            Follow(PixelToPosition(x, railWidth), railWidth, GetTimeMs(e));
        }
    }

    private void OnRailPointerUp(PointerEvent e)
    {
        if (!_dragging || _pointerId != e.PointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        EndDrag(GetTimeMs(e), release: true);
    }

    private void OnRailPointerCancel(PointerEvent e)
    {
        if (!_dragging || _pointerId != e.PointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        EndDrag(0.0, release: false);
    }

    private void EndDrag(double timeMs, bool release)
    {
        _dragging = false;
        _pointerId = -1;

        double velocity = (release ? _tracker.Velocity(timeMs) : 0.0) + _lag.Velocity;
        double overVelocity = release ? _overTracker.Velocity(timeMs) : 0.0;
        double next = _detent >= 0 && Marks is not null && _detent < Marks.Count
            ? Marks[_detent].Value
            : Snap(ValueAt(_edge));

        double from = ShownPosition;
        double target = ToPosition(next);
        _lag.Jump(0.0);
        _position.Jump(from);
        _goal = target;

        if (IsFullMotion)
        {
            _position.AnimateTo(target, ElasticSliderPhysics.ThumbSpring, velocity);
            _over.AnimateTo(0.0, ElasticSliderPhysics.SnapBackSpring, overVelocity);
            _press.AnimateTo(0.0, ElasticSliderPhysics.ThumbSpring, 0.0);
            _lift.AnimateTo(1.0, ElasticSliderPhysics.ThumbSpring, 0.0);
            _sway.Follow(ShownPosition, animate: true);
            EnsureLoopRunning();
        }
        else
        {
            _position.Jump(target);
            _over.Jump(0.0);
            _press.Jump(0.0);
            _lift.Jump(1.0);
            _sway.Jump(target);
        }

        SyncIconTransforms();
        Emit(next);
        if (IsBubbleVisible)
        {
            HoldBubble();
        }
        else
        {
            UpdateBubble();
        }
        InvalidateSurfaces(includeMarks: true);
        RaiseCommitted();
    }

    private void CancelDragImmediate()
    {
        if (_pointerId >= 0 && _railRef.Current is { } rail)
        {
            rail.ReleasePointerCapture(_pointerId);
        }
        _pointerId = -1;
        _dragging = false;
        CancelLinger();
        _lag.Jump(0.0);
        _over.Jump(0.0);
        _press.Jump(0.0);
        _lift.Jump(1.0);
        _position.Jump(ToPosition(_latest));
        _sway.Jump(_position.Value);
        SyncIconTransforms();
        UpdateBubble();
        InvalidateSurfaces(includeMarks: true);
    }

    private bool TryGetMarksLocalPoint(PointerEvent e, out Point localPt)
    {
        localPt = default;
        if (_marksRef.Current is not { IsAttached: true } marksEl) return false;
        var bounds = marksEl.BoundingRect;
        if (!bounds.IsFinite) return false;
        var pos = e.Position;
        if (marksEl.Root?.Pipeline is RenderPipeline pipeline && !pipeline.TryMapToElement(marksEl, pos, out pos))
        {
            return false;
        }
        localPt = new Point(pos.X - bounds.Left, pos.Y - bounds.Top);
        return true;
    }

    private void OnMarksPointerMove(PointerEvent e)
    {
        if (Disabled || e.PointerType == PointerType.Touch) return;
        if (!TryGetMarksLocalPoint(e, out var pt)) return;
        int hit = _marksRenderer.HitTest(pt);
        if (hit != _hoverMark)
        {
            _hoverMark = hit;
            _marksRef.Current?.SetStyleOverride("cursor", hit >= 0 ? "pointer" : null);
            (_marksRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void OnMarksPointerLeave(PointerEvent e)
    {
        if (_hoverMark >= 0)
        {
            _hoverMark = -1;
            _marksRef.Current?.SetStyleOverride("cursor", null);
            (_marksRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }

    private void OnMarksPointerDown(PointerEvent e)
    {
        if (Disabled) return;
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;
        if (!TryGetMarksLocalPoint(e, out var pt)) return;
        _pressedMark = _marksRenderer.HitTest(pt);
        if (_pressedMark >= 0)
        {
            e.PreventDefault();
        }
    }

    private void OnMarksPointerUp(PointerEvent e)
    {
        int pressed = _pressedMark;
        _pressedMark = -1;
        if (Disabled || pressed < 0) return;
        if (!TryGetMarksLocalPoint(e, out var pt)) return;
        if (_marksRenderer.HitTest(pt) == pressed && pressed < _marksRenderer.Entries.Count)
        {
            e.PreventDefault();
            double val = _marksRenderer.Entries[pressed].Value;
            if (Math.Abs(val - _latest) > 1e-9)
            {
                Emit(val);
                SyncThumb(animate: true);
                Pulse(MarkIndexOf(val));
                RaiseCommitted();
            }
        }
    }

    #endregion

    #region Keyboard & Focus

    private void OnControlFocus(FocusEvent e)
    {
        if (!_pointerFocusing && !Disabled)
        {
            _showFocusRing = true;
            InvalidateSurfaces();
        }
    }

    private void OnControlBlur(FocusEvent e)
    {
        _keyed = false;
        _showFocusRing = false;
        UpdateBubble();
        InvalidateSurfaces();
    }

    private void OnControlKeyDown(KeyEvent e)
    {
        if (e.Key is "Enter" or " ")
        {
            e.PreventDefault();
            return;
        }
        if (Disabled || e.DefaultPrevented) return;
        if ((e.Modifiers & (KeyModifiers.Control | KeyModifiers.Alt | KeyModifiers.Meta | KeyModifiers.AltGraph)) != 0)
        {
            return;
        }

        double now = _latest;
        double step = EffectiveStep;
        double large = EffectiveLargeStep;
        bool shift = e.Modifiers.HasFlag(KeyModifiers.Shift);

        double? wanted = e.Key switch
        {
            "ArrowRight" or "ArrowUp" => now + (shift ? large : step),
            "ArrowLeft" or "ArrowDown" => now - (shift ? large : step),
            "PageUp" => now + large,
            "PageDown" => now - large,
            "Home" => EffectiveMin,
            "End" => EffectiveMax,
            _ => null,
        };
        if (wanted is null) return;

        e.PreventDefault();
        _keyed = true;
        _showFocusRing = true;
        UpdateBubble();

        double next = Snap(wanted.Value);
        if (next == now)
        {
            // At a limit, the track still bumps toward the key press and springs back.
            int toward = Math.Sign(wanted.Value - now);
            if (toward != 0 && IsFullMotion)
            {
                _over.AnimateTo(0.0, ElasticSliderPhysics.SnapBackSpring, toward * ElasticSliderPhysics.BumpSpeed);
                EnsureLoopRunning();
            }
            InvalidateSurfaces();
            return;
        }

        Emit(next);
        SyncThumb(animate: true);
        Pulse(MarkIndexOf(next));
        RaiseCommitted();
    }

    #endregion

    #region Internal Inspection (Tests)

    internal double CurrentValue => _latest;
    internal bool IsDragging => _dragging;
    internal bool IsTagShown => _tagShown;
    internal bool IsAnimating => _loopTimer is not null || AnyChannelRunning();
    internal double SwayPosition => _sway.Position;
    internal double SwayVelocity => _sway.Velocity;
    internal double TagOpacity => _tagOpacity.Value;
    internal double ReadoutOpacity => _readoutOpacity.Value;
    internal int BuildCount => _buildCount;

    #endregion
}
