using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Odometer rolling-digit and spring-counting numeric display ported 1:1 from official
/// <c>TKCode.Arc/Charts/AnimatedCounter</c> and <c>TKCode.Arc.Core/Primitives/RollingDigits</c>.
/// <para>
/// Supports both true directional per-digit place-value-keyed rolling drums (<see cref="UseRollingDigits"/> = true)
/// with smooth column width morphing on <see cref="ArcSpring.Morph"/> and smooth analytical spring-driven
/// continuous numeric counting (<see cref="UseRollingDigits"/> = false). Rendered via a retained
/// <see cref="DrawingSurface"/> with cached tabular <see cref="AwAUI.Text.TextLayout"/> glyphs so animation
/// frames perform <b>zero</b> DOM rebuilds and stop the <see cref="UIClock"/> immediately upon settle or unmount.
/// </para>
/// </summary>
public sealed partial class AnimatedCounter : Component
{
    private AnimatedCounterEngine _engine => field ??= new();
    private AnimatedCounterRenderer _renderer => field ??= new();
    private Ref<Element> _rootRef => field ??= new();
    private Ref<Element> _surfaceRef => field ??= new();

    private IDisposable? _loopTimer;
    private Action? _frameTick;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    private Func<DrawingSurfaceMeasureContext, Size>? _measureDelegate;
    private Func<Size, float>? _baselineDelegate;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;

    private int _paintVersion;
    private int _layoutVersion;

    // Plain snapshot fields (never State<T> writes during Build!)
    private bool _initialized;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;
    private ArcDesignTokens? _lastTokens;
    private double _lastPropValue = double.NaN;
    private string? _lastPropFormat;
    private int? _lastPropDecimals;
    private bool _lastPropCompact;
    private Func<double, string>? _lastPropFormatter;
    private string? _lastPropCultureName;
    private bool _lastPropUseGrouping = true;
    private bool _lastPropUseRollingDigits = true;
    private string? _lastPropPrefix;
    private string? _lastPropSuffix;
    private bool _lastPropIsArmed;
    private RollingDigitsFalloff _lastPropFalloff = RollingDigitsFalloff.Linear;
    private double _lastPropGlyphPitch = 1.0;

    // ---- Public API (100% backward compatible + full official TKCode.Arc API) -----------------

    /// <summary>The target numeric value to display; changes roll or count smoothly toward the new value.</summary>
    public double Value { get; set; }

    /// <summary>Optional label rendered above the counter with a blur-swap transition and 8px bottom margin.</summary>
    public string? Label { get; set; }

    /// <summary>Standard .NET numeric format string (default <c>"N0"</c>), used when <see cref="Decimals"/> is null and <see cref="Compact"/> is false.</summary>
    public string Format { get; set; } = "N0";

    /// <summary>Digits after the decimal point (negative values count as 0). Overrides default <see cref="Format"/> when specified.</summary>
    public int? Decimals { get; set; }

    /// <summary>Text placed before the number, such as a currency sign (<c>"$"</c>, <c>"€"</c>).</summary>
    public string? Prefix { get; set; }

    /// <summary>Text placed after the number, such as a unit or percent sign (<c>"%"</c>, <c>" USD"</c>, <c>" ms"</c>).</summary>
    public string? Suffix { get; set; }

    /// <summary>When true, formats large numbers using <see cref="ArcFormatting.Compact"/> (<c>K</c>/<c>M</c>/<c>B</c>).</summary>
    public bool Compact { get; set; }

    /// <summary>Optional custom numeric formatter (takes highest precedence over <see cref="Compact"/>, <see cref="Decimals"/>, and <see cref="Format"/>).</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Formatting culture name; fixed <c>"en-US"</c> by default so every machine renders identical separators.</summary>
    public string CultureName { get; set; } = "en-US";

    /// <summary>When true (default), includes thousand grouping separators when formatting via <see cref="Decimals"/> or default <see cref="Format"/>.</summary>
    public bool UseGrouping { get; set; } = true;

    /// <summary>
    /// When true (default), animates each changed digit column vertically like a directional odometer drum.
    /// When false, smoothly interpolates the continuous numeric value on <see cref="Spring"/>.
    /// </summary>
    public bool UseRollingDigits { get; set; } = true;

    /// <summary>Spring preset driving digit wheel rolls and numeric counting (default <see cref="ArcSpring.Smooth"/>).</summary>
    public ArcSpring Spring { get; set; } = ArcSpring.Smooth;

    /// <summary>Optional custom <see cref="SpringSpec"/> overriding <see cref="Spring"/> for post-reveal updates.</summary>
    public SpringSpec? WheelSpringSpec { get; set; }

    /// <summary>Optional timed tween duration overriding spring physics for post-reveal updates (Reduced/Off motion still jump).</summary>
    public TimeSpan? WheelTweenDuration { get; set; }

