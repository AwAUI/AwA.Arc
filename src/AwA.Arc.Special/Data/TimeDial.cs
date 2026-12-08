using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc.Special;

/// <summary>What kind of value a <see cref="TimeDial"/> selects.</summary>
public enum TimeDialMode
{
    Time,
    Duration,
}

/// <summary>
/// Rotary time and duration dial with radial tick ring, glowing sweep arc, draggable orbital knob,
/// multi-turn AM/PM crossover or bounded duration laps, and step controls.
/// </summary>
public sealed partial class TimeDial : Component
{
    private const double MinutesPerDay = 24.0 * 60.0;
    private const double MinutesPerHalfDay = 12.0 * 60.0;

    private readonly Ref<Element> _surfaceRef = new();
    private readonly State<TimeSpan> _value = new(new TimeSpan(9, 15, 0));

    private bool _dragging;
    private long _pointerId = -1;
    private double _lastAngleDeg;

    /// <summary>Optional controlled time or duration value.</summary>
    public TimeSpan? Value { get; set; }

    /// <summary>Selection mode: Time (12h per turn with AM/PM flip) or Duration (bounded laps).</summary>
    public TimeDialMode Mode { get; set; } = TimeDialMode.Time;

    /// <summary>Snap step increment (default 5 minutes).</summary>
    public TimeSpan Step { get; set; } = TimeSpan.FromMinutes(5);

    /// <summary>Large step for PageUp/PageDown (default 30 minutes).</summary>
    public TimeSpan LargeStep { get; set; } = TimeSpan.FromMinutes(30);

    /// <summary>Minimum duration in <see cref="TimeDialMode.Duration"/> mode (default 0).</summary>
    public TimeSpan Minimum { get; set; } = TimeSpan.Zero;

    /// <summary>Maximum duration in <see cref="TimeDialMode.Duration"/> mode (default 3 hours).</summary>
    public TimeSpan Maximum { get; set; } = TimeSpan.FromHours(3);

    /// <summary>Length of one full revolution in <see cref="TimeDialMode.Duration"/> mode (default 60 minutes).</summary>
    public TimeSpan TurnLength { get; set; } = TimeSpan.FromMinutes(60);

    /// <summary>Whether to display 24-hour time formatting in Time mode (default false).</summary>
    public bool Is24Hour { get; set; }

    /// <summary>Dial diameter in logical pixels (default 212).</summary>
    public float Size { get; set; } = 212f;

    /// <summary>Accessible name of the time dial.</summary>
    public string Label { get; set; } = "Time dial";

    /// <summary>AM designator label.</summary>
    public string AmText { get; set; } = "AM";

    /// <summary>PM designator label.</summary>
    public string PmText { get; set; } = "PM";

    /// <summary>Invoked continuously as the dial turns.</summary>
    public Action<TimeSpan>? OnValueChanged { get; set; }

