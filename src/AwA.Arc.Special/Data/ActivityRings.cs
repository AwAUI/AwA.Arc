using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>
/// One daily goal ring displayed inside <see cref="ActivityRings"/>: what has been done (<see cref="Value"/>)
/// against what was planned (<see cref="Goal"/>). The ring is full at the goal and keeps going round past it.
/// </summary>
public sealed record ActivityRing(
    string Label,
    double Value,
    double Goal = 100.0,
    string? Unit = null,
    Color? Color = null)
{
    /// <summary>
    /// Optional sweep-gradient endpoint color for the leading edge of the arc.
    /// When null, a luminous OKLCH highlight is derived automatically from <see cref="Color"/> or the theme series color.
    /// </summary>
    public Color? EndColor { get; init; }

    /// <summary>
    /// Normalized progress (<c>Value / Goal</c>), clamped to <c>[0, ActivityRings.MaxProgress]</c>.
    /// Zero for a goal of zero or less or negative/NaN values.
    /// </summary>
    public double Progress => ActivityRings.ProgressOf(Value, Goal);
}

/// <summary>
/// Concentric progress rings for daily goals, outer ring first. Each ring fills clockwise from 12 o'clock on a spring
/// with 90 ms stagger on first view, renders with luminous OKLCH sweep gradients and start-cap directional arrow glyphs,
/// and continues wrapping past 100% up to 4 laps with a crisp curved drop shadow under its leading cap.
/// Hovering or focusing a ring or legend row lifts that ring's luminosity, softly dims siblings, and reveals a live
/// centered metric readout — animated entirely via <see cref="DrawingSurface"/> + <c>InvalidatePaint()</c> with zero
/// per-frame DOM rebuilds.
/// </summary>
public sealed partial class ActivityRings : Component
{
    /// <summary>The largest progress a ring draws: four full laps.</summary>
    public const double MaxProgress = ActivityRingsModel.MaxProgress;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly ActivityRing[] s_defaultRings =
    [
        new("Move", 380, 520, "kcal"),
        new("Exercise", 22, 30, "min"),
        new("Stand", 9, 12, "hr"),
    ];

    private readonly ActivityRingsModel _model = new();
    private readonly ActivityRingsPainter _painter = new();
    private readonly Ref<Element> _surfaceRef = new();
    private readonly List<Ref<Element>> _miniRingRefs = [];
    private readonly List<Action<DrawingSurfacePaintContext>> _miniRingDrawDelegates = [];
    private readonly List<ActivityRing> _pendingGoalReached = [];
    private readonly State<int> _activeIndexState = new(-1);

    private Action<DrawingSurfacePaintContext>? _mainDrawDelegate;
    private Action? _tickDelegate;
    private IDisposable? _timer;
    private TimeSpan _lastTickTime;
    private bool _hasTickTime;
    private bool _hasLastReplayToken;
    private int _lastReplayToken;
    private int _syncVersion;
    private int _paintVersion;
    private string? _announcement;

    // Cached static render params for PaintVersion change detection
    private ArcDesignTokens? _lastTokens;
    private float _lastDiameter = float.NaN;
    private float _lastThickness = float.NaN;
    private float _lastGap = float.NaN;
    private bool _lastShowStartArrows = true;
    private int _lastRingCount = -1;

    /// <summary>Concentric rings ordered outer-to-inner; defaults to Move, Exercise, and Stand.</summary>
    public IReadOnlyList<ActivityRing>? Rings { get; set; }

    /// <summary>Accessible name of the activity rings group.</summary>
    public string Label { get; set; } = "Activity";

    /// <summary>Whether the legend with each goal's name and rolling value is shown next to the rings.</summary>
    public bool IsLegendVisible { get; set; } = true;

    /// <summary>Outer diameter of the rings in logical pixels (default 168; shrinks to fit tighter containers).</summary>
    public float Diameter { get; set; } = ActivityRingsModel.DefaultDiameter;

    /// <summary>Stroke thickness of each ring in logical pixels (default 15).</summary>
    public float RingThickness { get; set; } = ActivityRingsModel.DefaultRingThickness;

    /// <summary>Radial spacing between adjacent rings in logical pixels (default 3).</summary>
    public float RingGap { get; set; } = ActivityRingsModel.DefaultRingGap;

