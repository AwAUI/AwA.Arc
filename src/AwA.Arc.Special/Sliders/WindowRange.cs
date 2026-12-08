using System;
using System.Collections.Generic;
using System.Globalization;
using AwA.Arc.Motion;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;
using UIInput = AwAUI.UI.Input;

namespace AwA.Arc.Special;

/// <summary>Labeled tick marker along the <see cref="WindowRange"/> horizontal axis.</summary>
public sealed record WindowRangeTick(double Value, string Label);

/// <summary>
/// Interactive time-window slider over a live area chart: drag either edge handle to resize the window,
/// drag inside the selection frame to pan, or click anywhere outside to jump the window there.
/// </summary>
public sealed partial class WindowRange : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_lineStroke = new(2f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_dimStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);
    private static readonly Stroke s_frameStroke = new(2f);

    private static readonly IReadOnlyList<double> s_defaultData =
    [
        28, 34, 31, 42, 48, 44, 52, 61, 58, 66, 74, 69,
        62, 57, 64, 78, 86, 82, 75, 68, 71, 79, 88, 92,
        85, 76, 69, 73, 81, 84, 79, 87,
    ];

    private enum DragMode { None, Left, Right, Pan }

    private readonly State<double> _start = new(0.22);
    private readonly State<double> _end = new(0.72);
    private readonly Ref<Element> _chartRef = new();
    private readonly Ref<Element> _canvasRef = new();

    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private double _pulsePhase;
    private DragMode _dragMode = DragMode.None;
    private double _dragAnchorNorm;
    private double _dragOrigStart;
    private double _dragOrigEnd;

    public string Label { get; set; } = "Request latency window";
    public IReadOnlyList<double>? Data { get; set; }
    public double Minimum { get; set; } = 0.0;
    public double Maximum { get; set; } = 24.0;
    public double? Start { get; set; }
    public double? End { get; set; }
    public double MinSpan { get; set; } = 2.0;
    public bool ShowSpan { get; set; } = true;
    public bool IsLive { get; set; } = true;
    public float ChartHeight { get; set; } = 132f;
    public Func<double, string>? ValueFormatter { get; set; }
    public Action<double, double>? OnValueChanged { get; set; }
    public Action<double, double>? OnValueCommitted { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        if (IsLive && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full) EnsureTimer();
    }

    protected override void OnUnmount()
    {
        StopTimer();
    }

    private void StopTimer()
    {
        _timer?.Dispose();
        _timer = null;
        _hasLastClock = false;
    }

    private void InvalidateCanvas() => (_canvasRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void EnsureTimer()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        if (!IsLive || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full) return;
        _lastClock = clock.Now;
        _hasLastClock = true;

        void ScheduleNext() => _timer = clock.Schedule(FrameInterval, OnFrame);

        void OnFrame()
        {
            _timer = null;
            if (!IsMounted || Root?.Clock is not { } clk) return;
            if (!IsLive || ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full) return;
            double dt = _hasLastClock ? (clk.Now - _lastClock).TotalSeconds : FrameDtSec;
            _lastClock = clk.Now;
            _hasLastClock = true;
            if (dt <= 0.0001 || dt > 0.1) dt = FrameDtSec;

            _pulsePhase += dt * 3.0;
            InvalidateCanvas();
            ScheduleNext();
        }

        ScheduleNext();
    }

    private string FormatVal(double v)
        => ValueFormatter is not null
            ? ValueFormatter(v)
            : FormattableString.Invariant($"{v:0.#}h");

    private double ToNorm(double val)
    {
        double span = Math.Max(1e-6, Maximum - Minimum);
        return Math.Clamp((val - Minimum) / span, 0.0, 1.0);
    }

    private double FromNorm(double norm)
        => Minimum + Math.Clamp(norm, 0.0, 1.0) * (Maximum - Minimum);

    private double PointerNorm(PointerEvent e)
    {
        if (_chartRef.Current is not { } el) return 0.5;
        var rect = el.BoundingRect;
        if (!rect.IsFinite || rect.Width <= 0f) rect = el.GetBoundingClientRect();
        if (rect.Width <= 1f) return 0.5;
        return Math.Clamp((e.Position.X - rect.Left) / rect.Width, 0.0, 1.0);
    }

    protected override Node Build()
    {
        var data = Data is { Count: >= 2 } ? Data : s_defaultData;
        double startNorm = Start.HasValue ? ToNorm(Start.Value) : _start.Value;
        double endNorm = End.HasValue ? ToNorm(End.Value) : _end.Value;
        if (endNorm < startNorm) (startNorm, endNorm) = (endNorm, startNorm);

        double minSpanNorm = Math.Clamp(MinSpan / Math.Max(1e-6, Maximum - Minimum), 0.06, 0.9);
        double startVal = FromNorm(startNorm);
        double endVal = FromNorm(endNorm);
        double spanVal = Math.Max(0.0, endVal - startVal);

        // Compute average inside window
        int idxA = Math.Clamp((int)Math.Floor(startNorm * (data.Count - 1)), 0, data.Count - 1);
        int idxB = Math.Clamp((int)Math.Ceiling(endNorm * (data.Count - 1)), idxA, data.Count - 1);
        double sum = 0.0;
        for (int i = idxA; i <= idxB; i++) sum += data[i];
        double avgInside = sum / Math.Max(1, idxB - idxA + 1);

        float canvasH = MathF.Max(90f, ChartHeight);
        var canvas = new DrawingSurface(PaintChart)
        {
            Ref = _canvasRef,
            Width = 520f,
            Height = canvasH,
            Class = "w-full",
            Style = FormattableString.Invariant($"height: {canvasH:0}px;"),
        };

        var plotContainer = new Div
        {
            Ref = _chartRef,
            Class = "relative w-full overflow-hidden rounded-panel border border-border-subtle bg-surface-muted/25 cursor-ew-resize select-none",
            OnPointerDown = e =>
            {
                double nx = PointerNorm(e);
                double s = Start.HasValue ? ToNorm(Start.Value) : _start.Peek();
                double en = End.HasValue ? ToNorm(End.Value) : _end.Peek();
                _dragAnchorNorm = nx;
                _dragOrigStart = s;
                _dragOrigEnd = en;
                if (Math.Abs(nx - s) < 0.045) _dragMode = DragMode.Left;
                else if (Math.Abs(nx - en) < 0.045) _dragMode = DragMode.Right;
                else if (nx > s && nx < en) _dragMode = DragMode.Pan;
                else
                {
                    // Jump window centered on click
                    double half = (en - s) * 0.5;
                    double ns = Math.Clamp(nx - half, 0.0, 1.0 - (en - s));
                    double ne = ns + (en - s);
                    _start.Value = ns;
                    _end.Value = ne;
                    _dragMode = DragMode.Pan;
                    _dragOrigStart = ns;
                    _dragOrigEnd = ne;
                    OnValueChanged?.Invoke(FromNorm(ns), FromNorm(ne));
                }
            },
            OnPointerMove = e =>
            {
                if (_dragMode == DragMode.None) return;
                double nx = PointerNorm(e);
                double ns = _start.Peek();
                double ne = _end.Peek();
                if (_dragMode == DragMode.Left)
                {
                    ns = Math.Clamp(nx, 0.0, ne - minSpanNorm);
                }
                else if (_dragMode == DragMode.Right)
                {
                    ne = Math.Clamp(nx, ns + minSpanNorm, 1.0);
                }
                else if (_dragMode == DragMode.Pan)
                {
                    double delta = nx - _dragAnchorNorm;
                    double w = _dragOrigEnd - _dragOrigStart;
                    ns = Math.Clamp(_dragOrigStart + delta, 0.0, 1.0 - w);
                    ne = ns + w;
                }
                _start.Value = ns;
                _end.Value = ne;
                OnValueChanged?.Invoke(FromNorm(ns), FromNorm(ne));
            },
            OnPointerUp = _ =>
            {
                if (_dragMode != DragMode.None)
                {
                    _dragMode = DragMode.None;
                    OnValueCommitted?.Invoke(FromNorm(_start.Peek()), FromNorm(_end.Peek()));
                }
            },
            OnPointerLeave = _ =>
            {
                if (_dragMode != DragMode.None)
                {
                    _dragMode = DragMode.None;
                    OnValueCommitted?.Invoke(FromNorm(_start.Peek()), FromNorm(_end.Peek()));
                }
            },
            Children = [canvas],
        };
        plotContainer.Attributes["data-slot"] = "arc-window-range-track";

        var headerStats = new Div
        {
            Class = "flex flex-wrap items-center justify-between gap-2 text-xs tabular-nums",
            Children =
            [
                new Div
                {
                    Class = "flex items-center gap-2",
                    Children =
                    [
                        new UIText(Label) { Class = "text-sm font-semibold text-foreground" },
                        IsLive
                            ? new Span("LIVE") { Class = "rounded-pill bg-success-subtle px-2 py-0.5 text-[10px] font-bold text-success" }
                            : new Span("STATIC") { Class = "rounded-pill bg-surface-muted px-2 py-0.5 text-[10px] font-medium text-muted" },
                    ],
                },
                new Div
                {
                    Class = "flex items-center gap-3 text-secondary",
                    Children =
                    [
                        new UIText("Start " + FormatVal(startVal)) { Class = "font-medium" },
                        ShowSpan
                            ? new Span(FormattableString.Invariant($"Span {spanVal:0.#}h"))
                            {
                                Class = "rounded-pill bg-accent-subtle px-2 py-0.5 text-[11px] font-semibold text-accent",
                            }
                            : new Span(),
                        new UIText("End " + FormatVal(endVal)) { Class = "font-medium" },
                    ],
                },
            ],
        };

        return ArcSpecialParts.Style(
            new Div
            {
                Children =
                [
                    headerStats,
                    plotContainer,
                    new Div
                    {
                        Class = "flex items-center justify-between text-[11px] text-muted tabular-nums",
                        Children =
                        [
                            new UIText("Drag window edges to resize or inside to pan"),
                            new UIText(FormattableString.Invariant($"Window avg: {avgInside:0.#}")) { Class = "font-semibold text-foreground" },
                        ],
                    },
                ],
            },
            "arc-window-range",
            "flex w-full flex-col gap-3 rounded-surface border border-border bg-surface p-4 text-foreground shadow-resting",
            Class,
            Rest);
    }

    private void PaintChart(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        var tokens = ArcThemeManager.Tokens;
        var data = Data is { Count: >= 2 } ? Data : s_defaultData;
        double startNorm = Start.HasValue ? ToNorm(Start.Value) : _start.Peek();
        double endNorm = End.HasValue ? ToNorm(End.Value) : _end.Peek();
        if (endNorm < startNorm) (startNorm, endNorm) = (endNorm, startNorm);

        double minD = double.MaxValue, maxD = double.MinValue;
        for (int i = 0; i < data.Count; i++)
        {
            if (data[i] < minD) minD = data[i];
            if (data[i] > maxD) maxD = data[i];
        }
        double rangeD = Math.Max(1.0, maxD - minD);

        float padT = 14f, padB = 10f;
        float plotH = MathF.Max(20f, rect.Height - padT - padB);
        float winL = (float)startNorm * rect.Width;
        float winR = (float)endNorm * rect.Width;

        var linePb = new PathBuilder();
        var areaPb = new PathBuilder();
        areaPb.MoveTo(0f, padT + plotH);

        Point lastPt = default;
        for (int i = 0; i < data.Count; i++)
        {
            float x = rect.Width * (i / (float)(data.Count - 1));
            float y = padT + plotH * (1f - (float)((data[i] - minD) / rangeD));
            var pt = new Point(x, y);
            if (i == 0) linePb.MoveTo(pt);
            else linePb.LineTo(pt);
            areaPb.LineTo(pt);
            lastPt = pt;
        }
        areaPb.LineTo(rect.Width, padT + plotH);
        areaPb.Close();

        var linePath = linePb.ToPath();
        var areaPath = areaPb.ToPath();

        dc.FillPath(areaPath, ArcSpecialParts.WithAlpha(tokens.BorderStrong, 0.14f));
        dc.StrokePath(linePath, ArcSpecialParts.WithAlpha(tokens.TextMuted, 0.55f), s_dimStroke);

        dc.Save();
        dc.ClipRect(new Rect(winL, 0f, MathF.Max(1f, winR - winL), rect.Height));
        dc.FillPath(areaPath, ArcSpecialParts.WithAlpha(tokens.Accent, 0.22f));
        dc.StrokePath(linePath, tokens.Accent, s_lineStroke);
        dc.Restore();

        var frameRect = new Rect(winL, 4f, MathF.Max(8f, winR - winL), rect.Height - 8f);
        dc.StrokeRoundRect(new RoundRect(frameRect, 8f), tokens.Accent, s_frameStroke);
        dc.FillRoundRect(new RoundRect(new Rect(winL - 3f, rect.Height * 0.5f - 14f, 6f, 28f), 3f), tokens.Accent);
        dc.FillRoundRect(new RoundRect(new Rect(winR - 3f, rect.Height * 0.5f - 14f, 6f, 28f), 3f), tokens.Accent);

        if (IsLive)
        {
            float pulse = 0.5f + 0.5f * MathF.Sin((float)_pulsePhase);
            ArcSpecialParts.DrawCircle(dc, lastPt.X - 4f, lastPt.Y, 4f + pulse * 4f, ArcSpecialParts.WithAlpha(tokens.Success, 0.28f * (1f - pulse * 0.5f)));
            ArcSpecialParts.DrawCircle(dc, lastPt.X - 4f, lastPt.Y, 3.2f, tokens.Success);
        }
    }
}
