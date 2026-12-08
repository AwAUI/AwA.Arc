using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>One daily goal ring displayed inside <see cref="ActivityRings"/>.</summary>
public sealed record ActivityRing(
    string Label,
    double Value,
    double Goal = 100.0,
    string? Unit = null,
    Color? Color = null)
{
    /// <summary>Normalized progress (<c>Value / Goal</c>), clamped to <c>[0, ActivityRings.MaxProgress]</c>.</summary>
    public double Progress => Goal > 0.0
        ? Math.Clamp(Math.Max(0.0, Value) / Goal, 0.0, ActivityRings.MaxProgress)
        : 0.0;
}

/// <summary>
/// Concentric spring-animated progress rings with multi-lap overlap shading,
/// interactive legend rows, and goal-completion notifications.
/// </summary>
public sealed partial class ActivityRings : Component
{
    /// <summary>Maximum number of laps a ring draws (4 full turns).</summary>
    public const double MaxProgress = 4.0;

    private static readonly TimeSpan s_frameInterval = TimeSpan.FromMilliseconds(24);
    private static readonly SpringSpec s_fillSpring = SpringSpec.FromVisual(0.85, 0.16);
    private static readonly ActivityRing[] s_defaultRings =
    [
        new("Move", 480, 600, "kcal"),
        new("Exercise", 34, 30, "min"),
        new("Stand", 10, 12, "hr"),
    ];

    private readonly Ref<Element> _surfaceRef = new();
    private readonly State<int> _boostVersion = new(0);

    private double[] _animProgress = [];
    private double[] _animVel = [];
    private double[] _localBonus = [];
    private bool[] _wasReached = [];
    private bool _mounted;
    private IDisposable? _timer;

    /// <summary>Concentric rings ordered outer-to-inner; defaults to Move, Exercise, and Stand.</summary>
    public IReadOnlyList<ActivityRing>? Rings { get; set; }

    /// <summary>Accessible name of the activity rings group.</summary>
    public string Label { get; set; } = "Activity";

    /// <summary>Whether the legend beside the rings is visible (default true).</summary>
    public bool IsLegendVisible { get; set; } = true;

    /// <summary>Outer diameter of the ring canvas in logical pixels (default 172).</summary>
    public float Diameter { get; set; } = 172f;

    /// <summary>Stroke thickness of each ring in logical pixels (default 15).</summary>
    public float RingThickness { get; set; } = 15f;

    /// <summary>Radial spacing between adjacent rings in logical pixels (default 4).</summary>
    public float RingGap { get; set; } = 4f;

    /// <summary>Badge text shown when a ring reaches or exceeds its goal.</summary>
    public string GoalReachedText { get; set; } = "Goal reached";

