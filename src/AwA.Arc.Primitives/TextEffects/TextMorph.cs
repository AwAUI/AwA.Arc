using System;
using System.Collections.Generic;
using AwA.Arc.Motion;
using AwA.Arc.Primitives;
using AwAUI;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>
/// Kinetic text morphing component ported 1:1 from official <c>TKCode.Arc/TextEffects/TextMorph</c> (Arc P4):
/// shared letters or words smoothly glide on <see cref="ArcSpring.Morph"/> to their new X/Y positions while
/// removed tokens blur, shrink, and lift away and newly inserted tokens stagger-rise and sharpen in with smooth
/// spring-interpolated container width and height.
/// <para>
/// Rendered on a retained <see cref="DrawingSurface"/> with cached per-token <see cref="AwAUI.Text.TextLayout"/>s
/// and quantized blur filters, paired with visually hidden accessible text so <c>TextContent</c> stays in exact sync
/// while animation frames execute <b>zero</b> DOM rebuilds.
/// </para>
/// </summary>
public sealed partial class TextMorph : Component
{
    private TextMorphEngine _engine => field ??= new();
    private TextMorphRenderer _renderer => field ??= new();
    private Ref<Element> _rootRef => field ??= new();
    private Ref<Element> _surfaceRef => field ??= new();
    private List<Ref<Element>> _insertSpanRefs => field ??= new();

    private IDisposable? _loopTimer;
    private Action? _frameTick;
    private TimeSpan _lastTickTime;
    private bool _hasLastTickTime;

    private Func<DrawingSurfaceMeasureContext, Size>? _measureDelegate;
    private Func<Size, float>? _baselineDelegate;
    private Action<DrawingSurfacePaintContext>? _paintDelegate;

    private int _paintVersion;
    private int _layoutVersion;
    private int _morphGeneration;

    // Plain snapshot fields (never State<T> writes during Build!)
    private bool _initialized;
    private ArcMotionLevel _lastMotionLevel = ArcMotionLevel.Full;
    private ArcDesignTokens? _lastTokens;
    private string _lastText = "";
    private TextMorphMatching _lastMatching = TextMorphMatching.Occurrence;
    private bool _lastWrap;
    private double _lastLeading;
    private IReadOnlyList<WordDiffSegment>? _activeSrSegments;

    // ---- Public API (100% backward compatible + full official TKCode.Arc API) -----------------

    /// <summary>Current text value to display and morph toward.</summary>
    public string Text { get; set; } = "";

    /// <summary>Strategy used to pair unchanged glyphs/words across updates (default <see cref="TextMorphMatching.Occurrence"/>).</summary>
    public TextMorphMatching Matching { get; set; } = TextMorphMatching.Occurrence;

    /// <summary>When true, wraps tokens to the available container width and springs both X/Y positions and container height.</summary>
    public bool Wrap { get; set; }

    /// <summary>Spring preset driving glyph/word gliding and container size interpolation (default <see cref="ArcSpring.Morph"/>).</summary>
    public ArcSpring Spring { get; set; } = ArcSpring.Morph;

    /// <summary>Peak blur radius in px for entering and exiting tokens (default <c>4.0</c>; set <c>0</c> for crisp opacity/scale only).</summary>
    public double BlurRadius { get; set; } = TextMorphEngine.DefaultBlurRadius;

    /// <summary>How far an entering token rises in <c>em</c> (default <c>0.14</c> from <c>TextMorphToken.EnterRiseEm</c>).</summary>
    public double EnterRiseEm { get; set; } = TextMorphEngine.DefaultEnterRiseEm;

    /// <summary>How far a leaving token lifts in <c>em</c> (default <c>0.10</c> from <c>TextMorphToken.ExitLiftEm</c>).</summary>
    public double ExitLiftEm { get; set; } = TextMorphEngine.DefaultExitLiftEm;

