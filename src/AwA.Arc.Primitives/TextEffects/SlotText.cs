using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Arc slot text: text and numbers that spin into their new value like slot machine reels (1:1 port of
/// official <c>TKCode.Arc/TextEffects/SlotText</c>). Every character is a reel; digits count through the
/// wheel in the direction the number moved, letters shuffle deterministically through their alphabet, and
/// reels stop left-to-right with a soft cubic-bezier landing that never passes the target.
/// <para>
/// Rendered on a retained <see cref="DrawingSurface"/> with cached single-glyph
/// <see cref="AwAUI.Text.TextLayout"/> instances, edge-fade clipping, and speed-proportional motion blur —
/// achieving <b>zero per-frame DOM rebuilds</b> and stopping <see cref="UIClock"/> immediately on settle
/// or unmount.
/// </para>
/// </summary>
[SuppressMessage("Design", "CA1001:Types that own disposable fields should be disposable", Justification = "Clock handle is disposed in Component.OnUnmount.")]
public sealed partial class SlotText : Component
{
    private SlotTextEngine _engine => field ??= new();
    private SlotTextRenderer _renderer => field ??= new();
    private Ref<Element> _rootRef => field ??= new();
    private Ref<Element> _surfaceRef => field ??= new();

    private IDisposable? _loopTimer;
    private Action? _frameTick;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    private Func<DrawingSurfaceMeasureContext, Size>? _measureDelegate;
    private Func<Size, float>? _baselineDelegate;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;
    private Func<string, double>? _widthResolver;

    private int _paintVersion;
    private int _layoutVersion;

    // Plain snapshot fields (never State<T> writes during Build!)
    private bool _initialized;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;
    private ArcDesignTokens? _lastTokens;
    private object? _lastPropValue;
    private string? _lastPropText;
    private Func<double, string>? _lastPropFormat;
    private SlotTextAlign? _lastPropAlign;
    private int _lastPropSpins = 1;
    private TimeSpan _lastEffectiveDuration;
    private TimeSpan _lastEffectiveStagger;
    private bool _lastPropTabular = true;
    private int _lastPropReplayKey;
    private double _lastLineHeightEm = 1.15;
    private double _lastCellPitchEm = 1.6;
    private double _lastWindowInsetYEm = 0.22;
    private double _lastWindowInsetXEm = 0.08;
    private double _lastEdgeFadeEm = 0.24;

    private static readonly TimeSpan DefaultDuration = TimeSpan.FromSeconds(0.9);
    private static readonly TimeSpan DefaultStagger = TimeSpan.FromSeconds(0.07);
    private const int DefaultRollSteps = 6;
    private const int DefaultStepDurationMs = 40;

    // ---- Public API (100% backward compatible + 1:1 TKCode.Arc API) ---------------------------

    /// <summary>Target string or numeric readout to display when <see cref="Value"/> is null.</summary>
    public string Text { get; set; } = "";

    /// <summary>
    /// The value to show (1:1 <c>TKCode.Arc</c>). A number goes through <see cref="Format"/> (default en-US
    /// grouping with up to three decimals); any other value renders as text. Takes precedence over <see cref="Text"/> when non-null.
    /// </summary>
    public object? Value { get; set; }

    /// <summary>Formats a numeric <see cref="Value"/>. Null uses en-US grouping with up to three decimals (<c>"#,##0.###"</c>).</summary>
    public Func<double, string>? Format { get; set; }

    /// <summary>How long the first reel spins (default <c>0.9s</c>). Later reels add <see cref="Stagger"/> each.</summary>
    public TimeSpan Duration { get; set; } = DefaultDuration;

    /// <summary>The time between reels stopping, left to right (default <c>0.07s</c>).</summary>
    public TimeSpan Stagger { get; set; } = DefaultStagger;

    /// <summary>Extra full turns a digit makes before it lands (default <c>1</c>). <c>0</c> rolls straight to the new digit.</summary>
    public int Spins { get; set; } = 1;

    /// <summary>Which end reels are matched from when the length changes. Null uses <see cref="SlotTextAlign.End"/> for numbers and <see cref="SlotTextAlign.Start"/> for text.</summary>
    public SlotTextAlign? Align { get; set; }

    /// <summary>Announces new values politely to screen readers (<c>aria-live="polite"</c>).</summary>
    public bool Announce { get; set; }

    /// <summary>When true, hovering the control replays a slot spin on all reels without rebuilding the DOM.</summary>
    public bool ReplayOnHover { get; set; }

    /// <summary>Incrementing or changing this key triggers a reel replay under Full motion.</summary>
    public int ReplayKey { get; set; }

    /// <summary>Legacy roll step count (default <c>6</c>). When customized without changing <see cref="Duration"/>, derives spin duration as <c>RollSteps * StepDurationMs</c>.</summary>
    public int RollSteps { get; set; } = DefaultRollSteps;

    /// <summary>Legacy milliseconds per roll tick (default <c>40</c>). When customized without changing <see cref="Duration"/>, scales spin duration.</summary>
    public int StepDurationMs { get; set; } = DefaultStepDurationMs;

    /// <summary>Uses tabular numeral metrics (<c>tnum</c>) for crisp horizontal alignment (default <c>true</c>).</summary>
    public bool Tabular { get; set; } = true;

    /// <summary>Height of the text line in <c>em</c> (TKCode.Arc <c>SlotTextToken.LineHeightEm = 1.15</c>).</summary>
    public double LineHeightEm { get; set; } = 1.15;

    /// <summary>Distance between two cells of a reel in <c>em</c> (TKCode.Arc <c>SlotTextToken.CellPitchEm = 1.6</c>).</summary>
    public double CellPitchEm { get; set; } = 1.6;

    /// <summary>How far a reel's clip window reaches past the line at the top and bottom in <c>em</c> (TKCode.Arc <c>0.22</c>).</summary>
    public double WindowInsetYEm { get; set; } = 0.22;

    /// <summary>How far a reel's clip window reaches past the slot horizontally in <c>em</c> (TKCode.Arc <c>0.08</c>).</summary>
    public double WindowInsetXEm { get; set; } = 0.08;

    /// <summary>Height over which moving glyphs fade at the window's top and bottom edges in <c>em</c> (TKCode.Arc <c>0.24</c>).</summary>
    public double EdgeFadeEm { get; set; } = 0.24;

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Diagnostic & Programmatic Inspection Surface -----------------------------------------

    /// <summary>Number of times <see cref="Build"/> executed (stays constant across all animation frames).</summary>
    public int BuildCount { get; private set; }

    /// <summary>Number of times the retained <see cref="DrawingSurface"/> painted.</summary>
    public int PaintCount { get; private set; }

    /// <summary>Number of times the retained <see cref="DrawingSurface"/> measured its intrinsic size.</summary>
    public int MeasureCount { get; private set; }

    /// <summary>True while any reel is spinning or morphing width.</summary>
    public bool IsAnimating => _loopTimer is not null || _engine.IsMoving;

    /// <summary>True when all reels have landed at rest.</summary>
    public bool IsSettled => !IsAnimating;

    /// <summary>The formatted text currently displayed.</summary>
    public string DisplayText => _initialized ? _engine.Text : SlotTextEngine.FormatValueStatic(Value, Text, Format);

    /// <summary>The characters of the reels shown now, exiting ones included (tests).</summary>
    internal IReadOnlyList<string> ReelCharacters => _engine.GetReelCharacters();

    /// <summary>The cells of a reel (tests).</summary>
    internal IReadOnlyList<string> ReelStrip(int index) => _engine.Reels[index].Strip;

    /// <summary>Where a reel is now, in cells (tests).</summary>
    internal double ReelPosition(int index) => _engine.Reels[index].Position.Value;

    /// <summary>Whether a reel is currently spinning (tests).</summary>
    internal bool ReelIsSpinning(int index) => _engine.Reels[index].Position.IsRunning;

    /// <summary>The width a reel has now in logical pixels (tests).</summary>
    internal double ReelWidth(int index) => _engine.SlotWidth(_engine.Reels[index], GetWidthResolver());

    /// <summary>The reel's cells, from what is visible now to the target (exact 1:1 with TKCode.Arc).</summary>
    internal static string[] BuildStrip(string from, string to, int spins, bool rising, int seed)
        => SlotTextEngine.BuildStrip(from, to, spins, rising, seed);

    /// <summary>The motion blur of a reel at <paramref name="velocity"/> cells per second (Arc: 0.05 px per cell/s, max 2.4 px).</summary>
    internal static double BlurFor(double velocity) => SlotTextEngine.BlurFor(velocity);

    /// <summary>
    /// Programmatically updates the displayed value and spins changed reels with <b>zero</b> DOM rebuilds.
    /// </summary>
    public void SetValue(object? nextValue)
    {
        SyncEngineConfiguration();
        var motion = EffectiveMotionLevel;
        bool layoutChanged = _engine.Sync(nextValue, Text, IsMounted, motion, GetWidthResolver(), out bool visualChanged);
        _initialized = true;
        SyncRuntimeAttributes();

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

    /// <summary>Replays a staggered slot spin across all reels with <b>zero</b> DOM rebuilds.</summary>
    public void Replay()
    {
        if (!IsMounted)
        {
            return;
        }
        SyncEngineConfiguration();
        if (_engine.Replay(EffectiveMotionLevel))
        {
            SyncRuntimeAttributes();
            InvalidateSurfacePaint();
            EnsureLoop();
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

        TimeSpan effDuration = ResolveEffectiveDuration();
        TimeSpan effStagger = ResolveEffectiveStagger();

        bool contentChanged = !_initialized
            || !Equals(_lastPropValue, Value)
            || !string.Equals(_lastPropText, Text, StringComparison.Ordinal)
            || !ReferenceEquals(_lastPropFormat, Format)
            || _lastPropAlign != Align;

        bool replayTriggered = _initialized && _lastPropReplayKey != ReplayKey;

        bool styleChanged = !_initialized
            || _lastPropTabular != Tabular
            || Math.Abs(_lastLineHeightEm - LineHeightEm) > 1e-6;

        bool paintConfigChanged = !_initialized
            || Math.Abs(_lastCellPitchEm - CellPitchEm) > 1e-6
            || Math.Abs(_lastWindowInsetYEm - WindowInsetYEm) > 1e-6
            || Math.Abs(_lastWindowInsetXEm - WindowInsetXEm) > 1e-6
            || Math.Abs(_lastEdgeFadeEm - EdgeFadeEm) > 1e-6
            || _lastPropSpins != Spins
            || _lastEffectiveDuration != effDuration
            || _lastEffectiveStagger != effStagger;

        _lastPropValue = Value;
        _lastPropText = Text;
        _lastPropFormat = Format;
        _lastPropAlign = Align;
        _lastPropSpins = Spins;
        _lastEffectiveDuration = effDuration;
        _lastEffectiveStagger = effStagger;
        _lastPropTabular = Tabular;
        _lastPropReplayKey = ReplayKey;
        _lastLineHeightEm = LineHeightEm;
        _lastCellPitchEm = CellPitchEm;
        _lastWindowInsetYEm = WindowInsetYEm;
        _lastWindowInsetXEm = WindowInsetXEm;
        _lastEdgeFadeEm = EdgeFadeEm;

        _engine.Configure(Format, effDuration, effStagger, Spins, Align);

        if (contentChanged)
        {
            // On very first Build (before initial mount completes), land immediately like TKCode.Arc.
            bool animateChange = _initialized && IsMounted;
            bool layoutChanged = _engine.Sync(Value, Text, animateChange, motion, GetWidthResolver(), out bool visualChanged);
            _initialized = true;

            if (layoutChanged || styleChanged)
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
        else
        {
            if (replayTriggered && IsMounted && motion == ArcMotionLevel.Full)
            {
                _engine.Replay(motion);
                _paintVersion++;
            }
            if (styleChanged)
            {
                _layoutVersion++;
                _paintVersion++;
            }
            else if (themeChanged || paintConfigChanged)
            {
                _paintVersion++;
            }
        }

        if (IsMounted && _engine.IsMoving)
        {
            EnsureLoop();
        }
        else if (!_engine.IsMoving)
        {
            StopLoop();
        }

        SyncRuntimeAttributes();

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

        string display = _engine.Text;
        bool settled = !_engine.IsMoving;

        var srText = new UIText(display)
        {
            Class = "sr-only",
        };
        srText.Attributes["data-part"] = "value";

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
        surface.Attributes["data-part"] = "slot-reels";

        var root = new Div
        {
            Ref = _rootRef,
            AriaLabel = display,
            OnPointerEnter = ReplayOnHover ? OnHoverReplay : null,
            Children = [srText, surface],
        };
        root.Attributes["data-settled"] = settled ? "true" : "false";
        root.Attributes["data-text"] = display;
        if (Announce)
        {
            root.Attributes["aria-live"] = "polite";
        }

        return ArcParts.Style(
            root,
            "arc-slot-text",
            ArcParts.Cn("relative inline-flex items-baseline font-semibold text-foreground", Tabular ? "tabular-nums" : null),
            Class,
            Rest);
    }

    private void OnHoverReplay(PointerEvent _) => Replay();

    private void SyncEngineConfiguration()
    {
        _engine.Configure(Format, ResolveEffectiveDuration(), ResolveEffectiveStagger(), Spins, Align);
    }

    private TimeSpan ResolveEffectiveDuration()
    {
        bool hasLegacyTiming = RollSteps != DefaultRollSteps || StepDurationMs != DefaultStepDurationMs;
        if (Duration == DefaultDuration && hasLegacyTiming)
        {
            int steps = Math.Clamp(RollSteps, 1, 20);
            int stepMs = Math.Clamp(StepDurationMs, 16, 200);
            return TimeSpan.FromMilliseconds(steps * stepMs);
        }
        return Duration < TimeSpan.Zero ? TimeSpan.Zero : Duration;
    }

    private TimeSpan ResolveEffectiveStagger()
    {
        bool hasLegacyTiming = RollSteps != DefaultRollSteps || StepDurationMs != DefaultStepDurationMs;
        if (Stagger == DefaultStagger && Duration == DefaultDuration && hasLegacyTiming)
        {
            int stepMs = Math.Clamp(StepDurationMs, 16, 200);
            return TimeSpan.FromMilliseconds(Math.Min(20.0, stepMs * 0.4));
        }
        return Stagger < TimeSpan.Zero ? TimeSpan.Zero : Stagger;
    }

    private Func<string, double> GetWidthResolver()
        => _widthResolver ??= _renderer.MeasureGlyphWidthCached;

    private void SyncRuntimeAttributes()
    {
        if (_rootRef.Current is not { } root)
        {
            return;
        }
        string display = _engine.Text;
        root.SetAttributeOverride("data-settled", _engine.IsMoving ? "false" : "true");
        root.SetAttributeOverride("data-text", display);
        root.SetAttributeOverride("aria-label", display);
    }

    // ---- Retained DrawingSurface Callbacks (ZERO DOM rebuilds!) -------------------------------

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        MeasureCount++;
        var tokens = ArcThemeManager.PeekTokens();
        return _renderer.Measure(ctx.TextEngine, ctx.Style, tokens, _engine, Tabular, LineHeightEm);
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
            Tabular,
            LineHeightEm,
            CellPitchEm,
            WindowInsetYEm,
            WindowInsetXEm,
            EdgeFadeEm);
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
            SyncRuntimeAttributes();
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
        else if (dt > SlotTextEngine.MaxFrameDt) dt = SlotTextEngine.MaxFrameDt;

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
        else
        {
            SyncRuntimeAttributes();
        }
    }
}
