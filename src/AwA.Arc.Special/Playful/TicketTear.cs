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

/// <summary>
/// Event ticket with a perforated tear-off stub: drag the stub downward or right to rip the perforation
/// hole by hole, release early to spring back, or tear cleanly to drop and spin the stub away.
/// </summary>
public sealed partial class TicketTear : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_ripStroke = new(1.5f, StrokeCap.Round);

    private readonly State<bool> _torn = new(false);
    private readonly State<bool> _dragging = new(false);
    private readonly State<int> _dragStep = new(0);
    private readonly Ref<Element> _stubRef = new();
    private readonly Ref<Element> _perfRef = new();

    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private double _tearProgress;
    private double _tearVel;
    private double _tearTarget;
    private double _dragStartX;
    private double _dragStartY;

    public string EventTitle { get; set; } = "Arc Design Systems Summit";
    public string EventDate { get; set; } = "OCT 24 · 19:30";
    public string Venue { get; set; } = "Nordic Hall, Stage A";
    public string Seat { get; set; } = "ROW 04 · SEAT 12";
    public string StubCode { get; set; } = "ADMIT ONE · #4092";
    public string Label { get; set; } = "Event ticket";
    public bool? IsTorn { get; set; }
    public Action? OnTorn { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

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

    private void InvalidatePerf() => (_perfRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

    private void EnsureTimer()
    {
        if (_timer is not null || !IsMounted || Root?.Clock is not { } clock) return;
        _lastClock = clock.Now;
        _hasLastClock = true;

        void ScheduleNext() => _timer = clock.Schedule(FrameInterval, OnFrame);

        void OnFrame()
        {
            _timer = null;
            if (!IsMounted || Root?.Clock is not { } clk) return;
            double dt = _hasLastClock ? (clk.Now - _lastClock).TotalSeconds : FrameDtSec;
            _lastClock = clk.Now;
            _hasLastClock = true;
            if (dt <= 0.0001 || dt > 0.1) dt = FrameDtSec;

            bool moving = ArcSpecialParts.StepSpring(ref _tearProgress, ref _tearVel, _tearTarget, dt, ArcMotionPresets.Snappy);
            InvalidatePerf();
            if (moving) ScheduleNext();
        }

        ScheduleNext();
    }

    public void Tear()
    {
        if (IsTorn ?? _torn.Peek()) return;
        _torn.Value = true;
        _tearTarget = 1.0;
        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full) EnsureTimer();
        else
        {
            _tearProgress = 1.0;
            InvalidatePerf();
        }
        OnTorn?.Invoke();
    }

    public void Reset()
    {
        StopTimer();
        _torn.Value = false;
        _dragging.Value = false;
        _tearProgress = 0.0;
        _tearTarget = 0.0;
        _tearVel = 0.0;
        _dragStep.Value = 0;
        InvalidatePerf();
    }

    protected override Node Build()
    {
        bool torn = IsTorn ?? _torn.Value;
        bool dragging = _dragging.Value;
        _ = _dragStep.Value;
        double prog = torn ? 1.0 : (dragging ? Math.Clamp(_tearProgress, 0.0, 1.0) : 0.0);

        const float perfW = 16f;
        const float ticketH = 144f;

        var perfCanvas = new DrawingSurface(PaintPerforation)
        {
            Ref = _perfRef,
            Width = perfW,
            Height = ticketH,
            Class = "shrink-0",
            Style = FormattableString.Invariant($"width: {perfW:0}px; height: {ticketH:0}px;"),
        };

        double dropY = prog * 36.0;
        double dropX = prog * 18.0;
        double rotDeg = prog * 16.0;
        double stubOpacity = torn ? 0.25 : 1.0;

        var stub = new Div
        {
            Ref = _stubRef,
            TabIndex = 0,
            Class = ArcSpecialParts.Cn(
                "flex w-36 shrink-0 flex-col justify-between rounded-r-panel border border-l-0 border-border bg-accent p-3.5 text-accent-foreground select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring",
                dragging ? "" : "transition-all duration-300",
                torn ? "pointer-events-none" : "cursor-grab"),
            Style = FormattableString.Invariant(
                $"height: {ticketH:0}px; transform: translate({dropX:0.#}px, {dropY:0.#}px) rotate({rotDeg:0.#}deg); opacity: {stubOpacity:0.##};"),
            OnPointerDown = e =>
            {
                if (torn) return;
                _dragging.Value = true;
                _dragStartX = e.Position.X;
                _dragStartY = e.Position.Y;
            },
            OnPointerMove = e =>
            {
                if (!_dragging.Peek() || torn) return;
                double dist = Math.Max(0.0, (e.Position.Y - _dragStartY) * 0.8 + (e.Position.X - _dragStartX) * 0.6);
                _tearProgress = Math.Clamp(dist / 90.0, 0.0, 1.0);
                _tearTarget = _tearProgress;
                InvalidatePerf();
                int step = (int)Math.Round(_tearProgress * 20.0);
                if (step != _dragStep.Peek()) _dragStep.Value = step;
                if (_tearProgress >= 0.72)
                {
                    _dragging.Value = false;
                    Tear();
                }
            },
            OnPointerUp = _ =>
            {
                if (!_dragging.Peek()) return;
                _dragging.Value = false;
                if (_tearProgress >= 0.55) Tear();
                else
                {
                    _tearTarget = 0.0;
                    EnsureTimer();
                }
            },
            OnKeyDown = e =>
            {
                if (string.Equals(e.Key, "Enter", StringComparison.Ordinal) || string.Equals(e.Key, " ", StringComparison.Ordinal))
                {
                    e.PreventDefault();
                    Tear();
                }
            },
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between",
                    Children =
                    [
                        new UIText("STUB") { Class = "text-[10px] font-bold tracking-widest opacity-80" },
                        ArcSpecialParts.Glyph(ArcIcons.Sparkles, "size-3.5 opacity-90"),
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children =
                    [
                        new UIText(StubCode) { Class = "text-xs font-bold tracking-wide" },
                        new UIText(torn ? "Torn off" : "Drag to tear") { Class = "text-[10px] opacity-80" },
                    ],
                },
            ],
        };
        stub.Attributes["role"] = "button";
        stub.Attributes["aria-label"] = "Tear ticket stub";
        stub.Attributes["data-slot"] = "arc-ticket-tear-stub";
        stub.Attributes["data-dragging"] = dragging ? "true" : "false";

        var mainBody = new Div
        {
            Class = "flex flex-1 flex-col justify-between rounded-l-panel border border-r-0 border-border bg-surface-raised p-4",
            Style = FormattableString.Invariant($"height: {ticketH:0}px;"),
            Children =
            [
                new Div
                {
                    Class = "flex items-center justify-between gap-2",
                    Children =
                    [
                        new Span(EventDate) { Class = "rounded-pill bg-accent-subtle px-2 py-0.5 text-[10px] font-semibold text-accent" },
                        new UIText(torn ? "ADMITTED" : "VALID")
                        {
                            Class = ArcSpecialParts.Cn("text-[10px] font-bold tracking-wider", torn ? "text-success" : "text-muted"),
                        },
                    ],
                },
                new Div
                {
                    Class = "flex flex-col gap-0.5",
                    Children =
                    [
                        new UIText(EventTitle) { Class = "text-sm font-bold text-foreground" },
                        new UIText(Venue) { Class = "text-xs text-secondary" },
                    ],
                },
                new UIText(Seat) { Class = "text-[11px] font-mono font-semibold tracking-wider text-muted" },
            ],
        };

        var actionBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1.5 rounded-control border border-border bg-surface px-3 py-1.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => { if (torn) Reset(); else Tear(); },
            Children =
            [
                ArcSpecialParts.Glyph(torn ? ArcIcons.RotateCcw : ArcIcons.Zap, "size-3.5 text-accent"),
                new UIText(torn ? "Restore ticket" : "Tear stub"),
            ],
        };
        actionBtn.Attributes["type"] = "button";
        actionBtn.Attributes["data-slot"] = "arc-ticket-tear-action";

        return ArcSpecialParts.Style(
            new Div
            {
                Children =
                [
                    new Div
                    {
                        Class = "flex w-full items-stretch",
                        Children = [mainBody, perfCanvas, stub],
                    },
                    new Div
                    {
                        Class = "flex items-center justify-between gap-2 pt-1",
                        Children =
                        [
                            new UIText(torn ? "Ticket torn — entry validated." : "Drag the accent stub down or right along the perforation.")
                            {
                                Class = "text-xs text-muted",
                            },
                            actionBtn,
                        ],
                    },
                ],
            },
            "arc-ticket-tear",
            "flex w-full max-w-lg flex-col gap-3 rounded-surface border border-border bg-surface p-4 text-foreground shadow-resting",
            Class,
            Rest);
    }

    private void PaintPerforation(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var rect = ctx.ContentBox;
        var tokens = ArcThemeManager.Tokens;
        bool torn = IsTorn ?? _torn.Peek();
        double prog = torn ? Math.Max(0.85, _tearProgress) : Math.Clamp(_tearProgress, 0.0, 1.0);

        float cx = rect.Width * 0.5f;
        ArcSpecialParts.DrawCircle(dc, cx, 0f, 7f, tokens.Background);
        ArcSpecialParts.DrawCircle(dc, cx, rect.Height, 7f, tokens.Background);

        int holes = 11;
        for (int i = 0; i < holes; i++)
        {
            float frac = (i + 0.5f) / holes;
            float y = 14f + frac * (rect.Height - 28f);
            bool ripped = frac <= prog;
            if (ripped)
            {
                dc.DrawLine(new Point(cx - 2f, y - 2.5f), new Point(cx + 2f, y + 2.5f), tokens.BorderStrong, s_ripStroke);
            }
            else
            {
                ArcSpecialParts.DrawCircle(dc, cx, y, 2.2f, tokens.BorderStrong);
            }
        }
    }
}