    /// <summary>Invoked when a ring transitions from below its goal to at or above 100%.</summary>
    public Action<ActivityRing>? OnGoalReached { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    protected override Node Build()
    {
        _ = _boostVersion.Value;
        var baseRings = Rings is { Count: > 0 } custom ? custom : s_defaultRings;
        var tokens = ArcThemeManager.Tokens;

        SyncBuffers(baseRings);

        var resolved = new ActivityRing[baseRings.Count];
        bool needsAnim = false;
        for (int i = 0; i < baseRings.Count; i++)
        {
            var r = baseRings[i];
            double val = r.Value + _localBonus[i];
            resolved[i] = r with { Value = val };
            if (Math.Abs(_animProgress[i] - resolved[i].Progress) > 0.002)
            {
                needsAnim = true;
            }
        }

        if (needsAnim && ArcThemeManager.MotionLevel == ArcMotionLevel.Full)
        {
            EnsureTimer(resolved);
        }
        else if (ArcThemeManager.MotionLevel != ArcMotionLevel.Full)
        {
            for (int i = 0; i < resolved.Length; i++)
            {
                _animProgress[i] = resolved[i].Progress;
                _animVel[i] = 0.0;
            }
        }

        float size = Math.Clamp(Diameter, 96f, 320f);
        float thickness = Math.Clamp(RingThickness, 6f, 28f);
        float gap = Math.Clamp(RingGap, 2f, 14f);

        var surface = new DrawingSurface(ctx => PaintRings(ctx.DrawingContext, ctx.ContentBox, resolved, thickness, gap, ArcThemeManager.Tokens))
        {
            Ref = _surfaceRef,
            Width = size,
            Height = size,
            AriaLabel = Label,
            Class = "block shrink-0",
            Style = FormattableString.Invariant($"width:{size:0}px;height:{size:0}px;"),
        };
        surface.Attributes["data-slot"] = "arc-activity-rings-canvas";

        var children = new NodeList { surface };

        if (IsLegendVisible)
        {
            var legendRows = new NodeList();
            for (int i = 0; i < resolved.Length; i++)
            {
                int captured = i;
                var ring = resolved[i];
                Color ringCol = ArcSpecialParts.SeriesColor(tokens, i, ring.Color);
                double pct = ring.Goal > 0.0 ? Math.Round(ring.Value / ring.Goal * 100.0) : 0.0;
                bool done = ring.Progress >= 1.0;

                string valueStr = string.IsNullOrEmpty(ring.Unit)
                    ? FormattableString.Invariant($"{ring.Value:0.#}/{ring.Goal:0.#}")
                    : FormattableString.Invariant($"{ring.Value:0.#}/{ring.Goal:0.#} {ring.Unit}");

                var addBtn = new UIButton
                {
                    AriaLabel = FormattableString.Invariant($"Increment {ring.Label}"),
                    Class = "inline-flex size-6 shrink-0 items-center justify-center rounded-pill border border-border bg-surface text-secondary hover:bg-surface-muted hover:text-foreground transition-colors cursor-pointer",
                    OnClick = _ => IncrementRing(captured, baseRings),
                    Children = [ArcSpecialParts.Glyph(ArcIcons.Plus, "size-3 pointer-events-none")],
                };
                addBtn.Attributes["type"] = "button";

                var row = new Div
                {
                    Key = ring.Label + "-" + i.ToString(CultureInfo.InvariantCulture),
                    Class = "flex items-center justify-between gap-3 rounded-control px-2 py-1.5 hover:bg-surface-muted/60 transition-colors",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2.5 min-w-0",
                            Children =
                            [
                                new Div
                                {
                                    Class = "size-3 shrink-0 rounded-pill",
                                    Style = FormattableString.Invariant($"background-color:{ArcSpecialParts.CssColor(ringCol)};"),
                                },
                                new Div
                                {
                                    Class = "flex min-w-0 flex-col",
                                    Children =
                                    [
                                        new Div
                                        {
                                            Class = "flex items-center gap-1.5",
                                            Children =
                                            [
                                                new UIText(ring.Label) { Class = "text-xs font-semibold text-foreground" },
                                                new UIText(FormattableString.Invariant($"{pct:0}%"))
                                                {
                                                    Class = ArcSpecialParts.Cn(
                                                        "text-[10px] font-semibold tabular-nums",
                                                        done ? "text-success" : "text-muted"),
                                                },
                                            ],
                                        },
                                        new UIText(valueStr) { Class = "text-xs text-secondary tabular-nums" },
                                    ],
                                },
                            ],
                        },
                        addBtn,
                    ],
                };
                row.Attributes["data-slot"] = "arc-activity-rings-row";
                legendRows.Add(row);
            }

            var legend = new Div
            {
                Class = "flex min-w-[170px] flex-1 flex-col justify-center gap-1",
                Children = legendRows,
            };
            legend.Attributes["data-slot"] = "arc-activity-rings-legend";
            children.Add(legend);
        }

        var root = new Div
        {
            Role = Role.Region,
            AriaLabel = Label,
            Children = children,
        };