    /// <summary>Optional line-height multiplier (0 uses inherited font metrics).</summary>
    public double Leading { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root element.</summary>
    public string? Class { get; set; }

    /// <summary>Additional attributes forwarded to the root element.</summary>
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    // ---- Diagnostic & Programmatic Control Surface (ZERO DOM rebuilds!) -----------------------

    /// <summary>Number of times <see cref="Build"/> executed (stays strictly constant across all animation frames).</summary>
    public int BuildCount { get; private set; }

    /// <summary>Number of times the retained <see cref="DrawingSurface"/> painted.</summary>
    public int PaintCount { get; private set; }

    /// <summary>Number of times the retained <see cref="DrawingSurface"/> measured its intrinsic size.</summary>
    public int MeasureCount { get; private set; }

    /// <summary>True while any glyph glide, enter/exit transition, or width/height spring is still running.</summary>
    public bool IsAnimating => _loopTimer is not null || _engine.IsMoving;

    /// <summary>Current target text string.</summary>
    public string DisplayText => _engine.Text;

    /// <summary>Number of live (non-leaving) glyphs/words currently laid out.</summary>
    public int ActiveGlyphCount => _engine.ActiveGlyphCount;

    /// <summary>Number of leaving glyphs/words currently fading/blurring out.</summary>
    public int LeavingGlyphCount => _engine.LeavingGlyphCount;

    /// <summary>Current spring-interpolated container width in logical pixels.</summary>
    public double CurrentWidth => _engine.CurrentWidth;

    /// <summary>Target settled container width in logical pixels.</summary>
    public double TargetWidth => _engine.TargetWidth;

    /// <summary>Current spring-interpolated container height in logical pixels.</summary>
    public double CurrentHeight => _engine.CurrentHeight;

    /// <summary>Target settled container height in logical pixels.</summary>
    public double TargetHeight => _engine.TargetHeight;

    /// <summary>
    /// Programmatically morphs to <paramref name="nextText"/> without triggering a component <see cref="Build"/>.
    /// Useful for high-frequency live status tickers.
    /// </summary>
    public void SetText(string nextText)
    {
        nextText ??= "";
        var motion = EffectiveMotionLevel;
        _engine.Configure(Matching, Spring);
        bool animate = motion == ArcMotionLevel.Full;
        bool changed = _engine.SyncText(nextText, animate, out _);
        _lastText = nextText;

        _rootRef.Current?.SetAttributeOverride("aria-label", nextText);
        _rootRef.Current?.SetAttributeOverride("data-morphing", _engine.IsDiffActive ? "true" : "false");

        if (changed)
        {
            InvalidateSurfaceLayout();
        }
        else
        {
            InvalidateSurfacePaint();
        }

        if (_engine.IsMoving || _engine.NeedsRelayout)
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

        string current = Text ?? "";
        var matching = Matching;
        bool wrap = Wrap;
        double leading = Leading;

        _engine.Configure(matching, Spring);

        bool textChanged = !_initialized || !string.Equals(_lastText, current, StringComparison.Ordinal);
        bool modeChanged = !_initialized
            || _lastMatching != matching
            || _lastWrap != wrap
            || Math.Abs(_lastLeading - leading) > 1e-5;

        string previous = _lastText;
        _lastText = current;
        _lastMatching = matching;
        _lastWrap = wrap;
        _lastLeading = leading;

        if (!_initialized)
        {
            _initialized = true;
            _engine.SyncText(current, animate: false, out _);
            _activeSrSegments = null;
            _layoutVersion++;
            _paintVersion++;
        }
        else if (motionChanged && motion != ArcMotionLevel.Full)
        {
            StopLoop();
            if (textChanged || modeChanged)
            {
                _engine.SyncText(current, animate: false, out _);
            }
            _engine.SettleAll(out _, out _);
            _activeSrSegments = null;
            _layoutVersion++;
            _paintVersion++;
        }
        else if (textChanged || modeChanged)
        {
            bool animate = textChanged && motion == ArcMotionLevel.Full;
            _engine.SyncText(current, animate, out bool hasDiff);
            if (animate && hasDiff)
            {
                _morphGeneration++;
                _activeSrSegments = ComputeSrDiffSegments(previous, current, matching);
            }
            else
            {
                _activeSrSegments = null;
            }
            _layoutVersion++;
            _paintVersion++;
        }
        else if (themeChanged)
        {
            _paintVersion++;
        }

        if (IsMounted && _engine.IsMoving)
        {
            EnsureLoop();
        }
        else if (!_engine.IsMoving && !_engine.NeedsRelayout)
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

        var srNode = BuildAccessibleNode(current);

        var surface = new DrawingSurface(_paintDelegate)
        {
            Ref = _surfaceRef,
            Measure = _measureDelegate,
            Baseline = _baselineDelegate,
            LayoutVersion = _layoutVersion,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            Class = wrap
                ? "block max-w-full select-none pointer-events-none"
                : "inline-block align-baseline shrink-0 select-none pointer-events-none",
        };
        surface.Attributes["aria-hidden"] = "true";
        surface.Attributes["data-part"] = "morph-surface";

        var root = new Span
        {
            Ref = _rootRef,
            AriaLabel = current,
            Children = [srNode, surface],
        };
        root.Attributes["data-matching"] = matching switch
        {
            TextMorphMatching.PrefixSuffix => "prefix-suffix",
            TextMorphMatching.Word => "word",
            _ => "occurrence",
        };
        root.Attributes["data-morphing"] = _engine.IsDiffActive ? "true" : "false";

        string defaultClasses = wrap
            ? "relative inline-block max-w-full text-current"
            : "relative inline-flex items-baseline whitespace-nowrap text-current";

        return ArcParts.Style(
            root,
            "arc-text-morph",
            defaultClasses,
            Class,
            Rest);
    }

    private Node BuildAccessibleNode(string current)
    {
        _insertSpanRefs.Clear();

        if (_activeSrSegments is not { Count: > 0 } segments || !_engine.IsDiffActive)
        {
            var plain = new UIText(current) { Class = "sr-only" };
            plain.Attributes["data-part"] = "sr-text";
            return plain;
        }

        var parts = new NodeList(segments.Count);
        int insIdx = 0;
        for (int i = 0; i < segments.Count; i++)
        {
            var seg = segments[i];
            if (seg.Kind == WordDiffKind.Delete)
            {
                continue;
            }

            if (seg.Kind == WordDiffKind.Insert)
            {
                var r = new Ref<Element>();
                _insertSpanRefs.Add(r);
                var span = new Span(seg.Text)
                {
                    Key = FormattableString.Invariant($"ins-{_morphGeneration}-{insIdx++}"),
                    Ref = r,
                };
                span.Attributes["data-diff"] = "insert";
                parts.Add(span);
            }
            else
            {
                var span = new Span(seg.Text)
                {
                    Key = FormattableString.Invariant($"eq-{_morphGeneration}-{i}"),
                };
                span.Attributes["data-diff"] = "equal";
                parts.Add(span);
            }
        }

        var container = new Span
        {
            Class = "sr-only",
            Children = parts,
        };
        container.Attributes["data-part"] = "sr-text";
        return container;
    }

    // ---- Retained DrawingSurface Callbacks (ZERO DOM rebuilds!) -------------------------------

    private Size MeasureSurface(DrawingSurfaceMeasureContext ctx)
    {
        MeasureCount++;
        var tokens = ArcThemeManager.PeekTokens();
        var size = _renderer.Measure(ctx.TextEngine, ctx.Style, tokens, _engine, Wrap, Leading, ctx.AvailableWidth);
        if (_engine.IsMoving)
        {
            EnsureLoop();
        }
        return size;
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
            Wrap,
            Leading,
            BlurRadius,
            EnterRiseEm,
            ExitLiftEm);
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

    private void ClearInsertDiffAttributes()
    {
        for (int i = 0; i < _insertSpanRefs.Count; i++)
        {
            _insertSpanRefs[i].Current?.SetAttributeOverride("data-diff", "equal");
        }
        _rootRef.Current?.SetAttributeOverride("data-morphing", "false");
        _activeSrSegments = null;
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
            _engine.SettleAll(out bool settledSize, out bool settledDiff);
            if (settledDiff) ClearInsertDiffAttributes();
            if (settledSize) InvalidateSurfaceLayout();
            else InvalidateSurfacePaint();
            return;
        }

        double dt = _hasLastTickTime ? (clock.Now - _lastTickTime).TotalSeconds : 1.0 / 60.0;
        _lastTickTime = clock.Now;
        _hasLastTickTime = true;
        if (dt <= 0.0001) dt = 1.0 / 60.0;
        else if (dt > TextMorphEngine.MaxFrameDt) dt = TextMorphEngine.MaxFrameDt;

        bool moving = _engine.Step(dt, out bool sizeChanged, out bool diffSettled);

        if (diffSettled)
        {
            ClearInsertDiffAttributes();
        }

        if (sizeChanged)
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

    private static IReadOnlyList<WordDiffSegment>? ComputeSrDiffSegments(
        string previous,
        string current,
        TextMorphMatching matching)
    {
        if (matching == TextMorphMatching.PrefixSuffix)
        {
            return ComputePrefixSuffixSegments(previous, current);
        }

        var diff = WordDiff.Compute(previous, current);
        if (!diff.HasChanges)
        {
            return null;
        }
        return diff.Segments;
    }

    private static IReadOnlyList<WordDiffSegment>? ComputePrefixSuffixSegments(string previous, string current)
    {
        if (current.Length == 0) return null;

        int minLen = Math.Min(previous.Length, current.Length);
        int prefixLen = 0;
        while (prefixLen < minLen && previous[prefixLen] == current[prefixLen])
        {
            prefixLen++;
        }

        int maxSuffix = minLen - prefixLen;
        int suffixLen = 0;
        while (suffixLen < maxSuffix &&
               previous[previous.Length - 1 - suffixLen] == current[current.Length - 1 - suffixLen])
        {
            suffixLen++;
        }

        if (prefixLen < 2) prefixLen = 0;
        if (suffixLen < 2) suffixLen = 0;

        int middleLen = current.Length - prefixLen - suffixLen;
        if (middleLen <= 0) return null;

        var segments = new List<WordDiffSegment>(3);
        if (prefixLen > 0)
        {
            segments.Add(new WordDiffSegment(WordDiffKind.Equal, current.Substring(0, prefixLen)));
        }
        segments.Add(new WordDiffSegment(WordDiffKind.Insert, current.Substring(prefixLen, middleLen)));
        if (suffixLen > 0)
        {
            segments.Add(new WordDiffSegment(WordDiffKind.Equal, current.Substring(current.Length - suffixLen, suffixLen)));
        }
        return segments;
    }
}