    /// <summary>Invoked when a drag or keyboard/button step commits.</summary>
    public Action<TimeSpan>? OnValueCommitted { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override Node Build()
    {
        var current = Normalize(Value ?? _value.Value);
        double minutes = current.TotalMinutes;
        double turnMin = EffectiveTurnMinutes();
        double angleDeg = turnMin > 0.0 ? (minutes / turnMin) * 360.0 : 0.0;
        var (mainText, unitText) = FormatReadout(minutes);

        var tokens = ArcThemeManager.Tokens;
        float size = Math.Clamp(Size, 150f, 300f);

        var surface = new PaintSurface((dc, rect) => PaintDial(dc, rect, angleDeg, minutes, turnMin, tokens))
        {
            Ref = _surfaceRef,
            Width = size,
            Height = size,
            TabIndex = 0,
            AriaLabel = Label,
            Class = "block cursor-grab active:cursor-grabbing select-none outline-none focus-visible:ring-2 focus-visible:ring-focus-ring rounded-pill",
            Style = FormattableString.Invariant($"width:{size:0}px;height:{size:0}px;"),
            OnPointerDown = e => BeginDrag(e, minutes, turnMin),
            OnPointerMove = e => ContinueDrag(e, minutes, turnMin),
            OnPointerUp = e => EndDrag(e, current),
            OnPointerCancel = e => EndDrag(e, current),
            OnKeyDown = e => HandleKey(e, minutes),
        };
        surface.Attributes["data-slot"] = "arc-time-dial-canvas";

        var readout = new Div
        {
            Class = "pointer-events-none absolute inset-0 flex flex-col items-center justify-center text-center",
            Children = string.IsNullOrEmpty(unitText)
                ? [new UIText(mainText) { Class = "text-2xl font-semibold tracking-tight text-foreground tabular-nums" }]
                : [
                    new UIText(mainText) { Class = "text-2xl font-semibold tracking-tight text-foreground tabular-nums" },
                    new UIText(unitText) { Class = "text-xs font-semibold tracking-wider text-accent uppercase" },
                ],
        };
        readout.Attributes["data-slot"] = "arc-time-dial-readout";

        var dialBox = new Div
        {
            Class = "relative inline-flex items-center justify-center",
            Style = FormattableString.Invariant($"width:{size:0}px;height:{size:0}px;"),
            Children = [surface, readout],
        };

        // Controls row underneath dial
        var decBtn = new UIButton
        {
            AriaLabel = "Decrease time",
            Class = "inline-flex size-8 items-center justify-center rounded-pill border border-border bg-surface text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => CommitMinutes(minutes - EffectiveStepMinutes()),
            Children = [ArcSpecialParts.Glyph(ArcIcons.Minus, "size-3.5 pointer-events-none")],
        };
        decBtn.Attributes["type"] = "button";
        decBtn.Attributes["data-slot"] = "arc-time-dial-dec";

        var incBtn = new UIButton
        {
            AriaLabel = "Increase time",
            Class = "inline-flex size-8 items-center justify-center rounded-pill border border-border bg-surface text-foreground hover:bg-surface-muted cursor-pointer",
            OnClick = _ => CommitMinutes(minutes + EffectiveStepMinutes()),
            Children = [ArcSpecialParts.Glyph(ArcIcons.Plus, "size-3.5 pointer-events-none")],
        };
        incBtn.Attributes["type"] = "button";
        incBtn.Attributes["data-slot"] = "arc-time-dial-inc";

        var footerChildren = new NodeList { decBtn };
        if (Mode == TimeDialMode.Time && !Is24Hour)
        {
            bool isPm = WrapDay(minutes) >= MinutesPerHalfDay;
            var periodBtn = new UIButton
            {
                Class = "inline-flex h-8 items-center rounded-pill border border-border bg-surface px-3 text-xs font-semibold text-foreground hover:bg-surface-muted cursor-pointer tabular-nums",
                OnClick = _ => CommitMinutes(WrapDay(minutes + MinutesPerHalfDay)),
                Children = [new UIText(isPm ? PmText : AmText)],
            };
            periodBtn.Attributes["type"] = "button";
            periodBtn.Attributes["data-slot"] = "arc-time-dial-period";
            footerChildren.Add(periodBtn);
        }
        else
        {
            footerChildren.Add(new UIText(Mode == TimeDialMode.Time ? "24h clock" : "Duration")
            {
                Class = "text-xs font-medium text-muted px-2",
            });
        }
        footerChildren.Add(incBtn);

        var root = new Div
        {
            Role = Role.Region,
            AriaLabel = Label,
            Children =
            [
                dialBox,
                new Div { Class = "flex items-center justify-center gap-2.5", Children = footerChildren },
            ],
        };

        return ArcSpecialParts.Style(
            root,
            "arc-time-dial",
            "inline-flex flex-col items-center gap-3 rounded-surface border border-border bg-surface-raised p-5 text-foreground shadow-raised select-none",
            Class,
            Rest);
    }

    private void BeginDrag(PointerEvent e, double currentMinutes, double turnMin)
    {
        if (e.PointerType == PointerType.Mouse && e.Button != PointerButtons.Left) return;
        e.PreventDefault();
        _dragging = true;
        _pointerId = e.PointerId;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);

        double angle = AngleFromPointer(e);
        _lastAngleDeg = angle;
        double candidate = NearestForAngle(angle, currentMinutes, turnMin);
        SetMinutes(candidate, commit: false);
    }