        return ArcSpecialParts.Style(
            root,
            "arc-activity-rings",
            "inline-flex flex-wrap items-center gap-5 rounded-surface border border-border bg-surface-raised p-4 text-foreground shadow-raised",
            Class,
            Rest);
    }

    private void SyncBuffers(IReadOnlyList<ActivityRing> rings)
    {
        if (_animProgress.Length == rings.Count) return;
        int n = rings.Count;
        _animProgress = new double[n];
        _animVel = new double[n];
        _localBonus = new double[n];
        _wasReached = new bool[n];
        for (int i = 0; i < n; i++)
        {
            _animProgress[i] = _mounted ? 0.0 : rings[i].Progress * 0.15;
            _wasReached[i] = rings[i].Progress >= 1.0;
        }
        _mounted = true;
    }

    private void IncrementRing(int index, IReadOnlyList<ActivityRing> baseRings)
    {
        if (index < 0 || index >= baseRings.Count) return;
        var r = baseRings[index];
        double step = Math.Max(1.0, Math.Round(r.Goal * 0.12));
        _localBonus[index] += step;
        var updated = r with { Value = r.Value + _localBonus[index] };
        if (!_wasReached[index] && updated.Progress >= 1.0)
        {
            _wasReached[index] = true;
            OnGoalReached?.Invoke(updated);
        }
        _boostVersion.Update(v => v + 1);
    }

    private void EnsureTimer(ActivityRing[] resolved)
    {
        if (_timer is not null || Root?.Clock is null) return;
        _timer = Root.Clock.Schedule(s_frameInterval, () => Step(resolved));
    }

    private void Step(ActivityRing[] resolved)
    {
        _timer = null;
        double dt = s_frameInterval.TotalSeconds;
        bool moving = false;
        int count = Math.Min(_animProgress.Length, resolved.Length);

        for (int i = 0; i < count; i++)
        {
            if (ArcSpecialParts.StepSpring(ref _animProgress[i], ref _animVel[i], resolved[i].Progress, dt, in s_fillSpring))
            {
                moving = true;
            }
        }

        (_surfaceRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (moving) EnsureTimer(resolved);
    }

    private void PaintRings(DrawingContext dc, Rect rect, ActivityRing[] rings, float thickness, float gap, ArcDesignTokens tokens)
    {
        float minSide = MathF.Min(rect.Width, rect.Height);
        if (minSide <= 12f || rings.Length == 0) return;

        float cx = rect.Center.X;
        float cy = rect.Center.Y;
        float maxOuterR = (minSide - thickness) * 0.5f - 4f;
        float stepR = thickness + gap;
        if (maxOuterR - stepR * (rings.Length - 1) < 10f)
        {
            float scale = (maxOuterR - 10f) / MathF.Max(1f, stepR * (rings.Length - 1));
            thickness *= scale;
            gap *= scale;
            stepR = thickness + gap;
        }

        const double startAngle = -Math.PI * 0.5;
        var roundStroke = new Stroke(thickness, StrokeCap.Round, StrokeJoin.Round);

        for (int i = 0; i < rings.Length; i++)
        {
            float radius = maxOuterR - i * stepR;
            if (radius < 6f) break;

            Color col = ArcSpecialParts.SeriesColor(tokens, i, rings[i].Color);
            double progress = i < _animProgress.Length ? Math.Clamp(_animProgress[i], 0.0, MaxProgress) : rings[i].Progress;

            // Background track
            ArcSpecialParts.StrokeCircle(dc, cx, cy, radius, ArcSpecialParts.WithAlpha(col, 0.16f), roundStroke);

            if (progress <= 0.002) continue;

            if (progress <= 1.0)
            {
                var arc = ArcSpecialParts.BuildArcPath(cx, cy, radius, startAngle, progress * Math.PI * 2.0, 56);
                dc.StrokePath(arc, col, roundStroke);
            }
            else
            {
                // Full base ring
                ArcSpecialParts.StrokeCircle(dc, cx, cy, radius, col, roundStroke);

                // Overlap head shadow + overlapping lap arc
                double extra = (progress - Math.Floor(progress)) * Math.PI * 2.0;
                if (extra < 0.05) extra = Math.PI * 2.0;
                double headAngle = startAngle + extra;
                float hx = cx + (float)Math.Cos(headAngle) * radius;
                float hy = cy + (float)Math.Sin(headAngle) * radius;

                // Soft shade just ahead of the overlap tip
                double shadeAngle = headAngle + 0.12;
                float sx = cx + (float)Math.Cos(shadeAngle) * radius;
                float sy = cy + (float)Math.Sin(shadeAngle) * radius;
                ArcSpecialParts.DrawCircle(dc, sx, sy, thickness * 0.54f, Color.FromRgba(0, 0, 0, 72));

                Color brighter = ArcSpecialParts.LerpColor(col, Color.FromRgba(255, 255, 255, 255), 0.14f);
                double tailSweep = Math.Min(extra, Math.PI * 1.45);
                var overlapArc = ArcSpecialParts.BuildArcPath(cx, cy, radius, headAngle - tailSweep, tailSweep, 48);
                dc.StrokePath(overlapArc, brighter, roundStroke);
                ArcSpecialParts.DrawCircle(dc, hx, hy, thickness * 0.48f, brighter);
            }
        }
    }
}