    /// <summary>Optional easing function <c>t ∈ [0,1] → progress</c> paired with <see cref="WheelTweenDuration"/> (defaults to cubic ease-out).</summary>
    public Func<double, double>? WheelTweenEasing { get; set; }

    /// <summary>When true, each digit wheel turns the shortest way around (e.g. 9 → 2 rolls +3 through 0, 1, 2) instead of following value direction.</summary>
    public bool IsShortestTurn { get; set; }

    /// <summary>Distance between neighbouring glyphs on a rolling wheel in <c>em</c> (default <c>1.0</c>).</summary>
    public double GlyphPitch { get; set; } = 1.0;

    /// <summary>How rolling glyphs fade with distance from the reading line (default <see cref="RollingDigitsFalloff.Linear"/>).</summary>
    public RollingDigitsFalloff Falloff { get; set; } = RollingDigitsFalloff.Linear;

    /// <summary>When true, value changes jump immediately without animating (e.g. while a user types).</summary>
    public bool IsInstant { get; set; }

    /// <summary>When true, plays the staggered zero-to-value reveal on initial mount under Full motion.</summary>
    public bool AnimateOnView { get; set; }

    /// <summary>When true, wheels rest at zero; clearing <see cref="IsArmed"/> to false plays the staggered zero-to-value reveal.</summary>
    public bool IsArmed { get; set; }

    /// <summary>Additional Tailwind CSS classes merged onto the root element.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Diagnostic & Programmatic Inspection Surface -----------------------------------------

    /// <summary>Number of times <see cref="Build"/> executed (stays constant across all animation frames).</summary>
    public int BuildCount { get; private set; }

    /// <summary>Number of times the retained <see cref="DrawingSurface"/> painted.</summary>
    public int PaintCount { get; private set; }

    /// <summary>Number of times the retained <see cref="DrawingSurface"/> measured its intrinsic size.</summary>
    public int MeasureCount { get; private set; }

    /// <summary>True while the animation clock is running or any wheel/presence/numeric track is still moving.</summary>
    public bool IsAnimating => _loopTimer is not null || _engine.IsMoving;

    /// <summary>Full formatted display text including <see cref="Prefix"/> and <see cref="Suffix"/>.</summary>
    public string DisplayText => _engine.DisplayText;

    /// <summary>Formatted numeric text without <see cref="Prefix"/> or <see cref="Suffix"/>.</summary>
    public string FormattedValue => _engine.FormattedValue;

    /// <summary>Live formatted numeric text currently painted (tracks intermediate values in counting mode).</summary>
    public string LiveFormattedValue => _engine.LiveFormattedValue;

    /// <summary>Accessible name announced for the counter (<c>"Label: DisplayText"</c> when <see cref="Label"/> is set).</summary>
    public string AccessibleName => string.IsNullOrEmpty(Label) ? _engine.DisplayText : $"{Label}: {_engine.DisplayText}";

    /// <summary>Live numeric value (interpolated value during continuous counting, or target value in rolling mode).</summary>
    public double CurrentNumericValue => _engine.CurrentNumericValue;

    /// <summary>Direction of the last numeric change (<c>+1</c> increasing, <c>-1</c> decreasing).</summary>
    public int Direction => _engine.Direction;

    /// <summary>Wheel targets of active digit columns, most significant first.</summary>
    public IReadOnlyList<double> WheelTargets => _engine.GetWheelTargets();

    /// <summary>Live wheel positions of active digit columns, most significant first.</summary>
    public IReadOnlyList<double> WheelPositions => _engine.GetWheelPositions();

    /// <summary>Live width presence (0..1) of active columns.</summary>
    public IReadOnlyList<double> ColumnPresences => _engine.GetColumnPresences();

    /// <summary>Number of active (non-leaving) formatted columns.</summary>
    public int ActiveColumnCount => _engine.ActiveColumnCount;

    /// <summary>Number of shrinking leaving columns currently animating out on <see cref="ArcSpring.Morph"/>.</summary>
    public int LeavingColumnCount => _engine.LeavingColumnCount;

    /// <summary>Computes glyph opacity for <paramref name="falloff"/> at wheel step <paramref name="distance"/>.</summary>
    public static double GlyphOpacity(RollingDigitsFalloff falloff, double distance)
        => AnimatedCounterEngine.GlyphOpacity(falloff, distance);

    /// <summary>Computes maximum visible wheel step reach for <paramref name="falloff"/>.</summary>
    public static double GlyphReach(RollingDigitsFalloff falloff, double lineHeight, double pitch)
        => AnimatedCounterEngine.GlyphReach(falloff, lineHeight, pitch);

