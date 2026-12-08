using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.AdvancedCharts;

/// <summary>Segment slice (e.g., Mobile / Desktop) inside an Arc Pro <see cref="FunnelChart"/>.</summary>
public sealed record FunnelSegment(
    string Key,
    string Label,
    Color? Color = null);

/// <summary>Single conversion stage in an Arc Pro <see cref="FunnelChart"/>.</summary>
public sealed record FunnelStage(
    string Id,
    string Label,
    double Value,
    Color? Color = null,
    IReadOnlyDictionary<string, double>? SegmentValues = null);

/// <summary>
/// Arc Pro tapered conversion funnel drawn as a single smooth cubic-eased band with device/segment split morphing,
/// streaming drop-off particles on canvas, step-to-step drop-off badges, gliding focus highlight, and tooltip.
/// </summary>
public sealed partial class FunnelChart : Component
{
    private const int ParticleCount = 42;
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_bandStroke = new(1.25f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_dividerStroke = new(1f);

    private struct FunnelDot
    {
        public float X;        // 0..1 normalized across plot width
        public float Lane;     // -0.82..+0.82 vertical lane inside band
        public float Speed;    // units/sec
        public int ExitStage;  // -1 = converts all the way; >= 1 = drops out entering this stage
        public float DropDir;  // -1 (up) or +1 (down)
        public int SegIndex;   // segment index when in split mode
        public float Radius;
    }

    private readonly State<int> _hoveredIndex = new(-1);
    private readonly State<string> _view = new("total");
    private readonly State<bool> _flowOn = new(true);
    private readonly State<int> _animTick = new(0);
    private readonly Ref<Element> _stageRef = new();

    private IDisposable? _rafTimer;
    private TimeSpan _lastTime;
    private bool _hasLastTime;
    private bool _initialized;

    // Spring-animated band geometry (per stage, per sub-band)
    private double _reveal = 0.0;
    private double _revealVel = 0.0;
    private double _splitGap = 0.0;
    private double _splitGapVel = 0.0;
    private double[] _curTopRatio = Array.Empty<double>();
    private double[] _curTopVel = Array.Empty<double>();
    private double[] _curSplitFrac = Array.Empty<double>(); // fraction of band belonging to segment 0
    private double[] _curSplitVel = Array.Empty<double>();
    private double _focusX = -1.0;
    private double _focusVel = 0.0;

    private FunnelDot[] _dots = Array.Empty<FunnelDot>();
    private uint _rng = 0x5A17_C0DE;

    public string? Title { get; set; }
    public string? Description { get; set; }
    public string? Unit { get; set; }
    public IReadOnlyList<FunnelStage> Stages { get; set; } = Array.Empty<FunnelStage>();
    public IReadOnlyList<FunnelSegment>? Segments { get; set; }
    public string DefaultView { get; set; } = "total";
    public bool Flow { get; set; } = true;
    public bool ShowControls { get; set; } = true;
    public float Height { get; set; } = 196f;
    public Action<FunnelStage>? OnStageClick { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopLoop();
        _dots = Array.Empty<FunnelDot>();
    }

    private void StopLoop()
    {
        _rafTimer?.Dispose();
        _rafTimer = null;
        _hasLastTime = false;
    }

    private float NextRand()
    {
        uint x = _rng;
        x ^= x << 13;
        x ^= x >> 17;
        x ^= x << 5;
        _rng = x;
        return (x & 0x00FF_FFFF) / (float)0x0100_0000;
    }

    private void EnsureDots(IReadOnlyList<FunnelStage> stages, IReadOnlyList<FunnelSegment>? segments, string view)
    {
        if (_dots.Length == ParticleCount) return;
        _dots = new FunnelDot[ParticleCount];
        for (int i = 0; i < ParticleCount; i++)
        {
            _dots[i] = SpawnDot(stages, segments, view, randomX: true);
        }
    }

    private FunnelDot SpawnDot(IReadOnlyList<FunnelStage> stages, IReadOnlyList<FunnelSegment>? segments, string view, bool randomX)
    {
        int n = stages.Count;
        double topVal = n > 0 ? Math.Max(1.0, StageTotalForView(stages[0], segments, view)) : 1.0;

        // Choose which stage this particle drops out at based on real survival ratios
        float r = NextRand();
        int exitStage = -1;
        for (int s = 1; s < n; s++)
        {
            double survival = Math.Clamp(StageTotalForView(stages[s], segments, view) / topVal, 0.0, 1.0);
            if (r > survival)
            {
                exitStage = s;
                break;
            }
        }

        int segIdx = 0;
        if (segments is { Count: > 1 } && n > 0)
        {
            double s0 = GetSegmentValue(stages[0], segments[0].Key);
            double tot = Math.Max(1.0, StageTotalForView(stages[0], segments, "total"));
            segIdx = NextRand() < (s0 / tot) ? 0 : 1;
        }

        float lane = (NextRand() * 2f - 1f) * 0.78f;
        return new FunnelDot
        {
            X = randomX ? NextRand() : -0.02f - NextRand() * 0.08f,
            Lane = lane,
            Speed = 0.14f + NextRand() * 0.07f,
            ExitStage = exitStage,
            DropDir = lane >= 0f ? 1f : -1f,
            SegIndex = segIdx,
            Radius = 1.9f + NextRand() * 0.9f,
        };
    }

    private void EnsureLoop()
    {
        if (_rafTimer is not null || !IsMounted || Root?.Clock is not { } clock)
        {
            return;
        }

        _lastTime = clock.Now;
        _hasLastTime = true;

        void ScheduleNext() => _rafTimer = clock.Schedule(FrameInterval, OnFrame);

        void OnFrame()
        {
            _rafTimer = null;
            if (!IsMounted || Root?.Clock is not { } clk) return;

            double dt = _hasLastTime ? (clk.Now - _lastTime).TotalSeconds : FrameDtSec;
            _lastTime = clk.Now;
            _hasLastTime = true;
            if (dt <= 0.0001 || dt > 0.1) dt = FrameDtSec;

            bool keep = StepAnimation(dt);
            _animTick.Value = _animTick.Peek() + 1;
            if (keep) ScheduleNext();
        }

        ScheduleNext();
    }

    private bool StepAnimation(double dt)
    {
        var stages = Stages ?? Array.Empty<FunnelStage>();
        var segments = Segments;
        int n = stages.Count;
        if (n == 0) return false;

        string view = _initialized ? _view.Peek() : DefaultView;
        bool fullMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
        bool flowActive = fullMotion && (_initialized ? _flowOn.Peek() : Flow);

        EnsureArrays(stages, segments, view);

        double topVal = Math.Max(1.0, StageTotalForView(stages[0], segments, view));
        bool isSplit = string.Equals(view, "split", StringComparison.Ordinal) && segments is { Count: >= 2 };
        double targetGap = isSplit ? 1.0 : 0.0;

        bool anyMoving = false;
        const double k = 210.0;
        const double c = 26.0;

        if (!fullMotion)
        {
            _reveal = 1.0;
            _revealVel = 0;
            _splitGap = targetGap;
            _splitGapVel = 0;
            for (int i = 0; i < n; i++)
            {
                _curTopRatio[i] = Math.Clamp(StageTotalForView(stages[i], segments, view) / topVal, 0.025, 1.0);
                _curTopVel[i] = 0;
                _curSplitFrac[i] = ComputeFirstSegmentShare(stages[i], segments);
                _curSplitVel[i] = 0;
            }
            int hov = _hoveredIndex.Peek();
            _focusX = hov >= 0 ? hov : -1.0;
            _focusVel = 0;
            return false;
        }

        anyMoving |= StepSpring(ref _reveal, ref _revealVel, 1.0, 160.0, 24.0, dt);
        anyMoving |= StepSpring(ref _splitGap, ref _splitGapVel, targetGap, k, c, dt);

        for (int i = 0; i < n; i++)
        {
            double targetR = Math.Clamp(StageTotalForView(stages[i], segments, view) / topVal, 0.025, 1.0);
            double targetFrac = ComputeFirstSegmentShare(stages[i], segments);
            anyMoving |= StepSpring(ref _curTopRatio[i], ref _curTopVel[i], targetR, k, c, dt);
            anyMoving |= StepSpring(ref _curSplitFrac[i], ref _curSplitVel[i], targetFrac, k, c, dt);
        }

        int hoverIdx = _hoveredIndex.Peek();
        if (hoverIdx >= 0)
        {
            if (_focusX < 0) _focusX = hoverIdx;
            anyMoving |= StepSpring(ref _focusX, ref _focusVel, hoverIdx, 300.0, 28.0, dt);
        }
        else
        {
            _focusX = -1.0;
            _focusVel = 0.0;
        }

        if (flowActive)
        {
            EnsureDots(stages, segments, view);
            for (int i = 0; i < _dots.Length; i++)
            {
                _dots[i].X += _dots[i].Speed * (float)dt;
                float respawnX = _dots[i].ExitStage > 0
                    ? (_dots[i].ExitStage + 0.15f) / n
                    : 1.04f;
                if (_dots[i].X > respawnX)
                {
                    _dots[i] = SpawnDot(stages, segments, view, randomX: false);
                }
            }
            anyMoving = true;
        }

        return anyMoving;
    }

    private static bool StepSpring(ref double x, ref double v, double target, double k, double c, double dt)
    {
        double d = x - target;
        double a = -k * d - c * v;
        v += a * dt;
        x += v * dt;
        if (Math.Abs(x - target) < 0.0008 && Math.Abs(v) < 0.005)
        {
            x = target;
            v = 0;
            return false;
        }
        return true;
    }

    private void EnsureArrays(IReadOnlyList<FunnelStage> stages, IReadOnlyList<FunnelSegment>? segments, string view)
    {
        int n = stages.Count;
        if (_curTopRatio.Length == n) return;
        double topVal = n > 0 ? Math.Max(1.0, StageTotalForView(stages[0], segments, view)) : 1.0;
        _curTopRatio = new double[n];
        _curTopVel = new double[n];
        _curSplitFrac = new double[n];
        _curSplitVel = new double[n];
        for (int i = 0; i < n; i++)
        {
            _curTopRatio[i] = Math.Clamp(StageTotalForView(stages[i], segments, view) / topVal, 0.025, 1.0);
            _curSplitFrac[i] = ComputeFirstSegmentShare(stages[i], segments);
        }
        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _reveal = 1.0;
        }
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var stages = Stages ?? Array.Empty<FunnelStage>();
        var segments = Segments;
        int n = stages.Count;
        string storedView = _view.Value;
        string view = _initialized ? storedView : DefaultView;
        bool storedFlow = _flowOn.Value;
        bool flowOn = _initialized ? storedFlow : Flow;
        int hoveredIdx = _hoveredIndex.Value;
        _ = _animTick.Value;

        EnsureArrays(stages, segments, view);

        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                _view.Value = DefaultView;
                _flowOn.Value = Flow;
                bool full = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;
                _reveal = full ? 0.05 : 1.0;
                if (full) EnsureLoop();
            }
            return null;
        });

        UseEffect(() =>
        {
            if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
            {
                EnsureLoop();
            }
            return null;
        }, view, flowOn, hoveredIdx);

        double topVal = n > 0 ? Math.Max(1.0, StageTotalForView(stages[0], segments, view)) : 1.0;
        double lastVal = n > 0 ? StageTotalForView(stages[^1], segments, view) : 0.0;
        double overallPct = (lastVal / topVal) * 100.0;
        bool hasSegments = segments is { Count: >= 2 };
        bool isSplit = hasSegments && string.Equals(view, "split", StringComparison.Ordinal);

        // Determine band colors for current view
        Color primaryColor = tokens.Series1;
        Color secondaryColor = tokens.Series2;
        if (hasSegments && !isSplit && !string.Equals(view, "total", StringComparison.Ordinal))
        {
            for (int si = 0; si < segments!.Count; si++)
            {
                if (string.Equals(segments[si].Key, view, StringComparison.Ordinal))
                {
                    primaryColor = AdvChartParts.SeriesColor(tokens, si, segments[si].Color);
                    break;
                }
            }
        }
        else if (hasSegments)
        {
            primaryColor = AdvChartParts.SeriesColor(tokens, 0, segments![0].Color);
            secondaryColor = AdvChartParts.SeriesColor(tokens, 1, segments[1].Color);
        }

        // Snapshot animation arrays for PaintSurface
        double[] ratiosSnap = (double[])_curTopRatio.Clone();
        double[] splitFracSnap = (double[])_curSplitFrac.Clone();
        double revealSnap = Math.Clamp(_reveal, 0.05, 1.0);
        double splitGapSnap = Math.Clamp(_splitGap, 0.0, 1.0);
        double focusSnap = _focusX;
        bool drawFlow = flowOn && ArcThemeManager.MotionLevel == ArcMotionLevel.Full && _dots.Length > 0;
        FunnelDot[]? dotsSnap = drawFlow ? (FunnelDot[])_dots.Clone() : null;

        float bandH = Math.Max(130f, Height);
        float canvasW = 620f;

        var canvas = new PaintSurface((dc, rect) =>
        {
            if (n == 0 || rect.Width <= 4f || rect.Height <= 4f) return;
            float w = rect.Width;
            float h = rect.Height;
            float midY = h * 0.5f;
            float maxHalfH = (h - 20f) * 0.5f;
            float colW = w / n;

            // Subtle vertical stage boundary dividers
            for (int i = 1; i < n; i++)
            {
                float gx = colW * i;
                dc.DrawLine(new Point(gx, 4f), new Point(gx, h - 4f), tokens.BorderSubtle, s_dividerStroke);
            }

            // Gliding soft focus highlight column
            if (focusSnap >= 0.0 && focusSnap <= n - 1 + 0.01)
            {
                float fx = (float)focusSnap * colW;
                dc.FillRoundRect(
                    new RoundRect(new Rect(fx + 2f, 2f, colW - 4f, h - 4f), 8f),
                    AdvChartParts.WithAlpha(tokens.Foreground, 0.045f));
            }

            if (splitGapSnap > 0.01 && hasSegments)
            {
                float gapPx = (float)(splitGapSnap * 3.5);
                // Top sub-band (Segment 0: Mobile) and Bottom sub-band (Segment 1: Desktop)
                var topPath = BuildTaperedBand(w, midY, maxHalfH, ratiosSnap, revealSnap,
                    (i, half) =>
                    {
                        float f0 = (float)Math.Clamp(splitFracSnap[i], 0.08, 0.92);
                        float topY = midY - half;
                        float splitY = topY + (half * 2f) * f0;
                        return (topY, MathF.Max(topY + 1.5f, splitY - gapPx * 0.5f));
                    });
                var botPath = BuildTaperedBand(w, midY, maxHalfH, ratiosSnap, revealSnap,
                    (i, half) =>
                    {
                        float f0 = (float)Math.Clamp(splitFracSnap[i], 0.08, 0.92);
                        float topY = midY - half;
                        float botY = midY + half;
                        float splitY = topY + (half * 2f) * f0;
                        return (MathF.Min(botY - 1.5f, splitY + gapPx * 0.5f), botY);
                    });

                dc.FillPath(topPath, AdvChartParts.WithAlpha(primaryColor, 0.24f));
                dc.StrokePath(topPath, AdvChartParts.WithAlpha(primaryColor, 0.82f), s_bandStroke);
                dc.FillPath(botPath, AdvChartParts.WithAlpha(secondaryColor, 0.24f));
                dc.StrokePath(botPath, AdvChartParts.WithAlpha(secondaryColor, 0.82f), s_bandStroke);
            }
            else
            {
                var bandPath = BuildTaperedBand(w, midY, maxHalfH, ratiosSnap, revealSnap,
                    (i, half) => (midY - half, midY + half));

                dc.FillPath(bandPath, AdvChartParts.WithAlpha(primaryColor, 0.22f));
                dc.StrokePath(bandPath, AdvChartParts.WithAlpha(primaryColor, 0.85f), s_bandStroke);

                // Accent highlight clipped to focused stage column
                if (focusSnap >= 0.0 && focusSnap <= n - 1 + 0.01)
                {
                    float fx = (float)focusSnap * colW;
                    dc.Save();
                    dc.ClipRect(new Rect(fx, 0f, colW, h));
                    dc.FillPath(bandPath, AdvChartParts.WithAlpha(primaryColor, 0.22f));
                    dc.Restore();
                }
            }

            // Streaming flow dots with realistic drop-off exit trajectories
            if (dotsSnap is not null)
            {
                for (int i = 0; i < dotsSnap.Length; i++)
                {
                    var d = dotsSnap[i];
                    if (d.X < 0f || d.X > 1f) continue;

                    float px = d.X * w;
                    float halfAtX = EvaluateHalfHeight(d.X, ratiosSnap, maxHalfH, revealSnap);

                    float py;
                    float alpha = 0.78f;

                    if (d.ExitStage > 0)
                    {
                        float exitStart = (d.ExitStage - 0.22f) / n;
                        float exitEnd = (d.ExitStage + 0.14f) / n;
                        if (d.X > exitStart)
                        {
                            float p = Math.Clamp((d.X - exitStart) / MathF.Max(0.01f, exitEnd - exitStart), 0f, 1f);
                            float fall = p * p * 26f * d.DropDir;
                            py = midY + d.Lane * halfAtX + fall;
                            alpha = 0.78f * (1f - p);
                        }
                        else
                        {
                            py = midY + d.Lane * halfAtX;
                        }
                    }
                    else
                    {
                        py = midY + d.Lane * halfAtX;
                    }

                    if (alpha <= 0.03f) continue;
                    Color dotColor = (splitGapSnap > 0.3 && hasSegments && d.SegIndex == 1) ? secondaryColor : primaryColor;
                    dc.FillCircle(new Point(px, py), d.Radius, AdvChartParts.WithAlpha(dotColor, alpha));
                }
            }
        })
        {
            Width = canvasW,
            Height = bandH,
            Class = "w-full",
        };

        // Stage column headers above the band (interactive click/hover targets)
        var stageHeaderNodes = new NodeList(n);
        for (int i = 0; i < n; i++)
        {
            int idx = i;
            var st = stages[i];
            double val = StageTotalForView(st, segments, view);
            double pctStart = (val / topVal) * 100.0;
            bool active = hoveredIdx == i;
            string pctSub = i == 0
                ? "Start"
                : string.Format(CultureInfo.InvariantCulture, "{0:0.#}% of start", pctStart);

            var colBtn = new UIButton
            {
                Key = st.Id,
                Class = AdvChartParts.Cn(
                    "flex flex-1 min-w-0 flex-col items-start justify-start gap-0.5 rounded-control border-0 bg-transparent px-2 py-1.5 text-left transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    active ? "bg-surface-muted/75" : "hover:bg-surface-muted/45"),
                OnPointerEnter = _ => _hoveredIndex.Value = idx,
                OnPointerLeave = _ =>
                {
                    if (_hoveredIndex.Peek() == idx) _hoveredIndex.Value = -1;
                },
                OnFocusIn = _ => _hoveredIndex.Value = idx,
                OnFocusOut = _ =>
                {
                    if (_hoveredIndex.Peek() == idx) _hoveredIndex.Value = -1;
                },
                OnClick = _ => OnStageClick?.Invoke(st),
                Children =
                [
                    new UIText(st.Label) { Class = "w-full truncate text-xs font-medium text-secondary" },
                    new ArcRollingDigits
                    {
                        Text = ArcFormatting.Compact(val),
                        Class = "text-base font-semibold tabular-nums text-foreground",
                    },
                    new UIText(pctSub) { Class = "text-[11px] tabular-nums text-muted" },
                ],
            };
            colBtn.Attributes["type"] = "button";
            colBtn.Attributes["data-slot"] = "arc-funnel-stage";
            colBtn.Attributes["data-active"] = active ? "true" : "false";
            stageHeaderNodes.Add(colBtn);
        }

        // Drop-off row under the band (between consecutive stages)
        var dropRow = new NodeList(Math.Max(0, n - 1));
        for (int i = 1; i < n; i++)
        {
            double prevVal = Math.Max(1.0, StageTotalForView(stages[i - 1], segments, view));
            double curVal = StageTotalForView(stages[i], segments, view);
            double dropPct = Math.Clamp((1.0 - curVal / prevVal) * 100.0, 0.0, 100.0);
            double boundaryPct = (i * 100.0) / n;

            dropRow.Add(new Span(string.Format(CultureInfo.InvariantCulture, "↓ {0:0}%", dropPct))
            {
                Key = "drop-" + i,
                Class = "pointer-events-none absolute top-0 -translate-x-1/2 rounded-pill bg-surface-muted px-2 py-0.5 text-[11px] font-medium tabular-nums text-secondary",
                Style = FormattableString.Invariant($"left: {boundaryPct:0.##}%;"),
            });
        }

        // Interactive canvas wrapper (pointer hover scrubs across stages smoothly)
        var bandStageChildren = new NodeList { canvas };
        if (hoveredIdx >= 0 && hoveredIdx < n)
        {
            var hStage = stages[hoveredIdx];
            double hv = StageTotalForView(hStage, segments, view);
            double hPrev = hoveredIdx > 0 ? Math.Max(1.0, StageTotalForView(stages[hoveredIdx - 1], segments, view)) : hv;
            double keptPct = hoveredIdx == 0 ? 100.0 : (hv / hPrev) * 100.0;
            double startPct = (hv / topVal) * 100.0;
            double tipLeftPct = Math.Clamp(((hoveredIdx + 0.5) / n) * 100.0, 18.0, 82.0);

            var tipLines = new NodeList
            {
                new UIText(hStage.Label) { Class = "text-xs font-semibold text-foreground" },
                new UIText(string.Format(
                    CultureInfo.InvariantCulture,
                    "{0:N0}{1} · {2:0.#}% kept · {3:0.#}% of start",
                    hv,
                    string.IsNullOrWhiteSpace(Unit) ? "" : " " + Unit,
                    keptPct,
                    startPct))
                {
                    Class = "text-[11px] tabular-nums text-secondary",
                },
            };

            if (hasSegments && (isSplit || string.Equals(view, "total", StringComparison.Ordinal)))
            {
                var segBreakdown = new List<string>(segments!.Count);
                for (int si = 0; si < segments.Count; si++)
                {
                    var seg = segments[si];
                    segBreakdown.Add(string.Format(CultureInfo.InvariantCulture, "{0}: {1:N0}", seg.Label, GetSegmentValue(hStage, seg.Key)));
                }
                tipLines.Add(new UIText(string.Join(" · ", segBreakdown))
                {
                    Class = "text-[11px] tabular-nums text-muted",
                });
            }

            bandStageChildren.Add(new ArcChartTooltip
            {
                Open = true,
                TargetX = tipLeftPct,
                TargetY = 8.0,
                UsePercentX = true,
                CenterX = true,
                Content = new Div { Class = "flex flex-col gap-0.5", Children = tipLines },
            });
        }
        else
        {
            bandStageChildren.Add(new ArcChartTooltip
            {
                Open = false,
                TargetX = 50.0,
                TargetY = 8.0,
                UsePercentX = true,
                CenterX = true,
            });
        }

        var bandStage = new Div
        {
            Ref = _stageRef,
            Class = "relative w-full overflow-hidden rounded-panel border border-border-subtle bg-surface-muted/25 select-none",
            OnPointerMove = e => UpdateStageHoverFromPointer(e, n),
            OnPointerLeave = _ => _hoveredIndex.Value = -1,
            OnClick = e =>
            {
                int hit = StageIndexFromPointer(e, n);
                if (hit >= 0 && hit < n) OnStageClick?.Invoke(stages[hit]);
            },
            Children = bandStageChildren,
        };

        // Header controls (All / Mobile / Desktop / Split + Flow toggle)
        var rightControls = new NodeList();
        if (ShowControls && hasSegments)
        {
            var pills = new NodeList(segments!.Count + 2);
            pills.Add(BuildViewPill("total", "All", view));
            for (int si = 0; si < segments.Count; si++)
            {
                pills.Add(BuildViewPill(segments[si].Key, segments[si].Label, view));
            }
            pills.Add(BuildViewPill("split", "Split", view));
            rightControls.Add(new Div
            {
                Class = "inline-flex items-center gap-0.5 rounded-pill border border-border bg-surface-muted/60 p-0.5",
                Children = pills,
            });
        }

        if (ShowControls)
        {
            var flowBtn = new UIButton
            {
                Class = AdvChartParts.Cn(
                    "inline-flex h-7 items-center gap-1.5 rounded-pill border px-2.5 text-xs font-medium arc-press-96 transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                    flowOn
                        ? "border-border-strong bg-surface-muted text-foreground"
                        : "border-border bg-surface text-muted hover:text-foreground"),
                OnClick = _ =>
                {
                    _initialized = true;
                    _flowOn.Value = !flowOn;
                },
                Children =
                [
                    new Span
                    {
                        Class = AdvChartParts.Cn("size-1.5 rounded-pill", flowOn ? "bg-accent" : "bg-muted"),
                    },
                    new UIText("Flow"),
                ],
            };
            flowBtn.Attributes["type"] = "button";
            flowBtn.Attributes["aria-pressed"] = flowOn ? "true" : "false";
            flowBtn.Attributes["data-slot"] = "arc-funnel-flow-toggle";
            rightControls.Add(flowBtn);
        }

        string subtitle = !string.IsNullOrEmpty(Description)
            ? Description
            : string.Format(CultureInfo.InvariantCulture, "Last 30 days, {0:0.1}% convert", overallPct);

        return AdvChartParts.Style(
            new Div
            {
                Children =
                [
                    new Div
                    {
                        Class = "flex flex-wrap items-center justify-between gap-2",
                        Children =
                        [
                            new Div
                            {
                                Class = "flex flex-col gap-0.5",
                                Children =
                                [
                                    new UIText(Title ?? "Checkout funnel") { Class = "text-sm font-semibold text-foreground" },
                                    new Div
                                    {
                                        Class = "flex items-center gap-1.5 text-xs text-secondary tabular-nums",
                                        Children =
                                        [
                                            new UIText(subtitle),
                                            new Span("·") { Class = "text-muted" },
                                            new ArcRollingDigits
                                            {
                                                Text = overallPct.ToString("0.1", CultureInfo.InvariantCulture) + "%",
                                                Class = "font-semibold text-accent",
                                            },
                                            new UIText("convert"),
                                        ],
                                    },
                                ],
                            },
                            new Div { Class = "flex flex-wrap items-center gap-2", Children = rightControls },
                        ],
                    },
                    new Div { Class = "flex w-full items-stretch gap-1", Children = stageHeaderNodes },
                    bandStage,
                    new Div
                    {
                        Class = "relative h-6 w-full",
                        Children = dropRow,
                    },
                ],
            },
            "arc-funnel-chart",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);
    }

    private UIButton BuildViewPill(string key, string label, string activeView)
    {
        bool active = string.Equals(key, activeView, StringComparison.Ordinal);
        var btn = new UIButton(label)
        {
            Key = key,
            Class = AdvChartParts.Cn(
                "h-6 rounded-pill border-0 px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                active ? "bg-surface text-foreground shadow-resting" : "bg-transparent text-secondary hover:text-foreground"),
            OnClick = _ =>
            {
                _initialized = true;
                _view.Value = key;
                _dots = Array.Empty<FunnelDot>();
            },
        };
        btn.Attributes["type"] = "button";
        btn.Attributes["aria-pressed"] = active ? "true" : "false";
        btn.Attributes["data-slot"] = "arc-funnel-view";
        return btn;
    }

    private void UpdateStageHoverFromPointer(PointerEvent e, int n)
    {
        int idx = StageIndexFromPointer(e, n);
        if (_hoveredIndex.Peek() != idx)
        {
            _hoveredIndex.Value = idx;
        }
    }

    private int StageIndexFromPointer(PointerEvent e, int n)
    {
        if (n <= 0 || _stageRef.Current is not { } el) return -1;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 0f) return -1;
        float rel = (float)(e.Position.X - rect.Left) / rect.Width;
        if (rel < 0f || rel > 1f) return -1;
        return Math.Clamp((int)(rel * n), 0, n - 1);
    }

    private static double StageTotalForView(FunnelStage stage, IReadOnlyList<FunnelSegment>? segments, string view)
    {
        if (segments is { Count: > 0 } && stage.SegmentValues is { Count: > 0 } segMap)
        {
            if (string.Equals(view, "total", StringComparison.Ordinal) || string.Equals(view, "split", StringComparison.Ordinal))
            {
                double sum = 0;
                for (int i = 0; i < segments.Count; i++)
                {
                    if (segMap.TryGetValue(segments[i].Key, out double v)) sum += Math.Max(0, v);
                }
                return sum > 0 ? sum : Math.Max(0, stage.Value);
            }

            if (segMap.TryGetValue(view, out double single))
            {
                return Math.Max(0, single);
            }
        }
        return Math.Max(0, stage.Value);
    }

    private static double GetSegmentValue(FunnelStage stage, string segKey)
        => stage.SegmentValues is not null && stage.SegmentValues.TryGetValue(segKey, out double v)
            ? Math.Max(0, v)
            : 0.0;

    private static double ComputeFirstSegmentShare(FunnelStage stage, IReadOnlyList<FunnelSegment>? segments)
    {
        if (segments is not { Count: >= 2 } || stage.SegmentValues is null) return 0.5;
        double a = GetSegmentValue(stage, segments[0].Key);
        double b = GetSegmentValue(stage, segments[1].Key);
        double sum = a + b;
        return sum > 0 ? Math.Clamp(a / sum, 0.08, 0.92) : 0.5;
    }

    private static VectorPath BuildTaperedBand(
        float width,
        float midY,
        float maxHalfH,
        double[] ratios,
        double reveal,
        Func<int, float, (float Top, float Bot)> boundsForStage)
    {
        int n = ratios.Length;
        float colW = width / n;
        float flatFrac = 0.56f;
        float transHalf = colW * (1f - flatFrac) * 0.5f;

        var topPts = new List<(float X0, float X1, float Y)>(n);
        var botPts = new List<(float X0, float X1, float Y)>(n);

        for (int i = 0; i < n; i++)
        {
            float half = MathF.Max(2.5f, (float)(ratios[i] * maxHalfH * reveal));
            var (top, bot) = boundsForStage(i, half);
            float xStart = i == 0 ? 0f : colW * i + transHalf;
            float xEnd = i == n - 1 ? width : colW * (i + 1) - transHalf;
            topPts.Add((xStart, xEnd, top));
            botPts.Add((xStart, xEnd, bot));
        }

        var pb = new PathBuilder();
        pb.MoveTo(topPts[0].X0, topPts[0].Y);
        pb.LineTo(topPts[0].X1, topPts[0].Y);

        for (int i = 1; i < n; i++)
        {
            float x0 = topPts[i - 1].X1;
            float y0 = topPts[i - 1].Y;
            float x1 = topPts[i].X0;
            float y1 = topPts[i].Y;
            float mx = (x0 + x1) * 0.5f;
            pb.CubicTo(new Point(mx, y0), new Point(mx, y1), new Point(x1, y1));
            pb.LineTo(topPts[i].X1, y1);
        }

        pb.LineTo(botPts[n - 1].X1, botPts[n - 1].Y);
        pb.LineTo(botPts[n - 1].X0, botPts[n - 1].Y);

        for (int i = n - 2; i >= 0; i--)
        {
            float x0 = botPts[i + 1].X0;
            float y0 = botPts[i + 1].Y;
            float x1 = botPts[i].X1;
            float y1 = botPts[i].Y;
            float mx = (x0 + x1) * 0.5f;
            pb.CubicTo(new Point(mx, y0), new Point(mx, y1), new Point(x1, y1));
            pb.LineTo(botPts[i].X0, y1);
        }

        return pb.Close().ToPath();
    }

    private static float EvaluateHalfHeight(float xNorm, double[] ratios, float maxHalfH, double reveal)
    {
        int n = ratios.Length;
        if (n == 0) return 4f;
        float pos = Math.Clamp(xNorm * n - 0.5f, 0f, n - 1);
        int i0 = Math.Clamp((int)MathF.Floor(pos), 0, n - 1);
        int i1 = Math.Clamp(i0 + 1, 0, n - 1);
        float frac = pos - i0;
        // Smoothstep between plateaus
        float smooth = frac * frac * (3f - 2f * frac);
        double r = ratios[i0] + (ratios[i1] - ratios[i0]) * smooth;
        return MathF.Max(2.5f, (float)(r * maxHalfH * reveal));
    }
}
