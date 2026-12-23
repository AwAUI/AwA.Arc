using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;

namespace AwA.Arc;

/// <summary>
/// Staggered headline and paragraph reveal ported 1:1 from official <c>TKCode.Arc/TextEffects/TextReveal</c>.
/// <para>
/// Each word (or character when <see cref="RevealBy"/> is <see cref="TextRevealUnit.Character"/>) rises
/// <c>0.62em</c> out of a feathered bottom clip mask over <c>760ms</c> (<c>Enter</c> cubic-bezier) while
/// fading in over <c>440ms</c> (<c>Standard</c>) and sharpening from Gaussian blur (<c>8px</c> headings,
/// <c>4px</c> paragraphs) over <c>580ms</c> (<c>Enter</c>). Lines balance cleanly within
/// <see cref="MaxWidthInChars"/> (default <c>24ch</c>) with CJK punctuation-aware wrapping, and total stagger
/// stays capped under <c>480ms</c>.
/// </para>
/// <para>
/// Rendered on a retained <see cref="DrawingSurface"/> with cached <see cref="AwAUI.Text.TextLayout"/>s so
/// animation frames perform <b>zero</b> DOM rebuilds on <see cref="TextReveal"/> (<see cref="BuildCount"/>
/// strictly constant across 60+ frames and across <see cref="Replay"/>) and stop the <see cref="UIClock"/>
/// immediately upon settle, under <see cref="ArcMotionLevel.Off"/>, when untriggered, or on unmount.
/// </para>
/// </summary>
public sealed partial class TextReveal : Component
{
    private TextRevealEngine _engine => field ??= new();
    private TextRevealRenderer _renderer => field ??= new();
    private Ref<Element> _rootRef => field ??= new();
    private Ref<Element> _surfaceRef => field ??= new();

    private State<bool>? _srHiddenState;
    private IDisposable? _loopTimer;
    private Action? _frameTick;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    private Func<DrawingSurfaceMeasureContext, Size>? _measureDelegate;
    private Func<Size, float>? _baselineDelegate;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;

    private int _paintVersion;
    private int _layoutVersion;
    private bool _hasImperativeTriggerOverride;
    private bool _imperativeTriggered;

    // Plain snapshot fields (never State<T> writes during Build!)
    private bool _initialized;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;
    private ArcDesignTokens? _lastTokens;
    private string? _lastPropText;
    private int _lastPropReplayKey;
    private int _lastPropStaggerMs = 40;
    private int? _lastPropCharStaggerMs;
    private int _lastPropDelayMs;
    private TimeSpan? _lastPropDelay;
    private TextLevel _lastPropLevel = TextLevel.H2;
    private TextRevealUnit _lastPropRevealBy = TextRevealUnit.Word;
    private bool _lastPropIsTriggered = true;
    private double _lastPropMaxWidthInChars = TextRevealEngine.DefaultLineLengthChars;
    private bool _lastPropBalanceLines = true;
    private double? _lastPropTracking;
    private double? _lastPropLeading;
    private double? _lastPropBlurRadius;
    private int _lastPropRiseDurationMs = 760;
    private int _lastPropFadeDurationMs = 440;
    private int _lastPropFocusDurationMs = 580;
    private bool _lastPropCapTotalStagger = true;

    // ---- Public API (100% backward compatible + full 1:1 TKCode.Arc surface) ------------------

    /// <summary>Headline or paragraph text; use <c>\n</c> for deliberate line breaks.</summary>
    public string Text { get; set; } = "";

    /// <summary>Incrementing or changing this key replays the reveal entrance.</summary>
    public int ReplayKey { get; set; }

    /// <summary>Per-word stagger in milliseconds (default 40ms = <see cref="ArcMotionPresets.StaggerWord"/>).</summary>
    public int StaggerMs { get; set; } = 40;

    /// <summary>Optional explicit per-character stagger in milliseconds when <see cref="RevealBy"/> is <see cref="TextRevealUnit.Character"/> (defaults to 16ms).</summary>
    public int? CharStaggerMs { get; set; }

    /// <summary>Initial delay in milliseconds before the first unit begins rising (default 0).</summary>
    public int DelayMs { get; set; }

    /// <summary>Optional <see cref="TimeSpan"/> initial delay (1:1 TKCode.Arc); overrides <see cref="DelayMs"/> when set.</summary>
    public TimeSpan? Delay { get; set; }

    /// <summary>Semantic typography &amp; accessibility level (default <see cref="TextLevel.H2"/>, 1:1 TKCode.Arc).</summary>
    public TextLevel Level { get; set; } = TextLevel.H2;