    /// <summary>
    /// Programmatically updates the displayed value without triggering a component <see cref="Build"/>.
    /// Useful for high-frequency live telemetry streams.
    /// </summary>
    public void SetValue(double nextValue)
    {
        var motion = EffectiveMotionLevel;
        SyncEngineConfiguration();
        bool layoutChanged = _engine.SyncValue(nextValue, motion, IsArmed, animateOnFirstMount: false, out bool visualChanged);
        _rootRef.Current?.SetAttributeOverride("aria-label", AccessibleName);

        if (layoutChanged)
        {
            InvalidateSurfaceLayout();
        }
        else if (visualChanged)
        {
            InvalidateSurfacePaint();
        }

        if (_engine.IsMoving)
        {
            EnsureLoop();
        }
        else
        {
            StopLoop();
        }
    }

    /// <summary>Replays the official TKCode.Arc staggered zero-to-value reveal without rebuilding the DOM.</summary>
    public void PlayReveal()
    {
        var motion = EffectiveMotionLevel;
        SyncEngineConfiguration();
        _engine.PlayReveal(motion);
        InvalidateSurfacePaint();

        if (_engine.IsMoving)
        {
            EnsureLoop();
        }
        else
        {
            StopLoop();
        }
    }

    // ---- Lifecycle ----------------------------------------------------------------------------

    protected override void OnUnmount()
    {
        StopLoop();
    }

    protected override Node Build()
    {
        BuildCount++;

        var tokens = ArcThemeManager.Tokens;
        var motion = ArcThemeManager.MotionLevel;
        bool motionChanged = _initialized && motion != _lastMotionLevel;
        _lastMotionLevel = motion;

        bool themeChanged = !ReferenceEquals(_lastTokens, tokens);
        _lastTokens = tokens;

        bool configChanged = !_initialized
            || !_lastPropValue.Equals(Value)
            || !string.Equals(_lastPropFormat, Format, StringComparison.Ordinal)
            || _lastPropDecimals != Decimals
            || _lastPropCompact != Compact
            || !ReferenceEquals(_lastPropFormatter, ValueFormatter)
            || !string.Equals(_lastPropCultureName, CultureName, StringComparison.Ordinal)
            || _lastPropUseGrouping != UseGrouping
            || _lastPropUseRollingDigits != UseRollingDigits
            || !string.Equals(_lastPropPrefix, Prefix, StringComparison.Ordinal)
            || !string.Equals(_lastPropSuffix, Suffix, StringComparison.Ordinal)
            || _lastPropIsArmed != IsArmed;

        bool paintConfigChanged = !_initialized
            || _lastPropFalloff != Falloff
            || Math.Abs(_lastPropGlyphPitch - GlyphPitch) > 1e-6;

        bool affixChanged = _initialized &&
            (!string.Equals(_lastPropPrefix, Prefix, StringComparison.Ordinal) ||
             !string.Equals(_lastPropSuffix, Suffix, StringComparison.Ordinal) ||
             !string.Equals(_lastPropCultureName, CultureName, StringComparison.Ordinal) ||
             _lastPropUseRollingDigits != UseRollingDigits);

        _lastPropValue = Value;
        _lastPropFormat = Format;
        _lastPropDecimals = Decimals;
        _lastPropCompact = Compact;
        _lastPropFormatter = ValueFormatter;
        _lastPropCultureName = CultureName;
        _lastPropUseGrouping = UseGrouping;
        _lastPropUseRollingDigits = UseRollingDigits;
        _lastPropPrefix = Prefix;
        _lastPropSuffix = Suffix;
        _lastPropIsArmed = IsArmed;
        _lastPropFalloff = Falloff;
        _lastPropGlyphPitch = GlyphPitch;

        SyncEngineConfiguration();

        if (configChanged)
        {
            bool layoutChanged = _engine.SyncValue(
                Value,
                motion,
                IsArmed,
                animateOnFirstMount: !_initialized && AnimateOnView,
                out bool visualChanged);

            _initialized = true;

            if (layoutChanged || affixChanged)
            {
                _layoutVersion++;
                _paintVersion++;
            }
            else if (visualChanged || themeChanged || paintConfigChanged)
            {
                _paintVersion++;
            }
        }
        else if (motionChanged && motion != ArcMotionLevel.Full)
        {
            bool layoutChanged = _engine.SettleAll();
            StopLoop();
            if (layoutChanged)
            {
                _layoutVersion++;
            }
            _paintVersion++;
        }
        else if (themeChanged || paintConfigChanged)
        {
            _paintVersion++;
        }

        if (IsMounted && _engine.IsMoving)
        {
            EnsureLoop();
        }
        else if (!_engine.IsMoving)
        {
            StopLoop();
        }

        UseEffect(() =>
        {
            if (_engine.IsMoving)
            {
                EnsureLoop();
            }
            return null;
        });

        _measureDelegate ??= MeasureSurface;
        _baselineDelegate ??= ComputeBaseline;
        _paintDelegate ??= PaintSurface;

        bool hasLabel = !string.IsNullOrEmpty(Label);
        var children = new NodeList(hasLabel ? 3 : 2);

        if (hasLabel)
        {
            var labelWrap = new Span
            {
                Class = "mb-2 block text-xs font-normal tracking-normal text-muted leading-none",
                Children =
                [
                    new ArcBlurSwap
                    {
                        ContentKey = Label!,
                        Mode = ArcSwapMode.BlurSwap,
                        Content = new UIText(Label!),
                    },
                ],
            };
            labelWrap.Attributes["data-part"] = "label";
            children.Add(labelWrap);
        }

        // Visually hidden accessible text keeps DOM TextContent & screen readers in exact sync.
        var srValue = new UIText(_engine.DisplayText)
        {
            Class = "sr-only",
        };
        srValue.Attributes["data-part"] = "value";
        children.Add(srValue);

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            Baseline = _baselineDelegate,
            LayoutVersion = _layoutVersion,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            Class = "inline-block align-baseline shrink-0 select-none pointer-events-none",
        };
        surface.Attributes["aria-hidden"] = "true";
        surface.Attributes["data-part"] = UseRollingDigits ? "rolling-digits" : "counter-digits";
        children.Add(surface);

