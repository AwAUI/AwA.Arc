using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Kinetic display title ported 1:1 from official <c>TKCode.Arc/TextEffects/InViewTitle</c> (Arc P18 + P20):
/// opacity leads, blur clears next, and movement settles last so the headline is readable before it finishes arriving.
/// Supports all 5 official reveal variants (<see cref="InViewTitleVariant.Blur"/>, <see cref="InViewTitleVariant.Word"/>,
/// <see cref="InViewTitleVariant.Line"/>, <see cref="InViewTitleVariant.Tracking"/>, <see cref="InViewTitleVariant.Wipe"/>),
/// CJK-aware multi-line word layout with optional line balancing, replay/conceal, Light/Dark contrast, and
/// <see cref="ArcMotionLevel"/> compliance. Rendered on a single retained <see cref="DrawingSurface"/> with cached
/// per-word <see cref="AwAUI.Text.TextLayout"/>s and quantized blur filters so animation frames trigger <b>zero</b> DOM rebuilds.
/// </summary>
public sealed partial class InViewTitle : Component
{
    /// <summary>Visibility trigger threshold matching official TKCode.Arc (<c>amount: 0.45</c>).</summary>
    public const double Threshold = InViewTitleEngine.Threshold;

    private InViewTitleEngine _engine => field ??= new();
    private InViewTitleRenderer _renderer => field ??= new();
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
    private string _lastText = "";
    private InViewTitleVariant _lastVariant = InViewTitleVariant.Blur;
    private IReadOnlyList<string>? _lastLines;
    private int _lastLevel = 2;
    private bool _lastInView = true;
    private int _lastStaggerMs = 60;
    private int _lastReplayKey;
    private double _lastTracking = -0.025;
    private double _lastLeading = 1.1;
    private double _lastBlurRadius = 8.0;
    private double _lastSoftBlurRadius = 4.0;
    private bool _lastBalance;

    // ---- Public API (100% backward compatible + full official TKCode.Arc API) -----------------

    /// <summary>Heading text to animate in (also its accessible name).</summary>
    public string Text { get; set; } = "";

    /// <summary>How the title reveals itself (default <see cref="InViewTitleVariant.Blur"/>, matching TKCode.Arc).</summary>
    public InViewTitleVariant Variant { get; set; } = InViewTitleVariant.Blur;

    /// <summary>Heading typography scale (1 = largest display H1, 2 = H2 default, 3 = H3, 4 = paragraph/compact).</summary>
    public int Level { get; set; } = 2;

    /// <summary>Explicit lines for the <see cref="InViewTitleVariant.Line"/> variant (no reflow); defaults to <see cref="Text"/>.</summary>
    public IReadOnlyList<string>? Lines { get; set; }

    /// <summary>Whether the title is currently in view (default true). Toggle false → true to arm and reveal.</summary>
    public bool InView { get; set; } = true;

    /// <summary>When true, leaving view (<see cref="InView"/> = false) plays the 180ms conceal fade and replays on re-entry.</summary>
    public bool IsReplayEnabled { get; set; }

    /// <summary>Delay in milliseconds between successive word reveals (default 60ms = TKCode.Arc <c>StaggerWord * 1.5</c>, capped to 400ms total).</summary>
    public int StaggerMs { get; set; } = 60;

    /// <summary>Optional key that restarts the reveal sequence whenever changed.</summary>
    public int ReplayKey { get; set; }

    /// <summary>Display letter spacing in <c>em</c> (default <c>-0.025</c> matching Arc <c>TrackingDisplay</c>).</summary>
    public double Tracking { get; set; } = -0.025;

    /// <summary>Line height as a multiple of font size (default <c>1.1</c> from <c>InViewTitleToken.TitleLeading</c>).</summary>
    public double Leading { get; set; } = 1.1;

    /// <summary>Starting blur radius in px for <see cref="InViewTitleVariant.Blur"/> (default <c>8.0</c>, Arc <c>BlurText</c>).</summary>
    public double BlurRadius { get; set; } = 8.0;

