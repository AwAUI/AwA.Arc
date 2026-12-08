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

/// <summary>Live phase of an energy <see cref="ChargeSession"/>.</summary>
public enum ChargeSessionState
{
    Charging,
    Tapering,
    Complete,
    Paused,
}

/// <summary>
/// Live EV/battery charging card with an animated radial energy ring, tapering power curve, adjustable target limit
/// presets, energy added readout, estimated time to limit, and running session cost.
/// </summary>
public sealed partial class ChargeSession : Component
{
    private static readonly double[] LimitPresets = [60, 80, 90, 100];

    private readonly Ref<Element> _ringRef = new();
    private readonly State<int> _displayPct = new(28);
    private readonly State<double> _limit = new(80);
    private readonly State<bool> _paused = new(false);
    private IDisposable? _timer;
    private double _charge = 28.0;
    private double _flowPhase;
    private ChargeSessionState _lastState = ChargeSessionState.Charging;

    public string Title { get; set; } = "Bay 6 rapid point";
    public string Location { get; set; } = "Lantern Quay depot, 180 kW";
    public double CapacityKwh { get; set; } = 82.0;
    public double MaxPowerKw { get; set; } = 180.0;
    public double StartCharge { get; set; } = 28.0;
    public double Limit { get; set; } = 80.0;
    public double TaperAt { get; set; } = 55.0;
    public decimal RatePerKwh { get; set; } = 0.39m;
    public string CurrencySymbol { get; set; } = "$";
    public double Speed { get; set; } = 1.0;
    public Action<ChargeSessionState>? OnStateChanged { get; set; }
    public Action<double>? OnLimitChanged { get; set; }
    public string? Class { get; set; }
    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnMount()
    {
        _charge = Math.Clamp(StartCharge, 0.0, 100.0);
        _displayPct.Value = (int)Math.Round(_charge);
        _limit.Value = Math.Clamp(Limit, 20.0, 100.0);
        if (ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full)
        {
            ScheduleTick();
        }
    }

    protected override void OnUnmount()
    {
        _timer?.Dispose();
        _timer = null;
    }

    private void ScheduleTick()
    {
        _timer?.Dispose();
        _timer = Root?.Clock?.Schedule(TimeSpan.FromMilliseconds(33), OnTick);
    }

    private double ComputePowerKw(double chargePct, bool paused, double lim)
    {
        if (paused || chargePct >= lim) return 0.0;
        if (chargePct <= TaperAt) return MaxPowerKw;
        double span = Math.Max(5.0, 100.0 - TaperAt);
        double frac = Math.Clamp((chargePct - TaperAt) / span, 0.0, 1.0);
        return Math.Max(MaxPowerKw * 0.14, MaxPowerKw * (1.0 - 0.78 * frac));
    }

    private ChargeSessionState ComputeState(double chargePct, bool paused, double lim)
    {
        if (chargePct >= lim - 0.05) return ChargeSessionState.Complete;
        if (paused) return ChargeSessionState.Paused;
        return chargePct >= TaperAt ? ChargeSessionState.Tapering : ChargeSessionState.Charging;
    }