    /// <summary>Text read after a goal's name when its ring closes, such as "goal reached".</summary>
    public string GoalReachedText { get; set; } = "goal reached";

    /// <summary>Invoked when a ring transitions from below its goal to at or above 100% after first view.</summary>
    public Action<ActivityRing>? OnGoalReached { get; set; }

    /// <summary>Whether to render directional arrow glyphs inside the 12 o'clock start caps when ring thickness >= 10 px.</summary>
    public bool ShowStartArrows { get; set; } = true;

    /// <summary>Spring visual fill duration (default 900 ms, matching official <c>ActivityRingsToken.FillDuration</c>).</summary>
    public TimeSpan FillDuration { get; set; } = TimeSpan.FromMilliseconds(900);

    /// <summary>Spring bounce factor in <c>[0, 0.9]</c> (default 0.18, matching official <c>ActivityRingsToken.FillBounce</c>).</summary>
    public double FillBounce { get; set; } = ActivityRingsModel.DefaultFillBounce;

    /// <summary>Stagger delay between rings on first view or <see cref="Replay"/> (default 90 ms).</summary>
    public TimeSpan RingStagger { get; set; } = TimeSpan.FromMilliseconds(90);

    /// <summary>Spacing between the rings canvas and legend in logical pixels (default 24).</summary>
    public float LegendSpacing { get; set; } = ActivityRingsModel.DefaultLegendSpacing;

    /// <summary>Incrementing this token declaratively invokes <see cref="Replay"/> without needing an imperative ref.</summary>
    public int ReplayToken { get; set; }