    /// <summary>Starting blur radius in px for <see cref="InViewTitleVariant.Tracking"/> (default <c>4.0</c>, Arc <c>BlurSoft</c>).</summary>
    public double SoftBlurRadius { get; set; } = 4.0;

    /// <summary>When true, balances multi-line word wrapping widths (CSS <c>text-wrap: balance</c>).</summary>
    public bool Balance { get; set; }

    /// <summary>Additional Tailwind classes merged onto the heading container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Official TKCode.Arc Static Timing Helpers --------------------------------------------

    /// <summary>Settle duration of the movement track per variant in seconds (Arc <c>reveal(..., settle)</c>).</summary>
    public static double SettleFor(InViewTitleVariant variant) => InViewTitleEngine.SettleFor(variant);

    /// <summary>Stagger of word units in seconds: 60ms capped so total stagger stays within 0.4s.</summary>
    public static double WordStep(int words) => InViewTitleEngine.WordStep(words);

    /// <summary>Delay of unit <paramref name="index"/> in seconds for a variant.</summary>
    public static double DelayFor(InViewTitleVariant variant, int index, int units)
        => InViewTitleEngine.DelayFor(variant, index, units);

    // ---- Diagnostic & Programmatic Control Surface (ZERO DOM rebuilds!) -----------------------

    /// <summary>Number of times <see cref="Build"/> executed (stays strictly constant across all animation frames).</summary>
    public int BuildCount { get; private set; }

    /// <summary>Number of times the retained <see cref="DrawingSurface"/> painted.</summary>
    public int PaintCount { get; private set; }

    /// <summary>Number of times the retained <see cref="DrawingSurface"/> measured its intrinsic size.</summary>
    public int MeasureCount { get; private set; }

    /// <summary>True once the title is revealed or actively revealing; false while armed/hidden.</summary>
    public bool IsRevealed => _engine.IsRevealed;

    /// <summary>True while the <see cref="UIClock"/> animation loop is actively running.</summary>
    public bool IsAnimating => _loopTimer is not null || _engine.IsAnimating;

    /// <summary>Number of word/line/block units currently revealed (monotonically reaches <see cref="UnitCount"/>).</summary>
    public int RevealedCount => _engine.RevealedCount;

    /// <summary>Total number of reveal units (words, explicit lines, or 1 for Wipe).</summary>
    public int UnitCount => _engine.UnitCount;

    /// <summary>Number of wrapped lines in the current layout.</summary>
    public int LineCount => _renderer.LineCount;

    /// <summary>Normalized reveal progress in <c>[0, 1]</c>.</summary>
    public double CurrentProgress => _engine.NormalizedProgress;

    /// <summary>Programmatically triggers the reveal animation without rebuilding the DOM.</summary>
    public void Reveal()
    {
        var motion = EffectiveMotionLevel;
        _engine.Configure(Variant, StaggerMs, Text ?? "", Lines);
        _engine.Reveal(motion);
        SyncRootAttributes(inView: true);
        InvalidateSurfacePaint();
        if (_engine.IsAnimating)
        {
            EnsureLoop();
        }
        else
        {
            StopLoop();
        }
    }

    /// <summary>Programmatically conceals the title (180ms fade under Full motion when <paramref name="animated"/> is true) without rebuilding the DOM.</summary>
    public void Conceal(bool animated = true)
    {
        var motion = EffectiveMotionLevel;
        _engine.Conceal(motion, animated);
        SyncRootAttributes(inView: false);
        InvalidateSurfacePaint();
        if (_engine.IsAnimating)
        {
            EnsureLoop();
        }
        else
        {
            StopLoop();
        }
    }

