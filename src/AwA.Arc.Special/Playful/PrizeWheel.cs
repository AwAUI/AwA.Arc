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

/// <summary>One weighted slice of a <see cref="PrizeWheel"/>.</summary>
public sealed record PrizeWheelSegment(
    string Id,
    string Label,
    string Code,
    double Weight = 1.0,
    string? Description = null,
    Color? Color = null);

/// <summary>
/// Interactive prize wheel with weighted slices, rim pegs, a flexible ticker flapper,
/// smooth momentum spin-and-settle physics, reward code card, and odds breakdown.
/// </summary>
public sealed partial class PrizeWheel : Component
{
    private const double FrameDtSec = 1.0 / 60.0;
    private static readonly TimeSpan FrameInterval = TimeSpan.FromMilliseconds(16);
    private static readonly Stroke s_rimStroke = new(3f);
    private static readonly Stroke s_dividerStroke = new(1.2f);
    private static readonly Stroke s_flapperStroke = new(1.5f, StrokeCap.Round, StrokeJoin.Round);

    private static readonly IReadOnlyList<PrizeWheelSegment> s_defaultSegments =
    [
        new("pro-month", "1 Month Pro", "ARC-PRO30", 1.5, "Full access to Arc Pro templates and charts."),
        new("20-off", "20% Off", "SAVE20", 3.0, "Apply to any annual team seat."),
        new("sticker-pack", "Sticker Pack", "STICKERS", 2.5, "Die-cut holographic Arc sticker sheet."),
        new("free-seat", "Bonus Seat", "TEAM-PLUS", 1.0, "One extra collaborator seat for 6 months."),
        new("10-off", "10% Off", "ARC10", 4.0, "Valid on your next invoice."),
        new("early-access", "Beta Pass", "BETA-VIP", 2.0, "Early access to upcoming motion primitives."),
    ];

    private readonly State<bool> _spinning = new(false);
    private readonly State<int> _resultIndex = new(-1);
    private readonly State<bool> _copied = new(false);
    private readonly Ref<Element> _wheelRef = new();

    private IDisposable? _timer;
    private TimeSpan _lastClock;
    private bool _hasLastClock;
    private double _angleRad;
    private double _startAngleRad;
    private double _targetAngleRad;
    private double _elapsedSec;
    private double _durationSec = 4.2;
    private double _flapperKick;
    private int _lastPegIndex = -1;
    private int _pendingWinner = -1;
    private uint _rngState = 0x517CC1B7u;

    public string Title { get; set; } = "Spin to unlock a perk";
    public string Description { get; set; } = "Every spin lands on a weighted slice with a claimable reward code.";
    public string SpinText { get; set; } = "Spin";
    public string SpinAgainText { get; set; } = "Spin again";
    public IReadOnlyList<PrizeWheelSegment>? Segments { get; set; }
    public TimeSpan Duration { get; set; } = TimeSpan.FromSeconds(4.2);
    public int Turns { get; set; } = 5;
    public bool SizesByWeight { get; set; } = true;
    public bool IsOddsVisible { get; set; } = true;
    public Action<int, PrizeWheelSegment>? OnSpinCompleted { get; set; }
    public Action<PrizeWheelSegment>? OnCodeCopied { get; set; }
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

    private double NextRandom01()
    {
        _rngState ^= _rngState << 13;
        _rngState ^= _rngState >> 17;
        _rngState ^= _rngState << 5;
        return (_rngState & 0x00FFFFFFu) / (double)0x01000000u;
    }

    public void Spin()
    {
        if (_spinning.Peek()) return;
        var segs = Segments is { Count: > 0 } ? Segments : s_defaultSegments;
        double totalWeight = 0.0;
        for (int i = 0; i < segs.Count; i++) totalWeight += Math.Max(0.1, segs[i].Weight);

        double pick = NextRandom01() * totalWeight;
        int winner = segs.Count - 1;
        double acc = 0.0;
        for (int i = 0; i < segs.Count; i++)
        {
            acc += Math.Max(0.1, segs[i].Weight);
            if (pick <= acc) { winner = i; break; }
        }
        SpinTo(winner);
    }