    /// <summary>Invoked whenever the hovered/focused ring index changes (<c>null</c> when cleared).</summary>
    public Action<int?>? OnHoveredIndexChanged { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    /// <summary>Index of the currently hovered ring (<c>null</c> when none).</summary>
    public int? HoveredIndex => _model.HoveredIndex >= 0 ? _model.HoveredIndex : null;

    /// <summary>Index of the currently keyboard-focused ring (<c>null</c> when none).</summary>
    public int? FocusedIndex => _model.FocusedIndex >= 0 ? _model.FocusedIndex : null;

    /// <summary>Latest polite live announcement when a ring closes its goal (e.g., <c>"Move goal reached"</c>).</summary>
    public string? Announcement => _announcement;

    /// <summary>
    /// Normalized progress of a value against a goal: <c>value / goal</c> clamped to <c>[0, MaxProgress]</c>;
    /// returns <c>0</c> for non-positive goals, negative values, or <see cref="double.NaN"/>.
    /// </summary>
    public static double ProgressOf(double value, double goal) => ActivityRingsModel.ProgressOf(value, goal);

    /// <summary>
    /// Part of the current lap covered by <paramref name="progress"/>:
    /// <c>0.4 -&gt; 0.4</c>, <c>1.3 -&gt; 0.3</c>, <c>1.0 -&gt; 1.0</c>, <c>2.0 -&gt; 1.0</c>, <c>0 -&gt; 0</c>.
    /// </summary>
    public static double Fraction(double progress) => ActivityRingsModel.Fraction(progress);

    /// <summary>The progress each ring draws right now, outer ring first (trails the target while a spring runs).</summary>
    public IReadOnlyList<double> GetShownProgress() => _model.GetShownProgress();

    /// <summary>One sentence per ring for assistive technology: <c>"Move: 380 of 520 kcal, 73 percent."</c></summary>
    public string Describe() => _model.Describe();

    /// <summary>Empties the rings and fills them again one after another (90 ms apart) at Full motion, or snaps at Reduced/Off.</summary>
    public void Replay()
    {
        bool isFull = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        bool needsAnim = _model.Replay(isFull, RingStagger);
        InvalidateAllSurfaces();
        if (needsAnim && isFull)
        {
            StartLoop();
        }
        else
        {
            StopLoop();
        }
    }

    protected override void OnUnmount()
    {
        StopLoop();
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var motionLevel = ArcThemeManager.MotionLevel;
        bool isFullMotion = motionLevel == ArcMotionLevel.Full;
        var baseRings = Rings is { Count: > 0 } custom ? custom : s_defaultRings;

        _pendingGoalReached.Clear();
        bool needsAnim = _model.Sync(
            baseRings,
            isFullMotion,
            RingStagger,
            ring =>
            {
                _announcement = $"{ring.Label} {GoalReachedText}";
                _pendingGoalReached.Add(ring);
            },
            isMountReveal: true,
            out bool modelChanged);

        if (_hasLastReplayToken && ReplayToken != _lastReplayToken)
        {
            _lastReplayToken = ReplayToken;
            modelChanged = true;
            if (_model.Replay(isFullMotion, RingStagger))
            {
                needsAnim = true;
            }
        }
        else
        {
            _lastReplayToken = ReplayToken;
            _hasLastReplayToken = true;
        }

        if (modelChanged)
        {
            _syncVersion++;
        }

        if (!isFullMotion)
        {
            _model.SnapAll();
            needsAnim = false;
        }

        float size = Math.Clamp(Diameter, 20f, 512f);
        float thickness = Math.Clamp(RingThickness, 1.5f, 48f);
        float gap = Math.Clamp(RingGap, 0f, 24f);
        float legendSpacing = Math.Clamp(LegendSpacing, 4f, 64f);

        // Bump PaintVersion only when static layout/theme/data inputs change (never on animation ticks!)
        if (modelChanged
            || !ReferenceEquals(_lastTokens, tokens)
            || !_lastDiameter.Equals(size)
            || !_lastThickness.Equals(thickness)
            || !_lastGap.Equals(gap)
            || _lastShowStartArrows != ShowStartArrows
            || _lastRingCount != baseRings.Count)
        {
            _lastTokens = tokens;
            _lastDiameter = size;
            _lastThickness = thickness;
            _lastGap = gap;
            _lastShowStartArrows = ShowStartArrows;
            _lastRingCount = baseRings.Count;
            _paintVersion++;
        }

        // Schedule/stop animation loop & dispatch pending GoalReached events after commit
        bool shouldAnimate = needsAnim && isFullMotion;
        ActivityRing[]? reachedSnapshot = _pendingGoalReached.Count > 0 ? _pendingGoalReached.ToArray() : null;
        int syncVer = _syncVersion;

        UseEffect(() =>
        {
            if (shouldAnimate || _model.NeedsStep())
            {
                StartLoop();
            }
            else
            {
                StopLoop();
                InvalidateAllSurfaces();
            }

            if (reachedSnapshot is not null && OnGoalReached is { } handler)
            {
                for (int i = 0; i < reachedSnapshot.Length; i++)
                {
                    handler(reachedSnapshot[i]);
                }
            }
            return null;
        }, syncVer, motionLevel);

        // Discrete active ring state (only updates when hover/focus ring index changes, never per frame)
        int activeIdx = _activeIndexState.Value;

        _mainDrawDelegate ??= PaintMainSurface;
        var surface = new DrawingSurface(_mainDrawDelegate)
        {
            Ref = _surfaceRef,
            Width = size,
            Height = size,
            PaintVersion = _paintVersion,
            ClipToBounds = false,
            AriaLabel = Label,
            Class = "block shrink-0 select-none",
            Style = FormattableString.Invariant($"width:{size:0.##}px;height:{size:0.##}px;"),
            OnPointerMove = e => OnCanvasPointerMove(e, thickness, gap),
            OnPointerLeave = _ => UpdateHoverIndex(-1),
        };
        surface.Attributes["data-slot"] = "arc-activity-rings-canvas";

        var children = new NodeList(3) { surface };

        if (IsLegendVisible)
        {
            EnsureMiniRingPools(baseRings.Count);
            var legendRows = new NodeList(baseRings.Count);

            for (int i = 0; i < baseRings.Count; i++)
            {
                int idx = i;
                var ring = baseRings[i];
                bool isRowActive = activeIdx == i;
                bool isRowDimmed = activeIdx >= 0 && activeIdx != i;

                double roundedVal = Math.Round(Math.Max(0.0, ring.Value));
                string formattedVal = roundedVal.ToString("#,0", CultureInfo.InvariantCulture);
                string unit = string.IsNullOrEmpty(ring.Unit) ? string.Empty : " " + ring.Unit;
                string goalText = string.Create(CultureInfo.InvariantCulture, $"/ {Math.Max(0.0, ring.Goal):#,0.##}{unit}");

                var miniRing = new DrawingSurface(_miniRingDrawDelegates[i])
                {
                    Ref = _miniRingRefs[i],
                    Width = ActivityRingsModel.DefaultLegendRingSize,
                    Height = ActivityRingsModel.DefaultLegendRingSize,
                    PaintVersion = _paintVersion,
                    ClipToBounds = false,
                    Class = "block shrink-0 pointer-events-none",
                    Style = "width:16px;height:16px;",
                };
                miniRing.Attributes["data-slot"] = "arc-activity-rings-mark";

                Node valueNode = isFullMotion
                    ? new ArcRollingDigits
                    {
                        Text = formattedVal,
                        Class = "text-sm font-semibold text-foreground tabular-nums",
                    }
                    : new UIText(formattedVal)
                    {
                        Class = "text-sm font-semibold text-foreground tabular-nums",
                    };

                var labelNode = new UIText(ring.Label)
                {
                    Class = ArcSpecialParts.Cn(
                        "min-w-0 flex-1 truncate text-sm transition-colors",
                        isRowActive ? "font-medium text-foreground" : "text-secondary"),
                };
                labelNode.Attributes["data-slot"] = "arc-activity-rings-label";

                var goalNode = new UIText(goalText)
                {
                    Class = "text-sm text-muted tabular-nums whitespace-nowrap",
                };
                goalNode.Attributes["data-slot"] = "arc-activity-rings-goal";

                var numbers = new Div
                {
                    Class = "flex shrink-0 items-baseline gap-1",
                    Children = [valueNode, goalNode],
                };

                var row = new Div
                {
                    Key = ring.Label + "-" + i.ToString(CultureInfo.InvariantCulture),
                    TabIndex = 0,
                    Class = ArcSpecialParts.Cn(
                        "flex items-center gap-2.5 rounded-lg px-2 py-1 -mx-2 transition-colors outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-default",
                        isRowActive ? "bg-surface-muted/75" : "hover:bg-surface-muted/50"),
                    Style = isRowDimmed ? "opacity:0.55;" : null,
                    OnPointerEnter = _ => UpdateHoverIndex(idx),
                    OnPointerLeave = _ => UpdateHoverIndex(-1),
                    OnFocus = _ => UpdateFocusIndex(idx),
                    OnBlur = _ => UpdateFocusIndex(-1),
                    Children = [miniRing, labelNode, numbers],
                };
                row.Attributes["data-slot"] = "arc-activity-rings-row";
                if (isRowActive)
                {
                    row.Attributes["data-active"] = "true";
                }
                legendRows.Add(row);
            }

            var legend = new Div
            {
                Class = "flex min-w-[176px] flex-1 flex-col justify-center",
                Style = FormattableString.Invariant($"gap:{ActivityRingsModel.DefaultLegendRowSpacing:0}px;"),
                Children = legendRows,
            };
            legend.Attributes["data-slot"] = "arc-activity-rings-legend";
            children.Add(legend);
        }

        // Polite live announcer for goal completions (matches official PART_Live / ExplainerAnnouncer)
        var liveRegion = new Span
        {
            Class = "sr-only",
            Children = string.IsNullOrEmpty(_announcement) ? [] : [new UIText(_announcement)],
        };
        liveRegion.Attributes["data-slot"] = "arc-activity-rings-live";
        liveRegion.Attributes["aria-live"] = "polite";
        liveRegion.Attributes["role"] = "status";
        children.Add(liveRegion);

        var root = new Div
        {
            Role = Role.Image,
            AriaLabel = Label,
            Style = IsLegendVisible ? FormattableString.Invariant($"gap:{legendSpacing:0.##}px;") : null,
            Children = children,
        };
        root.Attributes["aria-description"] = Describe();

        return ArcSpecialParts.Style(
            root,
            "arc-activity-rings",
            IsLegendVisible
                ? "inline-flex flex-wrap items-center justify-center text-foreground"
                : "inline-flex items-center justify-center text-foreground",
            Class,
            Rest);
    }

    private void OnCanvasPointerMove(PointerEvent e, float thickness, float gap)
    {
        if (_surfaceRef.Current is not { } el)
        {
            return;
        }
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 1f)
        {
            rect = el.GetBoundingClientRect();
        }
        if (!rect.IsFinite || rect.Width <= 1f)
        {
            return;
        }
        var local = new Point(e.Position.X - rect.Left, e.Position.Y - rect.Top);
        var localBounds = new Rect(0f, 0f, rect.Width, rect.Height);
        int hit = ActivityRingsModel.HitTestRing(local, localBounds, thickness, gap, _model.Tracks.Count);
        UpdateHoverIndex(hit);
    }