    /// <summary>Programmatically replays the reveal from <c>t = 0</c> without triggering a DOM rebuild.</summary>
    public void Replay()
    {
        Reveal();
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

        string text = Text ?? "";
        var variant = Variant;
        var lines = Lines;
        int level = Math.Clamp(Level, 1, 4);
        bool inView = InView;
        int staggerMs = Math.Max(16, StaggerMs);
        int replayKey = ReplayKey;

        bool contentChanged = !_initialized
            || !string.Equals(_lastText, text, StringComparison.Ordinal)
            || _lastVariant != variant
            || !LinesEqual(_lastLines, lines);

        bool layoutPropChanged = contentChanged
            || _lastLevel != level
            || Math.Abs(_lastTracking - Tracking) > 1e-5
            || Math.Abs(_lastLeading - Leading) > 1e-5
            || _lastBalance != Balance;

        bool paintPropChanged = layoutPropChanged
            || themeChanged
            || Math.Abs(_lastBlurRadius - BlurRadius) > 1e-5
            || Math.Abs(_lastSoftBlurRadius - SoftBlurRadius) > 1e-5;

        bool replayTriggered = _initialized && replayKey != _lastReplayKey;
        bool inViewChanged = _initialized && inView != _lastInView;
        bool staggerChanged = _initialized && staggerMs != _lastStaggerMs;

        _lastText = text;
        _lastVariant = variant;
        _lastLines = lines;
        _lastLevel = level;
        _lastInView = inView;
        _lastStaggerMs = staggerMs;
        _lastReplayKey = replayKey;
        _lastTracking = Tracking;
        _lastLeading = Leading;
        _lastBlurRadius = BlurRadius;
        _lastSoftBlurRadius = SoftBlurRadius;
        _lastBalance = Balance;

        _engine.Configure(variant, staggerMs, text, lines);

        if (!_initialized)
        {
            _initialized = true;
            if (!inView)
            {
                _engine.ArmHidden();
            }
            else if (motion != ArcMotionLevel.Full)
            {
                _engine.ShowInstantly();
            }
            else
            {
                _engine.Reveal(motion);
            }
            _layoutVersion++;
            _paintVersion++;
        }
        else
        {
            if (layoutPropChanged)
            {
                _renderer.Invalidate();
                _layoutVersion++;
                _paintVersion++;
            }
            else if (paintPropChanged)
            {
                _paintVersion++;
            }

            if (motionChanged && motion != ArcMotionLevel.Full)
            {
                StopLoop();
                if (inView)
                {
                    _engine.ShowInstantly();
                }
                else
                {
                    _engine.ArmHidden();
                }
                _paintVersion++;
            }
            else if (inViewChanged)
            {
                if (inView)
                {
                    _engine.Reveal(motion);
                }
                else
                {
                    _engine.Conceal(motion, animated: IsReplayEnabled);
                }
                _paintVersion++;
            }
            else if (replayTriggered || contentChanged || staggerChanged || (motionChanged && motion == ArcMotionLevel.Full))
            {
                if (inView)
                {
                    _engine.Reveal(motion);
                }
                else
                {
                    _engine.ArmHidden();
                }
                _paintVersion++;
            }
        }

        if (IsMounted && _engine.IsAnimating)
        {
            EnsureLoop();
        }
        else if (!_engine.IsAnimating)
        {
            StopLoop();
        }

        UseEffect(() =>
        {
            SyncRootAttributes(inView);
            if (_engine.IsAnimating)
            {
                EnsureLoop();
            }
            return null;
        });

        _measureDelegate ??= MeasureSurface;
        _baselineDelegate ??= ComputeBaseline;
        _paintDelegate ??= PaintSurface;

        string accessibleText = ResolveAccessibleText(variant, text, lines);

        var srText = new UIText(accessibleText)
        {
            Class = "sr-only",
        };
        srText.Attributes["data-part"] = "sr-text";

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            Baseline = _baselineDelegate,
            LayoutVersion = _layoutVersion,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            Class = "block max-w-full select-none pointer-events-none",
        };
        surface.Attributes["aria-hidden"] = "true";
        surface.Attributes["data-part"] = "title-surface";