    public void SpinTo(int winnerIndex)
    {
        var segs = Segments is { Count: > 0 } ? Segments : s_defaultSegments;
        int winner = Math.Clamp(winnerIndex, 0, segs.Count - 1);
        var spans = ComputeSliceSpans(segs, SizesByWeight);
        double sliceMid = spans[winner].Start + spans[winner].Sweep * (0.35 + NextRandom01() * 0.3);

        // Pointer sits at -PI/2 (top). We want (_angleRad + sliceMid) mod 2PI == -PI/2
        double desiredMod = (-Math.PI * 0.5 - sliceMid) % (Math.PI * 2.0);
        if (desiredMod < 0) desiredMod += Math.PI * 2.0;
        double currentMod = _angleRad % (Math.PI * 2.0);
        if (currentMod < 0) currentMod += Math.PI * 2.0;
        double delta = desiredMod - currentMod;
        if (delta < 0) delta += Math.PI * 2.0;

        int turns = Math.Max(2, Turns);
        _startAngleRad = _angleRad;
        _targetAngleRad = _angleRad + turns * Math.PI * 2.0 + delta;
        _elapsedSec = 0.0;
        _durationSec = Math.Max(0.8, Duration.TotalSeconds);
        _pendingWinner = winner;
        _copied.Value = false;

        if (ArcThemeManager.Peek().MotionLevel != ArcMotionLevel.Full)
        {
            _angleRad = _targetAngleRad;
            _spinning.Value = false;
            _resultIndex.Value = winner;
            OnSpinCompleted?.Invoke(winner, segs[winner]);
            return;
        }

        _spinning.Value = true;
        EnsureTimer();
    }

    private void InvalidateWheel() => (_wheelRef.Current as DrawingSurfaceElement)?.InvalidatePaint();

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

            _elapsedSec += dt;
            double u = Math.Clamp(_elapsedSec / _durationSec, 0.0, 1.0);
            double eased = 1.0 - Math.Pow(1.0 - u, 4.2);
            _angleRad = _startAngleRad + (_targetAngleRad - _startAngleRad) * eased;

            var segs = Segments is { Count: > 0 } ? Segments : s_defaultSegments;
            int peg = (int)Math.Floor((_angleRad / (Math.PI * 2.0)) * segs.Count);
            if (peg != _lastPegIndex)
            {
                _lastPegIndex = peg;
                _flapperKick = 1.0;
            }
            _flapperKick *= Math.Exp(-14.0 * dt);

            InvalidateWheel();

