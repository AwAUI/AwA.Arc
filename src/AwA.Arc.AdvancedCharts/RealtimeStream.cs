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

/// <summary>Timestamped reading inside an Arc Pro <see cref="RealtimeStream"/>.</summary>
public readonly record struct StreamPoint(
    double TimeMs,
    double Value,
    string? Anomaly = null);

/// <summary>
/// Arc Pro 60fps scrolling live telemetry chart: trails the newest reading by one interval so points
/// slide smoothly in, eases its Y-axis smoothly, pops overshoot markers on anomalies, holds still on
/// hover to inspect exact readings while new ones queue, and glides back to live on resume.
/// </summary>
public sealed partial class RealtimeStream : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_gridStroke = new(1f);
    private static readonly Stroke s_lineStroke = new(2f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_crosshairStroke = new(1f);

    private readonly State<int> _frameTick = new(0);
    private readonly State<bool> _running = new(true);
    private readonly State<bool> _hovering = new(false);
    private readonly State<float> _hoverNormX = new(-1f);
    private readonly Ref<Element> _plotRef = new();

    private readonly List<StreamPoint> _points = new(128);
    private IDisposable? _rafTimer;
    private TimeSpan _lastFrameClock;
    private bool _hasLastClock;
    private double _simNowMs;
    private double _nextSampleMs;
    private double _viewEndMs;
    private double _displayLo;
    private double _displayHi = 100.0;
    private bool _axisInitialized;
    private int _tickIndex;
    private bool _initialized;

    public string Title { get; set; } = "Checkout API";
    public string? Description { get; set; } = "p95 latency, simulated feed";
    public string Unit { get; set; } = "ms";
    public int Capacity { get; set; } = 36;
    public int IntervalMs { get; set; } = 500;
    public int WindowMs { get; set; } = 18000;
    public bool AutoStart { get; set; } = true;
    public bool PauseOnHover { get; set; } = true;
    public IReadOnlyList<double>? InitialSamples { get; set; }
    public Func<int, double>? SampleGenerator { get; set; }
    public float Height { get; set; } = 184f;
    public Color? StrokeColor { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        StopLoop();
        _points.Clear();
    }

    private void StopLoop()
    {
        _rafTimer?.Dispose();
        _rafTimer = null;
        _hasLastClock = false;
    }

    private void EnsureLoop()
    {
        if (_rafTimer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        _lastFrameClock = clock.Now;
        _hasLastClock = true;

        void ScheduleNext() => _rafTimer = clock.Schedule(FrameInterval, OnFrame);

        void OnFrame()
        {
            _rafTimer = null;
            if (!IsMounted || Root?.Clock is not { } clk) return;

            double dtSec = _hasLastClock ? (clk.Now - _lastFrameClock).TotalSeconds : FrameDtSec;
            _lastFrameClock = clk.Now;
            _hasLastClock = true;
            if (dtSec <= 0.0001 || dtSec > 0.2) dtSec = FrameDtSec;

            bool keep = StepStream(dtSec);
            _frameTick.Value = _frameTick.Peek() + 1;
            if (keep) ScheduleNext();
        }

        ScheduleNext();
    }

    private void EnsureSeeded(int intervalMs, int windowMs)
    {
        if (_points.Count > 0) return;
        int needed = windowMs / Math.Max(60, intervalMs) + 4;
        int count = Math.Max(12, Math.Max(Capacity, needed));
        double startMs = 0.0;
        for (int i = 0; i < count; i++)
        {
            double t = startMs + i * intervalMs;
            double v = SampleAt(i, out string? anomaly);
            _points.Add(new StreamPoint(t, v, anomaly));
        }
        _tickIndex = count;
        _simNowMs = (count - 1) * intervalMs;
        _nextSampleMs = _simNowMs + intervalMs;
        _viewEndMs = Math.Max(0, _simNowMs - intervalMs);
    }

    private bool StepStream(double dtSec)
    {
        int intervalMs = Math.Max(60, IntervalMs);
        int windowMs = Math.Max(intervalMs * 6, WindowMs);
        EnsureSeeded(intervalMs, windowMs);

        bool active = _initialized ? _running.Peek() : AutoStart;
        bool heldByHover = PauseOnHover && _hovering.Peek();
        bool fullMotion = ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full;

        if (active)
        {
            _simNowMs += dtSec * 1000.0;
            int safety = 0;
            while (_simNowMs >= _nextSampleMs && safety++ < 8)
            {
                double v = SampleAt(_tickIndex++, out string? anomaly);
                _points.Add(new StreamPoint(_nextSampleMs, v, anomaly));
                _nextSampleMs += intervalMs;
                int maxKeep = Math.Max(64, (windowMs / intervalMs) * 3);
                if (_points.Count > maxKeep)
                {
                    _points.RemoveRange(0, _points.Count - maxKeep);
                }
            }
        }

        // View trails newest reading by 1 interval so arriving points slide smoothly in!
        double liveTargetEnd = Math.Max(0, _simNowMs - intervalMs);
        if (!heldByHover && active)
        {
            if (!fullMotion)
            {
                _viewEndMs = _points.Count > 0 ? _points[^1].TimeMs : liveTargetEnd;
            }
            else
            {
                // Glide smoothly back to live after un-hovering/resuming
                double lag = liveTargetEnd - _viewEndMs;
                if (Math.Abs(lag) < 25.0)
                {
                    _viewEndMs = liveTargetEnd;
                }
                else
                {
                    double alpha = 1.0 - Math.Exp(-7.5 * dtSec);
                    _viewEndMs += lag * alpha;
                }
            }
        }

        // Smoothly ease Y-axis bounds toward visible window
        ComputeWindowBounds(_viewEndMs - windowMs, _viewEndMs, out double targetLo, out double targetHi);
        if (!_axisInitialized || !fullMotion)
        {
            _displayLo = targetLo;
            _displayHi = targetHi;
            _axisInitialized = true;
        }
        else
        {
            double alpha = 1.0 - Math.Exp(-6.0 * dtSec);
            _displayLo += (targetLo - _displayLo) * alpha;
            _displayHi += (targetHi - _displayHi) * alpha;
        }

        return active;
    }

    private void ComputeWindowBounds(double tStart, double tEnd, out double lo, out double hi)
    {
        double minV = double.MaxValue;
        double maxV = double.MinValue;
        for (int i = 0; i < _points.Count; i++)
        {
            var p = _points[i];
            if (p.TimeMs < tStart - IntervalMs || p.TimeMs > tEnd + IntervalMs) continue;
            if (p.Value < minV) minV = p.Value;
            if (p.Value > maxV) maxV = p.Value;
        }
        if (minV == double.MaxValue)
        {
            lo = 0;
            hi = 100;
            return;
        }
        double pad = Math.Max(10.0, (maxV - minV) * 0.18);
        lo = Math.Max(0.0, Math.Floor((minV - pad) / 10.0) * 10.0);
        hi = Math.Max(lo + 20.0, Math.Ceiling((maxV + pad) / 10.0) * 10.0);
    }

    private double SampleAt(int step, out string? anomaly)
    {
        anomaly = null;
        if (InitialSamples is { Count: > 0 } init && step < init.Count)
        {
            return Math.Max(0, init[step]);
        }
        if (SampleGenerator is { } gen)
        {
            double gv = Math.Max(0, gen(step));
            if (gv > 260) anomaly = "Spike";
            return gv;
        }

        // Realistic p95 latency wave with occasional anomaly spikes
        double baseVal = 112.0 + 26.0 * Math.Sin(step * 0.24) + 14.0 * Math.Cos(step * 0.61) + 7.0 * Math.Sin(step * 1.13);
        if (step > 4 && step % 17 == 11)
        {
            anomaly = "Spike";
            return baseVal + 148.0;
        }
        return Math.Max(20.0, baseVal);
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        int intervalMs = Math.Max(60, IntervalMs);
        int windowMs = Math.Max(intervalMs * 6, WindowMs);
        EnsureSeeded(intervalMs, windowMs);

        bool storedRunning = _running.Value;
        bool running = _initialized ? storedRunning : AutoStart;
        bool hovering = _hovering.Value;
        float hoverNormX = _hoverNormX.Value;
        _ = _frameTick.Value;

        UseEffect(() =>
        {
            if (!_initialized)
            {
                _initialized = true;
                _running.Value = AutoStart;
                if (AutoStart) EnsureLoop();
            }
            return null;
        });

        UseEffect(() =>
        {
            if (running) EnsureLoop();
            return null;
        }, running);

        double tEnd = _viewEndMs;
        double tStart = tEnd - windowMs;
        if (!_axisInitialized)
        {
            ComputeWindowBounds(tStart, tEnd, out _displayLo, out _displayHi);
            _axisInitialized = true;
        }

        double lo = _displayLo;
        double hi = Math.Max(lo + 10.0, _displayHi);
        bool fullMotion = ArcThemeManager.MotionLevel == ArcMotionLevel.Full;

        // Snapshot visible points & compute stats
        var ptsSnap = _points.ToArray();
        double currentVal = SampleValueAt(ptsSnap, tEnd);
        double sum = 0;
        int visCount = 0;
        double peakVal = currentVal;
        for (int i = 0; i < ptsSnap.Length; i++)
        {
            if (ptsSnap[i].TimeMs >= tStart && ptsSnap[i].TimeMs <= tEnd)
            {
                sum += ptsSnap[i].Value;
                visCount++;
                if (ptsSnap[i].Value > peakVal) peakVal = ptsSnap[i].Value;
            }
        }
        double avgVal = visCount > 0 ? sum / visCount : currentVal;

        // Find hovered point if inspecting
        StreamPoint? inspected = null;
        float inspectedNormX = -1f;
        if (hovering && hoverNormX >= 0f && hoverNormX <= 1f && ptsSnap.Length > 0)
        {
            double targetT = tStart + hoverNormX * windowMs;
            double bestDist = double.MaxValue;
            for (int i = 0; i < ptsSnap.Length; i++)
            {
                var p = ptsSnap[i];
                if (p.TimeMs < tStart || p.TimeMs > tEnd) continue;
                double d = Math.Abs(p.TimeMs - targetT);
                if (d < bestDist)
                {
                    bestDist = d;
                    inspected = p;
                    inspectedNormX = (float)((p.TimeMs - tStart) / windowMs);
                }
            }
        }

        var lineColor = StrokeColor ?? tokens.Series1;
        var fillColor = AdvChartParts.WithAlpha(lineColor, 0.14f);
        var haloColor = AdvChartParts.WithAlpha(lineColor, 0.24f);
        var anomalyColor = tokens.Danger;
        float canvasW = 580f;
        float canvasH = Math.Max(140f, Height);
        var anomalyBadges = new List<(float NormX, float NormY, string Label, float PopScale)>();

        // Precompute anomaly badges for DOM crisp text rendering
        for (int i = 0; i < ptsSnap.Length; i++)
        {
            var p = ptsSnap[i];
            if (string.IsNullOrEmpty(p.Anomaly) || p.TimeMs < tStart || p.TimeMs > tEnd) continue;
            float nx = (float)((p.TimeMs - tStart) / windowMs);
            float ny = 1f - (float)Math.Clamp((p.Value - lo) / (hi - lo), 0.0, 1.0);
            double ageMs = tEnd - p.TimeMs;
            float pop = 1f;
            if (fullMotion && ageMs < 420.0)
            {
                // Spring pop overshoot when head reaches anomaly!
                double u = Math.Clamp(ageMs / 420.0, 0.0, 1.0);
                pop = (float)(1.0 - Math.Exp(-7.0 * u) * Math.Cos(u * Math.PI * 2.1));
            }
            anomalyBadges.Add((nx, ny, p.Anomaly!, Math.Clamp(pop, 0.05f, 1.25f)));
        }

        var canvas = new PaintSurface((dc, rect) =>
        {
            float padL = 36f, padR = 14f, padT = 16f, padB = 18f;
            float plotW = MathF.Max(20f, rect.Width - padL - padR);
            float plotH = MathF.Max(20f, rect.Height - padT - padB);

            // 3 smooth horizontal gridlines
            for (int g = 0; g <= 2; g++)
            {
                float gy = padT + plotH * g / 2f;
                dc.DrawLine(new Point(padL, gy), new Point(rect.Width - padR, gy), tokens.BorderSubtle, s_gridStroke);
            }

            if (ptsSnap.Length < 2) return;

            dc.Save();
            dc.ClipRect(new Rect(padL, 0f, plotW + 6f, rect.Height));

            var linePb = new PathBuilder();
            var areaPb = new PathBuilder();
            bool started = false;
            Point lastPt = default;

            // Left boundary interpolated entry point
            double startVal = SampleValueAt(ptsSnap, tStart);
            float startY = padT + plotH * (1f - (float)Math.Clamp((startVal - lo) / (hi - lo), 0.0, 1.0));
            var startPt = new Point(padL, startY);
            linePb.MoveTo(startPt);
            areaPb.MoveTo(padL, padT + plotH);
            areaPb.LineTo(startPt);
            lastPt = startPt;
            started = true;

            for (int i = 0; i < ptsSnap.Length; i++)
            {
                var p = ptsSnap[i];
                if (p.TimeMs <= tStart || p.TimeMs >= tEnd) continue;
                float x = padL + plotW * (float)((p.TimeMs - tStart) / windowMs);
                float y = padT + plotH * (1f - (float)Math.Clamp((p.Value - lo) / (hi - lo), 0.0, 1.0));
                var pt = new Point(x, y);
                linePb.LineTo(pt);
                areaPb.LineTo(pt);
                lastPt = pt;
            }

            // Right boundary interpolated head point (slides smoothly at 60fps!)
            float endY = padT + plotH * (1f - (float)Math.Clamp((currentVal - lo) / (hi - lo), 0.0, 1.0));
            var endPt = new Point(padL + plotW, endY);
            linePb.LineTo(endPt);
            areaPb.LineTo(endPt);
            lastPt = endPt;

            if (started)
            {
                areaPb.LineTo(lastPt.X, padT + plotH);
                areaPb.Close();
                dc.FillPath(areaPb.ToPath(), fillColor);
                dc.StrokePath(linePb.ToPath(), lineColor, s_lineStroke);
            }

            // Anomaly markers popping with spring overshoot
            for (int i = 0; i < anomalyBadges.Count; i++)
            {
                var ab = anomalyBadges[i];
                float ax = padL + plotW * ab.NormX;
                float ay = padT + plotH * ab.NormY;
                dc.FillCircle(new Point(ax, ay), 7f * ab.PopScale, AdvChartParts.WithAlpha(anomalyColor, 0.20f));
                dc.FillCircle(new Point(ax, ay), 3.6f * ab.PopScale, anomalyColor);
            }

            // Live head pulsing beacon
            dc.FillCircle(endPt, 7.5f, haloColor);
            dc.FillCircle(endPt, 3.6f, lineColor);

            // Hover inspection crosshair & dot
            if (inspected.HasValue && inspectedNormX >= 0f)
            {
                float hx = padL + plotW * inspectedNormX;
                float hy = padT + plotH * (1f - (float)Math.Clamp((inspected.Value.Value - lo) / (hi - lo), 0.0, 1.0));
                dc.DrawLine(new Point(hx, padT), new Point(hx, padT + plotH), tokens.BorderStrong, s_crosshairStroke);
                dc.FillCircle(new Point(hx, hy), 5.5f, tokens.Surface);
                dc.FillCircle(new Point(hx, hy), 3.5f, !string.IsNullOrEmpty(inspected.Value.Anomaly) ? anomalyColor : lineColor);
            }

            dc.Restore();
        })
        {
            Width = canvasW,
            Height = canvasH,
            Class = "w-full",
        };

        // Overlaid Y-axis tick labels + popping anomaly pill tags + hover tooltip
        var plotOverlayChildren = new NodeList(6 + anomalyBadges.Count) { canvas };

        // Y-axis tick labels (hi, mid, lo)
        double midVal = (lo + hi) * 0.5;
        plotOverlayChildren.Add(new Span(FormattableString.Invariant($"{hi:0}"))
        {
            Class = "pointer-events-none absolute left-2 top-2 text-[10px] tabular-nums text-muted",
        });
        plotOverlayChildren.Add(new Span(FormattableString.Invariant($"{midVal:0}"))
        {
            Class = "pointer-events-none absolute left-2 top-1/2 -translate-y-1/2 text-[10px] tabular-nums text-muted",
        });
        plotOverlayChildren.Add(new Span(FormattableString.Invariant($"{lo:0}"))
        {
            Class = "pointer-events-none absolute left-2 bottom-2 text-[10px] tabular-nums text-muted",
        });

        for (int i = 0; i < anomalyBadges.Count; i++)
        {
            var ab = anomalyBadges[i];
            float leftPct = Math.Clamp(8f + ab.NormX * 88f, 15f, 92f);
            float topPct = Math.Clamp(ab.NormY * 78f, 4f, 68f);
            plotOverlayChildren.Add(new Span(ab.Label)
            {
                Key = "anom-" + i,
                Class = "pointer-events-none absolute -translate-x-1/2 rounded-pill bg-danger-subtle px-1.5 py-0.5 text-[10px] font-semibold text-danger shadow-resting",
                Style = FormattableString.Invariant($"left: {leftPct:0.#}%; top: {topPct:0.#}%; transform: translate(-50%, -115%) scale({ab.PopScale:0.##});"),
            });
        }

        if (inspected.HasValue)
        {
            var ip = inspected.Value;
            float tipPct = Math.Clamp(8f + inspectedNormX * 86f, 18f, 82f);
            string timeLbl = TimeSpan.FromMilliseconds(ip.TimeMs).ToString(@"mm\:ss", CultureInfo.InvariantCulture);
            plotOverlayChildren.Add(new ArcChartTooltip
            {
                Open = true,
                TargetX = tipPct,
                TargetY = 8.0,
                UsePercentX = true,
                CenterX = true,
                Class = "px-2.5 py-1.5 text-[11px] tabular-nums",
                Content = new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children =
                    [
                        new UIText(FormattableString.Invariant($"{ip.Value:0.#} {Unit}") + (string.IsNullOrEmpty(ip.Anomaly) ? "" : " · " + ip.Anomaly))
                        {
                            Class = AdvChartParts.Cn("font-semibold", !string.IsNullOrEmpty(ip.Anomaly) ? "text-danger" : "text-foreground"),
                        },
                        new UIText("t = " + timeLbl + " (held)") { Class = "text-[10px] text-muted" },
                    ],
                },
            });
        }
        else
        {
            plotOverlayChildren.Add(new ArcChartTooltip
            {
                Open = false,
                TargetX = 50.0,
                TargetY = 8.0,
                UsePercentX = true,
                CenterX = true,
                Class = "px-2.5 py-1.5 text-[11px] tabular-nums",
            });
        }

        var plotBox = new Div
        {
            Ref = _plotRef,
            Class = "relative w-full overflow-hidden rounded-panel border border-border-subtle bg-surface-muted/25 cursor-crosshair select-none",
            OnPointerEnter = _ => _hovering.Value = true,
            OnPointerMove = e => UpdateHover(e),
            OnPointerLeave = _ =>
            {
                _hovering.Value = false;
                _hoverNormX.Value = -1f;
            },
            Children = plotOverlayChildren,
        };

        bool held = PauseOnHover && hovering && running;
        var toggleBtn = new UIButton
        {
            Class = "inline-flex h-8 items-center gap-1.5 rounded-pill border border-border bg-surface px-3 text-xs font-medium text-foreground arc-press-96 hover:bg-surface-muted transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
            OnClick = _ =>
            {
                _initialized = true;
                _running.Value = !running;
            },
            Children =
            [
                new Span
                {
                    Class = AdvChartParts.Cn(
                        "size-2 rounded-pill",
                        !running ? "bg-muted" : (held ? "bg-warning" : "bg-success animate-arc-shimmer")),
                },
                new UIText(!running ? "Paused" : (held ? "Held" : "Live")),
            ],
        };
        toggleBtn.Attributes["type"] = "button";
        toggleBtn.Attributes["aria-pressed"] = running ? "false" : "true";
        toggleBtn.Attributes["data-slot"] = "arc-realtime-toggle";
        toggleBtn.Attributes["data-running"] = running ? "true" : "false";

        double headlineVal = inspected?.Value ?? currentVal;
        var headlineReadout = new Div
        {
            Class = "flex items-baseline gap-1",
            Children =
            [
                new ArcRollingDigits
                {
                    Text = Math.Round(headlineVal).ToString("0", CultureInfo.InvariantCulture),
                    Class = "text-2xl font-semibold tabular-nums tracking-tight text-foreground",
                },
                new UIText(Unit) { Class = "text-xs font-medium text-muted" },
            ],
        };

        var statsRow = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-4 border-t border-border-subtle pt-3 text-xs tabular-nums",
            Children =
            [
                new Div
                {
                    Class = "flex flex-wrap items-center gap-5",
                    Children =
                    [
                        BuildStat("Current", currentVal, Unit, "text-foreground font-semibold"),
                        BuildStat("Average", avgVal, Unit, "text-secondary font-medium"),
                        BuildStat("Peak", peakVal, Unit, "text-secondary font-medium"),
                    ],
                },
                new UIText(held ? "Holding view on hover — move away to glide live" : "Hover plot to hold and read points")
                {
                    Class = "text-[11px] text-muted",
                },
            ],
        };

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
                                    new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                                    new UIText(Description ?? "") { Class = "text-xs text-secondary" },
                                ],
                            },
                            new Div
                            {
                                Class = "flex items-center gap-3",
                                Children = [headlineReadout, toggleBtn],
                            },
                        ],
                    },
                    plotBox,
                    statsRow,
                ],
            },
            "arc-realtime-stream",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-5 shadow-resting text-foreground",
            Class,
            Rest);
    }

    private void UpdateHover(PointerEvent e)
    {
        if (_plotRef.Current is not { } el) return;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        float plotL = rect.Left + 36f;
        float plotW = MathF.Max(20f, rect.Width - 50f);
        float nx = Math.Clamp(((float)e.Position.X - plotL) / plotW, 0f, 1f);
        _hovering.Value = true;
        _hoverNormX.Value = nx;
    }

    private static double SampleValueAt(StreamPoint[] pts, double t)
    {
        if (pts.Length == 0) return 0;
        if (t <= pts[0].TimeMs) return pts[0].Value;
        if (t >= pts[^1].TimeMs) return pts[^1].Value;
        int lo = 0, hi = pts.Length - 1;
        while (lo + 1 < hi)
        {
            int mid = (lo + hi) >> 1;
            if (pts[mid].TimeMs <= t) lo = mid;
            else hi = mid;
        }
        var a = pts[lo];
        var b = pts[hi];
        double span = Math.Max(1e-6, b.TimeMs - a.TimeMs);
        double frac = Math.Clamp((t - a.TimeMs) / span, 0.0, 1.0);
        return a.Value + (b.Value - a.Value) * frac;
    }

    private static Node BuildStat(string label, double val, string unit, string valueClass)
        => new Div
        {
            Class = "flex items-baseline gap-1.5",
            Children =
            [
                new UIText(label) { Class = "text-muted" },
                new UIText(string.IsNullOrEmpty(unit)
                    ? FormattableString.Invariant($"{val:0.#}")
                    : FormattableString.Invariant($"{val:0.#} {unit}"))
                {
                    Class = valueClass,
                },
            ],
        };
}