    /// <summary>Reveal granularity: <see cref="TextRevealUnit.Word"/> (default) or <see cref="TextRevealUnit.Character"/>.</summary>
    public TextRevealUnit RevealBy { get; set; } = TextRevealUnit.Word;

    /// <summary>When false, the text waits hidden until set to true or <see cref="Trigger"/> is called (default true).</summary>
    public bool IsTriggered { get; set; } = true;

    /// <summary>Line length limit in <c>"0"</c> glyph widths (1:1 TKCode.Arc: <c>24ch</c>); <c>0</c> disables the limit.</summary>
    public double MaxWidthInChars { get; set; } = TextRevealEngine.DefaultLineLengthChars;

    /// <summary>Balances wrapped line widths evenly (CSS <c>text-wrap: balance</c>, default true).</summary>
    public bool BalanceLines { get; set; } = true;

    /// <summary>Optional letter spacing in <c>em</c> (defaults to <c>-0.03</c> for headings, <c>-0.01</c> for paragraphs).</summary>
    public double? Tracking { get; set; }

    /// <summary>Optional line height multiplier (defaults to <c>1.1</c> for headings, <c>1.4</c> for paragraphs).</summary>
    public double? Leading { get; set; }

    /// <summary>Optional starting blur radius in px (defaults to <c>8</c> for headings, <c>4</c> for paragraphs).</summary>
    public double? BlurRadius { get; set; }

    /// <summary>Vertical rise duration in milliseconds (default 760ms, 1:1 TKCode.Arc).</summary>
    public int RiseDurationMs { get; set; } = 760;

    /// <summary>Opacity fade-in duration in milliseconds (default 440ms, 1:1 TKCode.Arc).</summary>
    public int FadeDurationMs { get; set; } = 440;

    /// <summary>Blur-to-crisp focus duration in milliseconds (default 580ms, 1:1 TKCode.Arc).</summary>
    public int FocusDurationMs { get; set; } = 580;

    /// <summary>When true (default, 1:1 TKCode.Arc), shortens per-unit stagger so total stagger stays under 480ms.</summary>
    public bool CapTotalStagger { get; set; } = true;

    /// <summary>Additional Tailwind classes merged onto the root element.</summary>
    public string? Class { get; set; }

    /// <summary>Additional attributes forwarded to the root element.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Diagnostics & Programmatic Inspection Surface ----------------------------------------

    /// <summary>Number of times <see cref="Build"/> executed (stays strictly constant across animation frames).</summary>
    public int BuildCount { get; private set; }

    /// <summary>Number of times the retained <see cref="DrawingSurface"/> painted.</summary>
    public int PaintCount { get; private set; }

    /// <summary>Number of times the retained <see cref="DrawingSurface"/> measured its intrinsic size.</summary>
    public int MeasureCount { get; private set; }

    /// <summary>True while the staggered reveal animation is running.</summary>
    public bool IsRevealing => _engine.IsRevealing;

    /// <summary>True while the text waits hidden for <see cref="IsTriggered"/> / <see cref="Trigger"/>.</summary>
    public bool IsWaiting => _engine.IsWaiting;

    /// <summary>True while the <see cref="UIClock"/> animation loop is actively scheduled.</summary>
    public bool IsAnimating => _loopTimer is not null;

    /// <summary>Current animation elapsed time in seconds.</summary>
    public double ElapsedSeconds => _engine.Elapsed;

    /// <summary>Total duration of the active reveal timeline in seconds.</summary>
    public double TotalDurationSeconds => _engine.TotalDuration;

    /// <summary>Total number of staggered units (words or characters) in the current text.</summary>
    public int TotalUnits => _engine.UnitCount;

    /// <summary>Number of units that have begun appearing.</summary>
    public int VisibleUnitCount => _engine.VisibleUnitCount;

    /// <summary>Number of laid-out visual lines after balanced wrapping.</summary>
    public int LineCount => _renderer.LineCount;

    /// <summary>Accessible name with line breaks flattened to spaces (1:1 TKCode.Arc).</summary>
    public string AccessibleName => (Text ?? string.Empty).Replace("\r\n", " ", StringComparison.Ordinal).Replace('\n', ' ');

    /// <summary>Heading level (1–3 for H1–H3, 0 for Paragraph; 1:1 TKCode.Arc).</summary>
    public int HeadingLevel => Level switch
    {
        TextLevel.H1 => 1,
        TextLevel.H2 => 2,
        TextLevel.H3 => 3,
        _ => 0,
    };