            if (u >= 1.0)
            {
                _angleRad = _targetAngleRad;
                _flapperKick = 0.0;
                _spinning.Value = false;
                if (_pendingWinner >= 0 && _pendingWinner < segs.Count)
                {
                    _resultIndex.Value = _pendingWinner;
                    OnSpinCompleted?.Invoke(_pendingWinner, segs[_pendingWinner]);
                }
                InvalidateWheel();
                return;
            }
            ScheduleNext();
        }

        ScheduleNext();
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var segs = Segments is { Count: > 0 } ? Segments : s_defaultSegments;
        bool spinning = _spinning.Value;
        int resIdx = _resultIndex.Value;
        bool copied = _copied.Value;

        double totalWeight = 0.0;
        for (int i = 0; i < segs.Count; i++) totalWeight += Math.Max(0.1, segs[i].Weight);

        const float wheelSize = 248f;
        const float cx = wheelSize * 0.5f;
        const float cy = wheelSize * 0.5f + 6f;

        var wheelCanvas = new DrawingSurface(PaintWheel)
        {
            Ref = _wheelRef,
            Width = wheelSize,
            Height = wheelSize + 12f,
            Style = FormattableString.Invariant($"width: {wheelSize:0}px; height: {wheelSize + 12f:0}px;"),
        };

        var hubBtn = new UIButton
        {
            Class = ArcSpecialParts.Cn(
                "absolute flex size-12 items-center justify-center rounded-pill bg-accent text-[11px] font-bold text-accent-foreground shadow-raised transition-transform",
                spinning ? "opacity-75 cursor-wait" : "hover:scale-105 cursor-pointer"),
            Style = FormattableString.Invariant($"left: {cx - 24f:0.#}px; top: {cy - 24f:0.#}px;"),
            OnClick = _ => Spin(),
            Children = [new UIText(spinning ? "..." : SpinText)],
        };
        hubBtn.Attributes["type"] = "button";
        hubBtn.Attributes["data-slot"] = "arc-prize-wheel-spin";

        var wheelStage = new Div
        {
            Class = "relative shrink-0 select-none",
            Style = FormattableString.Invariant($"width: {wheelSize:0}px; height: {wheelSize + 12f:0}px;"),
            Children = [wheelCanvas, hubBtn],
        };

        var rightNodes = new NodeList(4);
        if (resIdx >= 0 && resIdx < segs.Count && !spinning)
        {
            var won = segs[resIdx];
            var copyBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1.5 rounded-control bg-accent px-3 py-1.5 text-xs font-semibold text-accent-foreground hover:opacity-90 cursor-pointer",
                OnClick = _ =>
                {
                    _copied.Value = true;
                    OnCodeCopied?.Invoke(won);
                },
                Children =
                [
                    ArcSpecialParts.Glyph(copied ? ArcIcons.Check : ArcIcons.Copy, "size-3.5"),
                    new UIText(copied ? "Copied" : won.Code),
                ],
            };
            copyBtn.Attributes["type"] = "button";
            copyBtn.Attributes["data-slot"] = "arc-prize-wheel-copy";

            var againBtn = new UIButton
            {
                Class = "inline-flex items-center gap-1 rounded-control border border-border bg-surface px-2.5 py-1.5 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
                OnClick = _ => Spin(),
                Children = [ArcSpecialParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText(SpinAgainText)],
            };
            againBtn.Attributes["type"] = "button";

            rightNodes.Add(new Div
            {
                Class = "flex flex-col gap-2 rounded-panel border border-accent/40 bg-accent-subtle/40 p-3.5",
                Children =
                [
                    new Div
                    {
                        Class = "flex items-center gap-1.5 text-xs font-semibold text-accent",
                        Children = [ArcSpecialParts.Glyph(ArcIcons.Sparkles, "size-3.5"), new UIText("You won " + won.Label)],
                    },
                    new UIText(won.Description ?? "Claim your code at checkout.") { Class = "text-xs text-secondary" },
                    new Div { Class = "flex flex-wrap items-center gap-2 pt-1", Children = [copyBtn, againBtn] },
                ],
            });
        }
        else
        {
            rightNodes.Add(new Div
            {
                Class = "flex flex-col gap-1",
                Children =
                [
                    new UIText(Title) { Class = "text-sm font-semibold text-foreground" },
                    new UIText(spinning ? "Spinning..." : Description) { Class = "text-xs text-secondary" },
                ],
            });
        }

        if (IsOddsVisible)
        {
            var oddsRows = new NodeList(segs.Count);
            for (int i = 0; i < segs.Count; i++)
            {
                var s = segs[i];
                double pct = Math.Max(0.1, s.Weight) / totalWeight * 100.0;
                var dotCol = ArcSpecialParts.SeriesColor(tokens, i, s.Color);
                oddsRows.Add(new Div
                {
                    Key = s.Id,
                    Class = ArcSpecialParts.Cn(
                        "flex items-center justify-between gap-2 rounded-control px-2 py-1 text-xs",
                        i == resIdx && !spinning ? "bg-surface-muted font-semibold text-foreground" : "text-secondary"),
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-2",
                            Children =
                            [
                                new Span { Class = "size-2.5 rounded-pill", Style = "background: " + ArcSpecialParts.CssColor(dotCol) + ";" },
                                new UIText(s.Label),
                            ],
                        },
                        new UIText(FormattableString.Invariant($"{pct:0.#}%")) { Class = "tabular-nums text-[11px] text-muted" },
                    ],
                });
            }
            rightNodes.Add(new Div
            {
                Class = "flex flex-col gap-0.5 rounded-panel border border-border-subtle bg-surface-raised p-2",
                Children = oddsRows,
            });
        }

        return ArcSpecialParts.Style(
            new Div
            {
                Children =
                [
                    wheelStage,
                    new Div { Class = "flex flex-1 min-w-[220px] flex-col gap-3", Children = rightNodes },
                ],
            },
            "arc-prize-wheel",
            "flex w-full flex-wrap items-center gap-6 rounded-surface border border-border bg-surface p-5 text-foreground shadow-resting",
            Class,
            Rest);
    }

    private void PaintWheel(DrawingSurfacePaintContext ctx)
    {
        var dc = ctx.DrawingContext;
        var tokens = ArcThemeManager.Tokens;
        var segs = Segments is { Count: > 0 } ? Segments : s_defaultSegments;
        bool spinning = _spinning.Peek();
        int resIdx = _resultIndex.Peek();
        var spans = ComputeSliceSpans(segs, SizesByWeight);

        const float wheelSize = 248f;
        const float cx = wheelSize * 0.5f;
        const float cy = wheelSize * 0.5f + 6f;
        const float radius = 104f;

        ArcSpecialParts.DrawCircle(dc, cx, cy, radius + 6f, tokens.SurfaceMuted);
        ArcSpecialParts.StrokeCircle(dc, cx, cy, radius + 6f, tokens.Border, s_rimStroke);

        for (int i = 0; i < segs.Count; i++)
        {
            double a0 = _angleRad + spans[i].Start;
            double sweep = spans[i].Sweep;
            var col = ArcSpecialParts.SeriesColor(tokens, i, segs[i].Color);
            bool isWon = !spinning && i == resIdx;
            var sliceCol = isWon ? col : ArcSpecialParts.WithAlpha(col, tokens.IsDark ? 0.82f : 0.88f);

            var pb = new PathBuilder();
            pb.MoveTo(cx, cy);
            int steps = Math.Max(6, (int)Math.Ceiling(sweep / (Math.PI * 2.0) * 48));
            for (int s = 0; s <= steps; s++)
            {
                double a = a0 + sweep * (s / (double)steps);
                pb.LineTo(cx + (float)Math.Cos(a) * radius, cy + (float)Math.Sin(a) * radius);
            }
            pb.Close();
            dc.FillPath(pb.ToPath(), sliceCol);
            dc.StrokePath(pb.ToPath(), tokens.Surface, s_dividerStroke);

            float px = cx + (float)Math.Cos(a0) * (radius - 4f);
            float py = cy + (float)Math.Sin(a0) * (radius - 4f);
            ArcSpecialParts.DrawCircle(dc, px, py, 3f, tokens.SurfaceRaised);
            ArcSpecialParts.StrokeCircle(dc, px, py, 3f, tokens.BorderStrong, s_dividerStroke);
        }

        ArcSpecialParts.DrawCircle(dc, cx, cy, 26f, tokens.SurfaceRaised);
        ArcSpecialParts.StrokeCircle(dc, cx, cy, 26f, tokens.BorderStrong, s_rimStroke);

        float bend = (float)(_flapperKick * 8.0);
        var ptr = new PathBuilder();
        ptr.MoveTo(cx - 8f, 4f);
        ptr.LineTo(cx + 8f, 4f);
        ptr.LineTo(cx - bend, 28f);
        ptr.Close();
        dc.FillPath(ptr.ToPath(), tokens.Foreground);
        dc.StrokePath(ptr.ToPath(), tokens.Surface, s_flapperStroke);
    }

    private static (double Start, double Sweep)[] ComputeSliceSpans(IReadOnlyList<PrizeWheelSegment> segs, bool byWeight)
    {
        var result = new (double Start, double Sweep)[segs.Count];
        double total = 0.0;
        for (int i = 0; i < segs.Count; i++) total += byWeight ? Math.Max(0.1, segs[i].Weight) : 1.0;
        double cur = 0.0;
        for (int i = 0; i < segs.Count; i++)
        {
            double w = byWeight ? Math.Max(0.1, segs[i].Weight) : 1.0;
            double sweep = (w / total) * Math.PI * 2.0;
            result[i] = (cur, sweep);
            cur += sweep;
        }
        return result;
    }
}