        var root = new Span
        {
            Ref = _rootRef,
            AriaLabel = AccessibleName,
            Children = children,
        };
        root.Attributes["data-mode"] = UseRollingDigits ? "rolling" : "counting";
        root.Attributes["data-armed"] = IsArmed ? "true" : "false";

        string defaultClasses = hasLabel
            ? "relative inline-flex flex-col items-start font-semibold tabular-nums text-foreground"
            : "relative inline-flex items-baseline font-semibold tabular-nums text-foreground";

        return ArcParts.Style(
            root,
            "arc-animated-counter",
            defaultClasses,
            Class,
            Rest);
    }

    private void SyncEngineConfiguration()
    {
        _engine.Configure(
            Prefix,
            Suffix,
            Format,
            Decimals,
            Compact,
            ValueFormatter,
            CultureName,
            UseGrouping,
            UseRollingDigits,
            Spring,
            WheelSpringSpec,
            WheelTweenDuration,
            WheelTweenEasing,
            IsShortestTurn,
            IsInstant);
    }

    // ---- Retained DrawingSurface Callbacks (ZERO DOM rebuilds!) -------------------------------

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        MeasureCount++;
        var tokens = ArcThemeManager.PeekTokens();
        return _renderer.Measure(ctx.TextEngine, ctx.Style, tokens, _engine);
    }

    private float ComputeBaseline(Size _) => _renderer.Baseline;

    private void PaintSurface(DrawingSurfacePaintContext ctx)
    {
        PaintCount++;
        var tokens = ArcThemeManager.PeekTokens();
        _renderer.Paint(
            ctx.DrawingContext,
            ctx.ContentBox,
            ctx.TextEngine,
            ctx.Style,
            tokens,
            _engine,
            Falloff,
            GlyphPitch);
    }

    private void InvalidateSurfacePaint()
    {
        _paintVersion++;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    private void InvalidateSurfaceLayout()
    {
        _layoutVersion++;
        _paintVersion++;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidateLayout();
        }
    }

    // ---- UIClock Animation Loop (Stops Immediately on Settle & Unmount!) ----------------------

    private static ArcMotionLevel EffectiveMotionLevel => ArcThemeManager.Peek().MotionLevel;

    private void EnsureLoop()
    {
        if (_loopTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        _loopTimer = clock.ScheduleFrame(_frameTick ??= OnTick);
    }

    private void StopLoop()
    {
        _loopTimer?.Dispose();
        _loopTimer = null;
        _hasLastTickTime = false;
    }

    private void OnTick()
    {
        _loopTimer = null;
        if (!IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        if (EffectiveMotionLevel != ArcMotionLevel.Full)
        {
            bool settledLayout = _engine.SettleAll();
            if (settledLayout)
            {
                InvalidateSurfaceLayout();
            }
            else
            {
                InvalidateSurfacePaint();
            }
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 1.0 / 60.0;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0001) dt = 1.0 / 60.0;
        else if (dt > AnimatedCounterEngine.MaxFrameDt) dt = AnimatedCounterEngine.MaxFrameDt;

        bool moving = _engine.Step(dt, out bool layoutChanged);

        if (layoutChanged)
        {
            InvalidateSurfaceLayout();
        }
        else
        {
            InvalidateSurfacePaint();
        }

        if (moving && Root?.Clock is { } nextClock)
        {
            _loopTimer = nextClock.ScheduleFrame(_frameTick ??= OnTick);
        }
    }
}