    /// <summary>Per-unit stagger step shortened under 0.48s total stagger (1:1 TKCode.Arc).</summary>
    public static double StepFor(int wordCount, double baseStepSeconds = 0.04, double maxTotalStaggerSeconds = 0.48)
        => TextRevealEngine.StepFor(wordCount, baseStepSeconds, maxTotalStaggerSeconds);

    /// <summary>Computes per-unit reveal delays (1:1 TKCode.Arc).</summary>
    public static double[] ComputeDelays(
        string text,
        double delaySeconds = 0.0,
        double? baseStepSeconds = null,
        TextRevealUnit unit = TextRevealUnit.Word,
        bool capTotalStagger = true)
        => TextRevealEngine.ComputeDelays(text, delaySeconds, baseStepSeconds, unit, capTotalStagger);

    /// <summary>Splits text into forced lines of tokens using CJK-aware tokenization (1:1 TKCode.Arc).</summary>
    public static List<string[]> SplitWords(string text) => TextRevealEngine.Split(text);

    /// <summary>Tokenizes text into <c>(Text, IsGlued)</c> runs with CJK punctuation rules (1:1 TKCode.Arc).</summary>
    internal static List<(string Text, bool IsGlued)[]> TokenizeWords(string text) => TextRevealEngine.Tokenize(text);

    /// <summary>Counts greedy-wrapped lines for a width list (1:1 TKCode.Arc).</summary>
    internal static int CountLines(IReadOnlyList<double> widths, double space, double width, IReadOnlyList<bool>? glued = null)
        => TextRevealEngine.CountLines(widths, space, width, glued);

    /// <summary>Finds balanced wrap width preserving greedy line count (1:1 TKCode.Arc).</summary>
    internal static double BalanceWidths(IReadOnlyList<double> widths, double space, double maxWidth, IReadOnlyList<bool>? glued = null)
        => TextRevealEngine.BalanceWidths(widths, space, maxWidth, glued);

    /// <summary>Evaluates unit <paramref name="unitIndex"/> animation tracks (rise, opacity, focus) at current clock time.</summary>
    public (double Rise, double Opacity, double Focus) InspectUnit(int unitIndex)
    {
        _engine.EvaluateUnit(unitIndex, out double rise, out double opacity, out double focus);
        return (rise, opacity, focus);
    }

    // ---- Imperative Zero-Rebuild Control API --------------------------------------------------

    /// <summary>Triggers a waiting reveal immediately with zero <see cref="TextReveal"/> DOM rebuilds.</summary>
    public void Trigger()
    {
        _hasImperativeTriggerOverride = true;
        _imperativeTriggered = true;
        StartPlayImperative(EffectiveMotionLevel);
    }