    private void UpdateHoverIndex(int index)
    {
        bool isFull = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        if (!_model.SetHoveredIndex(index, isFull))
        {
            return;
        }

        int nextActive = _model.ActiveIndex;
        if (_activeIndexState.Peek() != nextActive)
        {
            _activeIndexState.Value = nextActive;
        }
        OnHoveredIndexChanged?.Invoke(nextActive >= 0 ? nextActive : null);
        InvalidateAllSurfaces();
        if (isFull && _model.NeedsStep())
        {
            StartLoop();
        }
    }

    private void UpdateFocusIndex(int index)
    {
        bool isFull = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        if (!_model.SetFocusedIndex(index, isFull))
        {
            return;
        }

        int nextActive = _model.ActiveIndex;
        if (_activeIndexState.Peek() != nextActive)
        {
            _activeIndexState.Value = nextActive;
        }
        OnHoveredIndexChanged?.Invoke(nextActive >= 0 ? nextActive : null);
        InvalidateAllSurfaces();
        if (isFull && _model.NeedsStep())
        {
            StartLoop();
        }
    }

    private void EnsureMiniRingPools(int count)
    {
        while (_miniRingRefs.Count < count)
        {
            int captured = _miniRingRefs.Count;
            _miniRingRefs.Add(new Ref<Element>());
            _miniRingDrawDelegates.Add(ctx => PaintMiniRingSurface(ctx, captured));
        }
    }