        string scaleClass = level switch
        {
            1 => "text-4xl font-semibold tracking-tight leading-[1.1]",
            3 => "text-xl font-semibold tracking-tight leading-[1.1]",
            4 => "text-base font-medium leading-[1.25]",
            _ => "text-3xl font-semibold tracking-tight leading-[1.1]",
        };

        var root = new Div
        {
            Ref = _rootRef,
            Role = Role.Heading,
            AriaLabel = accessibleText,
            Children = [srText, surface],
        };
        root.Attributes["aria-level"] = level.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-in-view"] = inView ? "true" : "false";
        root.Attributes["data-revealed"] = _engine.IsRevealed ? "true" : "false";
        root.Attributes["data-revealed-count"] = _engine.RevealedCount.ToString(CultureInfo.InvariantCulture);
        root.Attributes["data-variant"] = VariantSlug(variant);

        return ArcParts.Style(
            root,
            "arc-in-view-title",
            ArcParts.Cn("relative block max-w-full text-foreground", scaleClass),
            Class,
            Rest);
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
            Variant,
            Text ?? "",
            Lines,
            Level,
            Tracking,
            Leading,
            Balance,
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
            Variant,
            Text ?? "",
            Lines,
            Level,
            Tracking,
            Leading,
            BlurRadius,
            SoftBlurRadius,
            Balance);
    }

    private void InvalidateSurfacePaint()
    {
        _paintVersion++;
        if (_surfaceRef.Current is DrawingSurfaceElement dse)
        {
            dse.InvalidatePaint();
        }
    }

    private void SyncRootAttributes(bool? inView = null)
    {
        if (_rootRef.Current is not { } root)
        {
            return;
        }
        if (inView.HasValue)
        {
            root.SetAttributeOverride("data-in-view", inView.Value ? "true" : "false");
        }
        root.SetAttributeOverride("data-revealed", _engine.IsRevealed ? "true" : "false");
        root.SetAttributeOverride("data-revealed-count", _engine.RevealedCount.ToString(CultureInfo.InvariantCulture));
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
            if (InView)
            {
                _engine.ShowInstantly();
            }
            else
            {
                _engine.ArmHidden();
            }
            SyncRootAttributes();
            InvalidateSurfacePaint();
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 1.0 / 60.0;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0001) dt = 1.0 / 60.0;
        else if (dt > InViewTitleEngine.MaxFrameDt) dt = InViewTitleEngine.MaxFrameDt;

        bool moving = _engine.Step(dt, out bool countChanged, out bool stateChanged);
        if (countChanged || stateChanged)
        {
            SyncRootAttributes();
        }
        InvalidateSurfacePaint();

        if (moving && Root?.Clock is { } nextClock)
        {
            _loopTimer = nextClock.ScheduleFrame(_frameTick ??= OnTick);
        }
    }

    private static string ResolveAccessibleText(InViewTitleVariant variant, string text, IReadOnlyList<string>? lines)
    {
        if (variant == InViewTitleVariant.Line && lines is { Count: > 0 } && string.IsNullOrEmpty(text))
        {
            return string.Join(" ", lines);
        }
        return text;
    }

    private static string VariantSlug(InViewTitleVariant variant) => variant switch
    {
        InViewTitleVariant.Word => "word",
        InViewTitleVariant.Line => "line",
        InViewTitleVariant.Tracking => "tracking",
        InViewTitleVariant.Wipe => "wipe",
        _ => "blur",
    };

    private static bool LinesEqual(IReadOnlyList<string>? a, IReadOnlyList<string>? b)
    {
        if (ReferenceEquals(a, b)) return true;
        if (a is null || b is null || a.Count != b.Count) return false;
        for (int i = 0; i < a.Count; i++)
        {
            if (!string.Equals(a[i], b[i], StringComparison.Ordinal)) return false;
        }
        return true;
    }
}