    /// <summary>Replays the entrance animation from frame 0 with zero <see cref="TextReveal"/> DOM rebuilds.</summary>
    public void Replay()
    {
        if (!IsMounted)
        {
            return;
        }
        _hasImperativeTriggerOverride = true;
        _imperativeTriggered = true;
        StartPlayImperative(EffectiveMotionLevel);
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
        bool themeChanged = !ReferenceEquals(_lastTokens, tokens);
        _lastTokens = tokens;

        string text = Text ?? string.Empty;
        if (_initialized && _lastPropIsTriggered != IsTriggered)
        {
            _hasImperativeTriggerOverride = false;
        }
        bool effectiveTriggered = _hasImperativeTriggerOverride ? _imperativeTriggered : IsTriggered;

        bool layoutPropsChanged = !_initialized
            || !string.Equals(_lastPropText, text, StringComparison.Ordinal)
            || _lastPropLevel != Level
            || _lastPropRevealBy != RevealBy
            || Math.Abs(_lastPropMaxWidthInChars - MaxWidthInChars) > 1e-4
            || _lastPropBalanceLines != BalanceLines
            || _lastPropTracking != Tracking
            || _lastPropLeading != Leading;

        bool replayNeeded = !_initialized
            || !string.Equals(_lastPropText, text, StringComparison.Ordinal)
            || _lastPropReplayKey != ReplayKey
            || _lastPropStaggerMs != StaggerMs
            || _lastPropCharStaggerMs != CharStaggerMs
            || _lastPropDelayMs != DelayMs
            || _lastPropDelay != Delay
            || _lastPropRevealBy != RevealBy
            || _lastPropIsTriggered != IsTriggered
            || _lastPropRiseDurationMs != RiseDurationMs
            || _lastPropFadeDurationMs != FadeDurationMs
            || _lastPropFocusDurationMs != FocusDurationMs
            || _lastPropCapTotalStagger != CapTotalStagger
            || _lastMotionLevel != motion;

        bool paintPropsChanged = !_initialized || _lastPropBlurRadius != BlurRadius;

        _lastMotionLevel = motion;
        _lastPropText = text;
        _lastPropReplayKey = ReplayKey;
        _lastPropStaggerMs = StaggerMs;
        _lastPropCharStaggerMs = CharStaggerMs;
        _lastPropDelayMs = DelayMs;
        _lastPropDelay = Delay;
        _lastPropLevel = Level;
        _lastPropRevealBy = RevealBy;
        _lastPropIsTriggered = IsTriggered;
        _lastPropMaxWidthInChars = MaxWidthInChars;
        _lastPropBalanceLines = BalanceLines;
        _lastPropTracking = Tracking;
        _lastPropLeading = Leading;
        _lastPropBlurRadius = BlurRadius;
        _lastPropRiseDurationMs = RiseDurationMs;
        _lastPropFadeDurationMs = FadeDurationMs;
        _lastPropFocusDurationMs = FocusDurationMs;
        _lastPropCapTotalStagger = CapTotalStagger;

        if (replayNeeded)
        {
            _engine.SyncAndPlay(
                text,
                effectiveTriggered,
                motion,
                EffectiveDelaySeconds,
                EffectiveBaseStepSeconds,
                RevealBy,
                CapTotalStagger,
                RiseDurationMs / 1000.0,
                FadeDurationMs / 1000.0,
                FocusDurationMs / 1000.0);
            _initialized = true;
            _paintVersion++;
        }

        if (layoutPropsChanged)
        {
            _layoutVersion++;
            _paintVersion++;
        }
        else if (themeChanged || paintPropsChanged)
        {
            _paintVersion++;
        }

        bool initialSrHidden = !_engine.AllUnitsStarted;
        _srHiddenState ??= new State<bool>(initialSrHidden);

        if (IsMounted && _engine.IsRevealing)
        {
            EnsureLoop();
        }
        else if (!_engine.IsRevealing)
        {
            StopLoop();
        }

        UseEffect(() =>
        {
            if (_engine.IsRevealing)
            {
                EnsureLoop();
            }
            else
            {
                StopLoop();
            }

            bool expectedHidden = !_engine.AllUnitsStarted;
            if (_srHiddenState is not null && _srHiddenState.Peek() != expectedHidden)
            {
                _srHiddenState.Value = expectedHidden;
            }
            return null;
        });

        _measureDelegate ??= MeasureSurface;
        _baselineDelegate ??= ComputeBaseline;
        _paintDelegate ??= PaintSurface;

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            Baseline = _baselineDelegate,
            LayoutVersion = _layoutVersion,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            Class = "block select-none pointer-events-none",
        };
        surface.Attributes["aria-hidden"] = "true";
        surface.Attributes["data-part"] = "reveal-surface";

        var srBridge = new TextRevealAccessibleSpan
        {
            Text = text,
            HiddenState = _srHiddenState,
        };

        var root = new Div
        {
            Ref = _rootRef,
            AriaLabel = AccessibleName,
            Children = [srBridge, surface],
        };

        int headingLevel = HeadingLevel;
        if (headingLevel > 0)
        {
            root.Role = Role.Heading;
            root.Attributes["aria-level"] = headingLevel.ToString(CultureInfo.InvariantCulture);
        }

        root.Attributes["data-level"] = Level switch
        {
            TextLevel.H1 => "h1",
            TextLevel.H2 => "h2",
            TextLevel.H3 => "h3",
            _ => "paragraph",
        };
        root.Attributes["data-reveal-by"] = RevealBy == TextRevealUnit.Character ? "character" : "word";
        root.Attributes["data-revealing"] = _engine.IsRevealing ? "true" : "false";
        root.Attributes["data-waiting"] = _engine.IsWaiting ? "true" : "false";

        string levelClasses = Level switch
        {
            TextLevel.H1 => "text-4xl font-medium tracking-tight",
            TextLevel.H2 => "text-3xl font-medium tracking-tight",
            TextLevel.H3 => "text-2xl font-medium tracking-tight",
            _ => "text-lg font-normal",
        };