    private void PaintMainSurface(DrawingSurfacePaintContext ctx)
    {
        var box = ctx.ContentBox;
        if (box.Width <= 1f || box.Height <= 1f)
        {
            return;
        }
        var tokens = ArcThemeManager.PeekTokens();
        float thickness = Math.Clamp(RingThickness, 1.5f, 48f);
        float gap = Math.Clamp(RingGap, 0f, 24f);
        _painter.PaintRings(
            ctx.DrawingContext,
            ctx.TextEngine,
            box,
            _model,
            thickness,
            gap,
            ShowStartArrows,
            tokens);
    }

    private void PaintMiniRingSurface(DrawingSurfacePaintContext ctx, int index)
    {
        var tracks = _model.Tracks;
        if (index < 0 || index >= tracks.Count)
        {
            return;
        }
        var track = tracks[index];
        var tokens = ArcThemeManager.PeekTokens();
        Color baseColor = ArcSpecialParts.SeriesColor(tokens, index, track.ExplicitColor);
        ActivityRingsPainter.PaintLegendMiniRing(
            ctx.DrawingContext,
            ctx.ContentBox,
            baseColor,
            track.ExplicitEndColor,
            track.LegendShown,
            ActivityRingsModel.DefaultLegendRingThickness,
            tokens.IsDark,
            _model.ActiveIndex == index);
    }

    private void StartLoop()
    {
        if (_timer is not null || Root?.Clock is not { } clock)
        {
            return;
        }
        _lastTickTime = clock.Now;
        _hasTickTime = true;
        _tickDelegate ??= OnTick;
        _timer = clock.Schedule(s_frameInterval, _tickDelegate);
    }

    private void StopLoop()
    {
        _timer?.Dispose();
        _timer = null;
        _hasTickTime = false;
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted)
        {
            return;
        }

        var clock = Root?.Clock;
        double dt = s_frameInterval.TotalSeconds;
        if (clock is not null && _hasTickTime)
        {
            dt = Math.Clamp((clock.Now - _lastTickTime).TotalSeconds, 0.001, 0.05);
            _lastTickTime = clock.Now;
        }

        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _model.SnapAll();
            InvalidateAllSurfaces();
            return;
        }

        var fillSpec = ActivityRingsModel.CreateFillSpring(FillDuration, FillBounce);
        bool moving = _model.Step(dt, in fillSpec);
        InvalidateAllSurfaces();

        if (moving && clock is not null)
        {
            _tickDelegate ??= OnTick;
            _timer = clock.Schedule(s_frameInterval, _tickDelegate);
        }
    }

    private void InvalidateAllSurfaces()
    {
        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        int count = Math.Min(_miniRingRefs.Count, _model.Tracks.Count);
        for (int i = 0; i < count; i++)
        {
            (_miniRingRefs[i].Current as DrawingSurfaceElement)?.InvalidatePaint();
        }
    }
}