    private void OnTick()
    {
        _timer = null;
        if (!IsMounted) return;

        double lim = _limit.Peek();
        bool paused = _paused.Peek();
        if (!paused && _charge < lim)
        {
            double kw = ComputePowerKw(_charge, false, lim);
            double pctPerSec = (kw / Math.Max(1.0, CapacityKwh)) * 1.45 * Math.Clamp(Speed, 0.25, 4.0);
            _charge = Math.Min(lim, _charge + pctPerSec * 0.033);
            _flowPhase = (_flowPhase + 0.033 * (1.0 + kw / Math.Max(1.0, MaxPowerKw))) % 1.0;
        }

        var nextState = ComputeState(_charge, paused, lim);
        if (nextState != _lastState)
        {
            _lastState = nextState;
            OnStateChanged?.Invoke(nextState);
        }

        int roundedPct = (int)Math.Round(_charge);
        if (roundedPct != _displayPct.Peek())
        {
            _displayPct.Value = roundedPct;
        }
        (_ringRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        if (!paused && _charge < lim && ArcThemeManager.Peek().MotionLevel == ArcMotionLevel.Full) ScheduleTick();
    }

    private void SetLimit(double nextLim)
    {
        double clamped = Math.Clamp(nextLim, 20.0, 100.0);
        _limit.Value = clamped;
        OnLimitChanged?.Invoke(clamped);
        if (!_paused.Peek() && _charge < clamped) ScheduleTick();
    }

    private void TogglePause()
    {
        bool next = !_paused.Peek();
        _paused.Value = next;
        if (!next && _charge < _limit.Peek()) ScheduleTick();
    }

    private void RestartSession()
    {
        _charge = Math.Clamp(StartCharge, 0.0, 100.0);
        _paused.Value = false;
        _displayPct.Value = (int)Math.Round(_charge);
        (_ringRef.Current as DrawingSurfaceElement)?.InvalidatePaint();
        ScheduleTick();
    }

    protected override Node Build()
    {
        _ = _displayPct.Value;
        double lim = _limit.Value;
        bool paused = _paused.Value;
        double charge = Math.Clamp(_charge, 0.0, 100.0);
        double powerKw = ComputePowerKw(charge, paused, lim);
        var state = ComputeState(charge, paused, lim);
        double addedKwh = Math.Max(0.0, (charge - StartCharge) / 100.0 * CapacityKwh);
        decimal cost = (decimal)addedKwh * RatePerKwh;
        double remKwh = Math.Max(0.0, (lim - charge) / 100.0 * CapacityKwh);
        double minsLeft = powerKw > 0.1 ? (remKwh / powerKw) * 60.0 : 0.0;

        string stateText = state switch
        {
            ChargeSessionState.Complete => "Limit reached",
            ChargeSessionState.Tapering => "Tapering",
            ChargeSessionState.Paused => "Paused",
            _ => "Fast charging",
        };
        string badgeClass = state switch
        {
            ChargeSessionState.Complete => "border-success/40 bg-success-subtle text-success",
            ChargeSessionState.Tapering => "border-warning/40 bg-warning-subtle text-warning",
            ChargeSessionState.Paused => "border-border bg-surface-muted text-secondary",
            _ => "border-accent/40 bg-accent-subtle text-accent",
        };

        var ringSurface = new DrawingSurface(ctx =>
        {
            double curLim = _limit.Peek();
            bool curPaused = _paused.Peek();
            double curCharge = Math.Clamp(_charge, 0.0, 100.0);
            var curState = ComputeState(curCharge, curPaused, curLim);
            DrawEnergyRing(ctx.DrawingContext, ctx.ContentBox, ArcThemeManager.Tokens, (float)(curCharge / 100.0), (float)(curLim / 100.0), (float)_flowPhase, curState);
        })
        {
            Ref = _ringRef,
            Width = 172f,
            Height = 172f,
            Style = "width: 172px; height: 172px;",
            Class = "block",
        };

        var ringOverlay = new Div
        {
            Class = "relative inline-flex items-center justify-center",
            Style = "width: 172px; height: 172px;",
            Children =
            [
                ringSurface,
                new Div
                {
                    Class = "pointer-events-none absolute inset-0 flex flex-col items-center justify-center text-center",
                    Children =
                    [
                        new UIText(FormattableString.Invariant($"{charge:0}%")) { Class = "text-2xl font-bold tabular-nums text-foreground" },
                        new UIText(FormattableString.Invariant($"{powerKw:0} kW")) { Class = "text-xs font-semibold tabular-nums text-accent" },
                        new UIText(state == ChargeSessionState.Complete ? "Done" : FormattableString.Invariant($"{Math.Ceiling(minsLeft):0} min left"))
                        {
                            Class = "text-[11px] text-muted mt-0.5 tabular-nums",
                        },
                    ],
                },
            ],
        };

        var limitRow = new Div { Class = "inline-flex items-center rounded-pill border border-border bg-surface-muted p-0.5 gap-0.5" };
        for (int i = 0; i < LimitPresets.Length; i++)
        {
            double preset = LimitPresets[i];
            bool active = Math.Abs(lim - preset) < 1.0;
            var btn = new UIButton
            {
                Class = ArcSpecialParts.Cn(
                    "rounded-pill px-2 py-0.5 text-[11px] font-medium border-0 cursor-pointer tabular-nums",
                    active ? "bg-surface text-foreground shadow-resting" : "bg-transparent text-secondary hover:text-foreground"),
                OnClick = _ => SetLimit(preset),
                Children = [new UIText(FormattableString.Invariant($"{preset:0}%"))],
            };
            btn.Attributes["type"] = "button";
            btn.Attributes["data-slot"] = FormattableString.Invariant($"arc-charge-session-limit-{preset:0}");
            limitRow.Children.Add(btn);
        }

        var pauseBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => TogglePause(),
            Children = [ArcSpecialParts.Glyph(paused ? ArcIcons.Play : ArcIcons.Pause, "size-3.5"), new UIText(paused ? "Resume" : "Pause")],
        };
        pauseBtn.Attributes["type"] = "button";
        pauseBtn.Attributes["data-slot"] = "arc-charge-session-pause";

        var resetBtn = new UIButton
        {
            Class = "inline-flex items-center gap-1 rounded-pill border border-border bg-surface-raised px-2.5 py-1 text-xs font-medium text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => RestartSession(),
            Children = [ArcSpecialParts.Glyph(ArcIcons.RotateCcw, "size-3.5"), new UIText("Restart")],
        };
        resetBtn.Attributes["type"] = "button";
        resetBtn.Attributes["data-slot"] = "arc-charge-session-restart";

        var root = new Div
        {
            Children =
            [
                new Div
                {
                    Class = "flex items-start justify-between gap-2",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex flex-col min-w-0",
                            Children =
                            [
                                new Div
                                {
                                    Class = "flex items-center gap-1.5",
                                    Children =
                                    [
                                        ArcSpecialParts.Glyph(ArcIcons.Battery, "size-4 text-success"),
                                        new UIText(Title) { Class = "text-sm font-semibold text-foreground truncate" },
                                    ],
                                },
                                new UIText(Location) { Class = "text-xs text-secondary truncate" },
                            ],
                        },
                        new Span(stateText) { Class = ArcSpecialParts.Cn("rounded-pill border px-2.5 py-0.5 text-[11px] font-semibold shrink-0", badgeClass) },
                    ],
                },
                new Div { Class = "flex justify-center py-1", Children = [ringOverlay] },
                new Div
                {
                    Class = "grid grid-cols-2 gap-2",
                    Children =
                    [
                        MakeStat("Added", FormattableString.Invariant($"+{addedKwh:0.0} kWh")),
                        MakeStat("Cost", FormattableString.Invariant($"{CurrencySymbol}{cost:0.00}")),
                    ],
                },
                new Div
                {
                    Class = "flex flex-wrap items-center justify-between gap-2 border-t border-border-subtle pt-3",
                    Children =
                    [
                        new Div
                        {
                            Class = "flex items-center gap-1.5",
                            Children = [new UIText("Limit") { Class = "text-xs text-muted" }, limitRow],
                        },
                        new Div { Class = "flex items-center gap-1.5", Children = [pauseBtn, resetBtn] },
                    ],
                },
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-charge-session",
            "flex flex-col gap-3.5 rounded-surface border border-border bg-surface p-5 shadow-resting max-w-sm",
            Class,
            Rest);
    }

    private static Div MakeStat(string label, string val)
        => new()
        {
            Class = "flex flex-col rounded-control border border-border-subtle bg-surface-muted/50 px-3 py-2",
            Children =
            [
                new UIText(label) { Class = "text-[11px] text-muted" },
                new UIText(val) { Class = "text-xs font-semibold tabular-nums text-foreground" },
            ],
        };

    private static void DrawEnergyRing(
        DrawingContext dc,
        Rect bounds,
        ArcDesignTokens tokens,
        float chargeFrac,
        float limitFrac,
        float flowPhase,
        ChargeSessionState state)
    {
        float cx = bounds.Center.X;
        float cy = bounds.Center.Y;
        float r = MathF.Min(bounds.Width, bounds.Height) * 0.41f;
        const double start = -Math.PI * 0.5;
        const double full = Math.PI * 2.0;

        Color activeCol = state switch
        {
            ChargeSessionState.Complete => tokens.Success,
            ChargeSessionState.Tapering => tokens.Warning,
            ChargeSessionState.Paused => tokens.TextMuted,
            _ => tokens.Success,
        };

        // Base track
        ArcSpecialParts.StrokeCircle(dc, cx, cy, r, tokens.ControlTrack, new Stroke(12f));

        // Charge progress arc with subtle outer glow
        if (chargeFrac > 0.005f)
        {
            var glowArc = ArcSpecialParts.BuildArcPath(cx, cy, r, start, full * chargeFrac, 56);
            dc.StrokePath(glowArc, ArcSpecialParts.WithAlpha(activeCol, 0.22f), new Stroke(18f, StrokeCap.Round));
            dc.StrokePath(glowArc, activeCol, new Stroke(12f, StrokeCap.Round));
        }

        // Flowing energy spark along active arc
        if (state is ChargeSessionState.Charging or ChargeSessionState.Tapering && chargeFrac > 0.05f)
        {
            double a = start + full * chargeFrac * flowPhase;
            float sx = cx + (float)Math.Cos(a) * r;
            float sy = cy + (float)Math.Sin(a) * r;
            ArcSpecialParts.DrawCircle(dc, sx, sy, 4f, tokens.Background);
        }

        // Target limit marker tick
        double limAng = start + full * limitFrac;
        float lx1 = cx + (float)Math.Cos(limAng) * (r - 9f);
        float ly1 = cy + (float)Math.Sin(limAng) * (r - 9f);
        float lx2 = cx + (float)Math.Cos(limAng) * (r + 9f);
        float ly2 = cy + (float)Math.Sin(limAng) * (r + 9f);
        dc.DrawLine(new Point(lx1, ly1), new Point(lx2, ly2), tokens.Foreground, new Stroke(2.4f, StrokeCap.Round));
    }
}