        return ArcParts.Style(
            root,
            "arc-text-reveal",
            ArcParts.Cn("relative inline-block text-foreground", levelClasses),
            Class,
            Rest);
    }

    // ---- Helpers ------------------------------------------------------------------------------

    private double EffectiveDelaySeconds =>
        Math.Max(0.0, Delay?.TotalSeconds ?? Math.Max(0, DelayMs) / 1000.0);

    private double EffectiveBaseStepSeconds
    {
        get
        {
            if (RevealBy == TextRevealUnit.Character)
            {
                if (CharStaggerMs.HasValue)
                {
                    return Math.Max(0.004, CharStaggerMs.Value / 1000.0);
                }
                // Default character stagger is 16ms unless the caller customized StaggerMs away from the 40ms word default
                return StaggerMs == 40
                    ? ArcMotionPresets.StaggerChar.TotalSeconds
                    : Math.Max(0.004, StaggerMs / 1000.0);
            }
            return Math.Max(0.005, StaggerMs / 1000.0);
        }
    }

    private void StartPlayImperative(ArcMotionLevel motion)
    {
        bool effectiveTriggered = _hasImperativeTriggerOverride ? _imperativeTriggered : IsTriggered;
        _engine.SyncAndPlay(
            Text ?? string.Empty,
            effectiveTriggered,
            motion,
            EffectiveDelaySeconds,
            EffectiveBaseStepSeconds,
            RevealBy,
            CapTotalStagger,
            RiseDurationMs / 1000.0,
            FadeDurationMs / 1000.0,
            FocusDurationMs / 1000.0);

        SyncRootDataAttributes();
        SyncSrHiddenState();
        InvalidateSurfacePaint();

        if (_engine.IsRevealing)
        {
            EnsureLoop();
        }
        else
        {
            StopLoop();
        }
    }

    private void SyncRootDataAttributes()
    {
        if (_rootRef.Current is { } rootEl)
        {
            rootEl.SetAttributeOverride("data-revealing", _engine.IsRevealing ? "true" : "false");
            rootEl.SetAttributeOverride("data-waiting", _engine.IsWaiting ? "true" : "false");
        }
    }

    private void SyncSrHiddenState()
    {
        if (_srHiddenState is null)
        {
            return;
        }
        bool hidden = !_engine.AllUnitsStarted;
        if (_srHiddenState.Peek() != hidden)
        {
            _srHiddenState.Value = hidden;
        }
    }

    // ---- Retained DrawingSurface Callbacks (ZERO DOM rebuilds!) -------------------------------

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        MeasureCount++;
        var tokens = ArcThemeManager.PeekTokens();
        return _renderer.Measure(
            ctx.TextEngine,
            ctx.Style,
            tokens,
            Text ?? string.Empty,
            Level,
            MaxWidthInChars,
            Tracking,
            Leading,
            BalanceLines,
            RevealBy,
            ctx.AvailableWidth);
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
            Text ?? string.Empty,
            Level,
            MaxWidthInChars,
            Tracking,
            Leading,
            BlurRadius,
            BalanceLines,
            RevealBy);
    }

    private void InvalidateSurfacePaint()
    {
        _paintVersion++;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    // ---- UIClock Animation Loop (Stops Immediately on Settle / Off / Waiting / Unmount!) ------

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

        if (EffectiveMotionLevel == ArcMotionLevel.Off)
        {
            _engine.SettleImmediately();
            SyncRootDataAttributes();
            SyncSrHiddenState();
            InvalidateSurfacePaint();
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 1.0 / 60.0;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0001) dt = 1.0 / 60.0;
        else if (dt > TextRevealEngine.MaxFrameDt) dt = TextRevealEngine.MaxFrameDt;

        bool stillRevealing = _engine.Step(dt);

        SyncSrHiddenState();
        InvalidateSurfacePaint();

        if (stillRevealing && Root?.Clock is { } nextClock)
        {
            _loopTimer = nextClock.ScheduleFrame(_frameTick ??= OnTick);
        }
        else
        {
            SyncRootDataAttributes();
        }
    }

    /// <summary>
    /// Isolated 1-node <c>sr-only</c> accessible text bridge: keeps DOM <c>TextContent</c> and initial
    /// <c>opacity-0</c> state in sync without ever invalidating or rebuilding the parent <see cref="TextReveal"/>.
    /// </summary>
    private sealed partial class TextRevealAccessibleSpan : Component
    {
        public string Text { get; set; } = "";
        public State<bool>? HiddenState { get; set; }

        protected override Node Build()
        {
            bool hidden = HiddenState?.Value ?? false;
            var span = new Span(Text ?? string.Empty)
            {
                Class = hidden ? "sr-only opacity-0" : "sr-only",
            };
            span.Attributes["data-part"] = "text";
            return span;
        }
    }
}