    private void ContinueDrag(PointerEvent e, double currentMinutes, double turnMin)
    {
        if (!_dragging || e.PointerId != _pointerId) return;
        double angle = AngleFromPointer(e);
        double deltaDeg = ShortestTurn(_lastAngleDeg, angle);
        _lastAngleDeg = angle;
        double nextMinutes = currentMinutes + (deltaDeg / 360.0) * turnMin;
        SetMinutes(nextMinutes, commit: false);
    }

    private void EndDrag(PointerEvent e, TimeSpan current)
    {
        if (!_dragging || e.PointerId != _pointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        _dragging = false;
        _pointerId = -1;
        OnValueCommitted?.Invoke(current);
    }

    private void HandleKey(KeyEvent e, double minutes)
    {
        double step = EffectiveStepMinutes();
        double big = Math.Max(step, LargeStep.TotalMinutes);
        double delta = e.Key switch
        {
            "ArrowUp" or "ArrowRight" => step,
            "ArrowDown" or "ArrowLeft" => -step,
            "PageUp" => big,
            "PageDown" => -big,
            _ => 0.0,
        };
        if (delta == 0.0) return;
        e.PreventDefault();
        CommitMinutes(minutes + delta);
    }

    private void CommitMinutes(double rawMinutes)
    {
        SetMinutes(rawMinutes, commit: true);
    }

    private void SetMinutes(double rawMinutes, bool commit)
    {
        double step = EffectiveStepMinutes();
        double snapped = step > 0.0 ? Math.Round(rawMinutes / step) * step : rawMinutes;
        var normalized = Normalize(TimeSpan.FromMinutes(snapped));
        _value.Value = normalized;
        OnValueChanged?.Invoke(normalized);
        if (commit) OnValueCommitted?.Invoke(normalized);
    }

    private TimeSpan Normalize(TimeSpan raw)
    {
        if (Mode == TimeDialMode.Time)
        {
            return TimeSpan.FromMinutes(WrapDay(raw.TotalMinutes));
        }
        double min = Math.Max(0.0, Minimum.TotalMinutes);
        double max = Math.Max(min, Maximum.TotalMinutes);
        return TimeSpan.FromMinutes(Math.Clamp(raw.TotalMinutes, min, max));
    }

    private double EffectiveTurnMinutes()
        => Mode == TimeDialMode.Time ? MinutesPerHalfDay : Math.Max(1.0, TurnLength.TotalMinutes);

    private double EffectiveStepMinutes()
        => Math.Max(1.0, Step.TotalMinutes);

    private double NearestForAngle(double angleDeg, double currentMin, double turnMin)
    {
        double within = (angleDeg / 360.0) * turnMin;
        double laps = Math.Round((currentMin - within) / turnMin);
        double candidate = within + laps * turnMin;
        if (Mode == TimeDialMode.Time) return WrapDay(candidate);
        double min = Math.Max(0.0, Minimum.TotalMinutes);
        double max = Math.Max(min, Maximum.TotalMinutes);
        return Math.Clamp(candidate, min, max);
    }

    private (string Main, string Unit) FormatReadout(double minutes)
    {
        long total = (long)Math.Round(minutes);
        if (Mode == TimeDialMode.Time)
        {
            total = (long)WrapDay(total);
            long hr = total / 60;
            long mn = total % 60;
            if (Is24Hour)
            {
                return (FormattableString.Invariant($"{hr:00}:{mn:00}"), "");
            }
            long shown = hr % 12 == 0 ? 12 : hr % 12;
            return (FormattableString.Invariant($"{shown}:{mn:00}"), hr < 12 ? AmText : PmText);
        }
        if (total < 60) return (total.ToString(CultureInfo.InvariantCulture), "min");
        return (FormattableString.Invariant($"{total / 60}:{total % 60:00}"), "hr");
    }

    private double AngleFromPointer(PointerEvent e)
    {
        var el = _surfaceRef.Current ?? e.CurrentTarget;
        if (el is null) return 0.0;
        var b = el.BoundingRect;
        if (!b.IsFinite || b.Width <= 0f) b = el.GetBoundingClientRect();
        double cx = b.Left + b.Width * 0.5;
        double cy = b.Top + b.Height * 0.5;
        double deg = Math.Atan2(e.Position.X - cx, cy - e.Position.Y) * 180.0 / Math.PI;
        return deg < 0.0 ? deg + 360.0 : deg;
    }

    private static double ShortestTurn(double fromDeg, double toDeg)
    {
        double delta = (toDeg - fromDeg) % 360.0;
        if (delta > 180.0) delta -= 360.0;
        else if (delta <= -180.0) delta += 360.0;
        return delta;
    }

    private static double WrapDay(double minutes)
    {
        double w = minutes % MinutesPerDay;
        return w < 0.0 ? w + MinutesPerDay : w;
    }

    private static void PaintDial(DrawingContext dc, Rect rect, double angleDeg, double minutes, double turnMin, ArcDesignTokens tokens)
    {
        float side = MathF.Min(rect.Width, rect.Height);
        if (side <= 20f) return;
        float cx = rect.Center.X;
        float cy = rect.Center.Y;
        float trackR = side * 0.41f;
        float tickOuter = side * 0.46f;

        // Subtle dial face
        ArcSpecialParts.DrawCircle(dc, cx, cy, side * 0.48f, tokens.Surface);
        ArcSpecialParts.StrokeCircle(dc, cx, cy, side * 0.48f, tokens.Border, new Stroke(1f));

        // 60 radial ticks (major every 5)
        for (int i = 0; i < 60; i++)
        {
            double a = -Math.PI * 0.5 + (i / 60.0) * Math.PI * 2.0;
            bool major = i % 5 == 0;
            bool quarter = i % 15 == 0;
            float rIn = tickOuter - (quarter ? 9f : major ? 6f : 3.5f);
            var p0 = new Point(cx + (float)Math.Cos(a) * rIn, cy + (float)Math.Sin(a) * rIn);
            var p1 = new Point(cx + (float)Math.Cos(a) * tickOuter, cy + (float)Math.Sin(a) * tickOuter);
            Color tickCol = quarter ? tokens.Foreground : major ? tokens.TextSecondary : ArcSpecialParts.WithAlpha(tokens.TextMuted, 0.55f);
            dc.DrawLine(p0, p1, tickCol, new Stroke(quarter ? 2f : major ? 1.4f : 1f, StrokeCap.Round));
        }

        // Base track ring
        ArcSpecialParts.StrokeCircle(dc, cx, cy, trackR, tokens.ControlTrack, new Stroke(8f, StrokeCap.Round));

        // Progress arc from 12 o'clock
        double frac = turnMin > 0.0 ? (minutes % turnMin) / turnMin : 0.0;
        if (minutes > 0.0 && Math.Abs(frac) < 1e-6) frac = 1.0;
        double sweepRad = Math.Clamp(frac, 0.0, 1.0) * Math.PI * 2.0;
        if (sweepRad > 0.01)
        {
            var arc = ArcSpecialParts.BuildArcPath(cx, cy, trackR, -Math.PI * 0.5, sweepRad, 56);
            dc.StrokePath(arc, tokens.Accent, new Stroke(8f, StrokeCap.Round));
        }

        // Orbital draggable knob
        double knobRad = (-90.0 + angleDeg) * (Math.PI / 180.0);
        float kx = cx + (float)Math.Cos(knobRad) * trackR;
        float ky = cy + (float)Math.Sin(knobRad) * trackR;

        ArcSpecialParts.DrawCircle(dc, kx, ky, 13f, ArcSpecialParts.WithAlpha(tokens.Accent, 0.22f));
        ArcSpecialParts.DrawCircle(dc, kx, ky, 8.5f, tokens.ControlThumb);
        ArcSpecialParts.StrokeCircle(dc, kx, ky, 8.5f, tokens.Accent, new Stroke(2.4f));
    }
}
