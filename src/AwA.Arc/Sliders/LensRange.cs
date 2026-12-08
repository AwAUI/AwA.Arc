using System;
using System.Collections.Generic;
using System.Globalization;
using AwAUI;
using AwAUI.Graphics;
using AwAUI.Platform;
using AwAUI.UI;
using UIButton = AwAUI.UI.Button;
using UIText = AwAUI.UI.Text;

namespace AwA.Arc;

/// <summary>Magnetic preset detent for <see cref="LensRange"/>.</summary>
public sealed record LensRangePreset(string Label, double Start, double End);

/// <summary>
/// Dual-thumb range input on a fine tick scale that magnifies like a dock under each thumb,
/// with floating value bubbles that fuse into one pill when close and optional magnetic preset detents.
/// </summary>
public sealed partial class LensRange : Component
{
    private readonly State<double?> _internalStart = new((double?)null);
    private readonly State<double?> _internalEnd = new((double?)null);
    private readonly State<int> _activeThumb = new(0); // 0 = none, 1 = start, 2 = end
    private readonly Ref<Element> _surfaceRef = new();
    private long _dragPointerId = -1;

    /// <summary>Optional header label.</summary>
    public string? Label { get; set; } = "Range";

    /// <summary>Minimum scale value (default 0).</summary>
    public double Min { get; set; }

    /// <summary>Maximum scale value (default 100).</summary>
    public double Max { get; set; } = 100.0;

    /// <summary>Step increment (default 1).</summary>
    public double Step { get; set; } = 1.0;

    /// <summary>Controlled start value of the range.</summary>
    public double? RangeStart { get; set; }

    /// <summary>Controlled end value of the range.</summary>
    public double? RangeEnd { get; set; }

    /// <summary>Default start value in uncontrolled mode (default 25).</summary>
    public double DefaultStart { get; set; } = 25.0;

    /// <summary>Default end value in uncontrolled mode (default 75).</summary>
    public double DefaultEnd { get; set; } = 75.0;

    /// <summary>Invoked when either bound of the range changes.</summary>
    public Action<double, double>? RangeChanged { get; set; }

    /// <summary>Optional magnetic preset range chips displayed below the scale.</summary>
    public IReadOnlyList<LensRangePreset>? Presets { get; set; }

    /// <summary>Optional value formatter for floating bubbles and readout.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Number of ticks rendered along the dock scale (default 41).</summary>
    public int TickCount { get; set; } = 41;

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount()
    {
        _dragPointerId = -1;
    }

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        double min = double.IsFinite(Min) ? Min : 0.0;
        double max = double.IsFinite(Max) && Max > min ? Max : min + 100.0;
        double step = double.IsFinite(Step) && Step > 0 ? Step : 1.0;

        double rawStart = RangeStart ?? _internalStart.Value ?? DefaultStart;
        double rawEnd = RangeEnd ?? _internalEnd.Value ?? DefaultEnd;
        double start = Snap(Math.Clamp(rawStart, min, max), min, max, step);
        double end = Snap(Math.Clamp(rawEnd, min, max), min, max, step);
        if (start > end) (start, end) = (end, start);

        double fStart = (start - min) / (max - min);
        double fEnd = (end - min) / (max - min);
        bool fused = (fEnd - fStart) < 0.16;
        int draggingThumb = Disabled ? 0 : _activeThumb.Value;

        string startText = Format(start);
        string endText = Format(end);

        int ticks = Math.Clamp(TickCount, 11, 81);
        Color accent = tokens.Accent;
        Color trackColor = tokens.BorderStrong;
        Color mutedTick = tokens.ControlTrack;
        Color thumbFill = tokens.ControlThumb;
        Color thumbBorder = tokens.BorderStrong;

        var surface = new PaintSurface((dc, bounds) =>
            DrawLensScale(dc, bounds, (float)fStart, (float)fEnd, ticks, draggingThumb, accent, trackColor, mutedTick, thumbFill, thumbBorder))
        {
            Ref = _surfaceRef,
            Height = 56f,
            Class = ArcParts.Cn("block w-full h-[56px] select-none touch-none", Disabled ? "opacity-50" : "cursor-pointer"),
            OnPointerDown = e =>
            {
                if (!Disabled) BeginDrag(e, fStart, fEnd, min, max, step, start, end);
            },
            OnPointerMove = e =>
            {
                if (!Disabled && _dragPointerId == e.PointerId)
                {
                    MoveDrag(e, min, max, step, start, end);
                }
            },
            OnPointerUp = e => EndDrag(e),
            OnPointerCancel = e => EndDrag(e),
        };
        surface.Attributes["data-slot"] = "arc-lens-range-surface";

        // Floating bubbles (fused into one pill when thumbs are near)
        var bubbleLayerChildren = new NodeList(2);
        if (fused)
        {
            double midPct = ((fStart + fEnd) * 0.5) * 100.0;
            var fusedPill = new Div
            {
                Class = "pointer-events-none absolute top-0 rounded-pill bg-foreground px-2.5 py-0.5 text-[11px] font-semibold tabular-nums text-surface shadow-raised whitespace-nowrap",
                Style = FormattableString.Invariant($"left: {Math.Clamp(midPct, 12.0, 88.0):0.##}%; transform: translateX(-50%);"),
                Children = [new UIText(startText + " – " + endText)],
            };
            fusedPill.Attributes["data-slot"] = "arc-lens-range-fused-bubble";
            bubbleLayerChildren.Add(fusedPill);
        }
        else
        {
            var startBubble = new Div
            {
                Class = ArcParts.Cn(
                    "pointer-events-none absolute top-0 rounded-pill px-2 py-0.5 text-[11px] font-semibold tabular-nums shadow-resting whitespace-nowrap",
                    draggingThumb == 1 ? "bg-accent text-accent-foreground" : "bg-surface-raised border border-border text-foreground"),
                Style = FormattableString.Invariant($"left: {Math.Clamp(fStart * 100.0, 6.0, 94.0):0.##}%; transform: translateX(-50%);"),
                Children = [new UIText(startText)],
            };
            startBubble.Attributes["data-slot"] = "arc-lens-range-start-bubble";

            var endBubble = new Div
            {
                Class = ArcParts.Cn(
                    "pointer-events-none absolute top-0 rounded-pill px-2 py-0.5 text-[11px] font-semibold tabular-nums shadow-resting whitespace-nowrap",
                    draggingThumb == 2 ? "bg-accent text-accent-foreground" : "bg-surface-raised border border-border text-foreground"),
                Style = FormattableString.Invariant($"left: {Math.Clamp(fEnd * 100.0, 6.0, 94.0):0.##}%; transform: translateX(-50%);"),
                Children = [new UIText(endText)],
            };
            endBubble.Attributes["data-slot"] = "arc-lens-range-end-bubble";

            bubbleLayerChildren.Add(startBubble);
            bubbleLayerChildren.Add(endBubble);
        }

        // Keyboard-accessible hidden/overlay thumb buttons
        var startThumbBtn = new UIButton
        {
            Role = Role.Slider,
            Disabled = Disabled,
            Class = "absolute top-1/2 size-6 -translate-x-1/2 -translate-y-1/2 rounded-pill bg-transparent outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
            Style = FormattableString.Invariant($"left: {fStart * 100.0:0.##}%;"),
            OnKeyDown = e => HandleThumbKey(e, isStart: true, start, end, min, max, step),
        };
        startThumbBtn.Attributes["type"] = "button";
        startThumbBtn.Attributes["aria-label"] = "Minimum range value";
        startThumbBtn.Attributes["aria-valuemin"] = min.ToString("R", CultureInfo.InvariantCulture);
        startThumbBtn.Attributes["aria-valuemax"] = end.ToString("R", CultureInfo.InvariantCulture);
        startThumbBtn.Attributes["aria-valuenow"] = start.ToString("R", CultureInfo.InvariantCulture);
        startThumbBtn.Attributes["data-slot"] = "arc-lens-range-start-thumb";

        var endThumbBtn = new UIButton
        {
            Role = Role.Slider,
            Disabled = Disabled,
            Class = "absolute top-1/2 size-6 -translate-x-1/2 -translate-y-1/2 rounded-pill bg-transparent outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
            Style = FormattableString.Invariant($"left: {fEnd * 100.0:0.##}%;"),
            OnKeyDown = e => HandleThumbKey(e, isStart: false, start, end, min, max, step),
        };
        endThumbBtn.Attributes["type"] = "button";
        endThumbBtn.Attributes["aria-label"] = "Maximum range value";
        endThumbBtn.Attributes["aria-valuemin"] = start.ToString("R", CultureInfo.InvariantCulture);
        endThumbBtn.Attributes["aria-valuemax"] = max.ToString("R", CultureInfo.InvariantCulture);
        endThumbBtn.Attributes["aria-valuenow"] = end.ToString("R", CultureInfo.InvariantCulture);
        endThumbBtn.Attributes["data-slot"] = "arc-lens-range-end-thumb";

        var children = new NodeList(4);
        if (!string.IsNullOrEmpty(Label))
        {
            children.Add(new Div
            {
                Class = "flex items-center justify-between gap-2",
                Children =
                [
                    new UIText(Label) { Class = "text-xs font-medium text-foreground" },
                    new UIText(startText + " – " + endText) { Class = "text-xs font-semibold tabular-nums text-secondary" },
                ],
            });
        }

        children.Add(new Div { Class = "relative h-6 w-full", Children = bubbleLayerChildren });
        children.Add(new Div
        {
            Class = "relative w-full",
            Children = [surface, startThumbBtn, endThumbBtn],
        });

        if (Presets is { Count: > 0 })
        {
            var presetNodes = new NodeList(Presets.Count);
            for (int i = 0; i < Presets.Count; i++)
            {
                var preset = Presets[i];
                bool active = Math.Abs(start - preset.Start) < 1e-6 && Math.Abs(end - preset.End) < 1e-6;
                var p = preset;
                var btn = new UIButton(preset.Label)
                {
                    Disabled = Disabled,
                    Class = ArcParts.Cn(
                        "inline-flex h-7 items-center rounded-pill border px-2.5 text-xs font-medium transition-colors cursor-pointer outline-none focus-visible:ring-2 focus-visible:ring-focus-ring disabled:opacity-40",
                        active
                            ? "border-accent bg-accent-subtle text-accent"
                            : "border-border bg-surface text-secondary hover:border-border-strong hover:text-foreground"),
                    OnClick = _ => CommitRange(Math.Clamp(p.Start, min, max), Math.Clamp(p.End, min, max)),
                };
                btn.Attributes["type"] = "button";
                btn.Attributes["data-slot"] = "arc-lens-range-preset";
                presetNodes.Add(btn);
            }
            children.Add(new Div { Class = "flex flex-wrap items-center gap-1.5 pt-1", Children = presetNodes });
        }

        var root = ArcParts.Style(
            new Div { Children = children },
            "arc-lens-range",
            "flex w-full flex-col gap-1.5 rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
        root.Attributes["data-fused"] = fused ? "true" : "false";
        root.Attributes["data-dragging"] = draggingThumb != 0 ? "true" : "false";
        return root;
    }

    private string Format(double v) => ValueFormatter is not null
        ? ValueFormatter(v)
        : v.ToString("0.##", CultureInfo.InvariantCulture);

    private void BeginDrag(PointerEvent e, double fStart, double fEnd, double min, double max, double step, double start, double end)
    {
        if (e.Button != PointerButtons.Left && e.PointerType == PointerType.Mouse) return;
        if (!TryFraction(e, out double frac)) return;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        _dragPointerId = e.PointerId;
        int thumb = Math.Abs(frac - fStart) <= Math.Abs(frac - fEnd) ? 1 : 2;
        _activeThumb.Value = thumb;
        ApplyThumb(thumb, frac, min, max, step, start, end);
    }

    private void MoveDrag(PointerEvent e, double min, double max, double step, double start, double end)
    {
        if (!TryFraction(e, out double frac)) return;
        ApplyThumb(_activeThumb.Peek(), frac, min, max, step, start, end);
    }

    private void EndDrag(PointerEvent e)
    {
        if (_dragPointerId != e.PointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        _dragPointerId = -1;
        _activeThumb.Value = 0;
    }

    private void ApplyThumb(int thumb, double frac, double min, double max, double step, double start, double end)
    {
        double val = Snap(min + Math.Clamp(frac, 0.0, 1.0) * (max - min), min, max, step);
        if (thumb == 1)
        {
            CommitRange(Math.Min(val, end), end);
        }
        else if (thumb == 2)
        {
            CommitRange(start, Math.Max(val, start));
        }
    }

    private void HandleThumbKey(KeyEvent e, bool isStart, double start, double end, double min, double max, double step)
    {
        double delta = e.Key switch
        {
            "ArrowLeft" or "ArrowDown" => -step,
            "ArrowRight" or "ArrowUp" => step,
            "PageDown" => -step * 10,
            "PageUp" => step * 10,
            _ => 0,
        };
        if (e.Key == "Home")
        {
            e.PreventDefault();
            if (isStart) CommitRange(min, end);
            else CommitRange(start, start);
            return;
        }
        if (e.Key == "End")
        {
            e.PreventDefault();
            if (isStart) CommitRange(end, end);
            else CommitRange(start, max);
            return;
        }
        if (delta == 0) return;
        e.PreventDefault();
        if (isStart)
        {
            CommitRange(Math.Clamp(start + delta, min, end), end);
        }
        else
        {
            CommitRange(start, Math.Clamp(end + delta, start, max));
        }
    }

    private void CommitRange(double nextStart, double nextEnd)
    {
        if (nextStart > nextEnd) (nextStart, nextEnd) = (nextEnd, nextStart);
        if (RangeStart is null) _internalStart.Value = nextStart;
        if (RangeEnd is null) _internalEnd.Value = nextEnd;
        RangeChanged?.Invoke(nextStart, nextEnd);
    }

    private bool TryFraction(PointerEvent e, out double fraction)
    {
        if (_surfaceRef.Current is { IsAttached: true } el)
        {
            var rect = el.GetBoundingClientRect();
            float usable = MathF.Max(1f, rect.Width - 24f);
            fraction = Math.Clamp((e.Position.X - (rect.X + 12f)) / usable, 0.0, 1.0);
            return true;
        }
        fraction = 0;
        return false;
    }

    private static double Snap(double v, double min, double max, double step)
    {
        double steps = Math.Round((v - min) / step);
        return Math.Clamp(min + steps * step, min, max);
    }

    private static void DrawLensScale(
        DrawingContext dc,
        Rect bounds,
        float fStart,
        float fEnd,
        int tickCount,
        int draggingThumb,
        Color accent,
        Color trackColor,
        Color mutedTick,
        Color thumbFill,
        Color thumbBorder)
    {
        if (bounds.Width <= 24f || bounds.Height <= 8f) return;

        float pad = 12f;
        float left = bounds.X + pad;
        float width = bounds.Width - pad * 2f;
        float baselineY = bounds.Y + bounds.Height * 0.65f;

        // Dock-magnified tick scale
        for (int i = 0; i < tickCount; i++)
        {
            float t = tickCount > 1 ? (float)i / (tickCount - 1) : 0f;
            float x = left + t * width;
            bool inside = t >= fStart - 0.001f && t <= fEnd + 0.001f;

            // Gaussian dock magnification around both thumbs
            float d1 = MathF.Abs(t - fStart);
            float d2 = MathF.Abs(t - fEnd);
            float d = MathF.Min(d1, d2);
            float lens = MathF.Exp(-(d * d) / 0.0035f);
            bool major = (i % 5 == 0);
            float baseH = major ? 12f : 7f;
            float h = baseH + lens * 14f;

            var color = inside ? accent : (major ? trackColor : mutedTick);
            float w = inside || lens > 0.35f ? 2f : 1.25f;
            dc.FillRoundRect(new RoundRect(new Rect(x - w * 0.5f, baselineY - h, w, h), 1f), color);
        }

        // Active range bar along baseline
        float xStart = left + fStart * width;
        float xEnd = left + fEnd * width;
        dc.FillRoundRect(new RoundRect(new Rect(left, baselineY + 3f, width, 3f), 1.5f), mutedTick);
        dc.FillRoundRect(new RoundRect(new Rect(xStart, baselineY + 3f, MathF.Max(2f, xEnd - xStart), 3f), 1.5f), accent);

        // Thumbs
        DrawThumb(dc, new Point(xStart, baselineY + 4.5f), draggingThumb == 1, accent, thumbFill, thumbBorder);
        DrawThumb(dc, new Point(xEnd, baselineY + 4.5f), draggingThumb == 2, accent, thumbFill, thumbBorder);
    }

    private static void DrawThumb(DrawingContext dc, Point center, bool active, Color accent, Color fill, Color border)
    {
        float r = active ? 9.5f : 8f;
        dc.FillCircle(center, r, fill);
        dc.StrokeRoundRect(
            new RoundRect(new Rect(center.X - r, center.Y - r, r * 2f, r * 2f), r),
            active ? accent : border,
            new Stroke(active ? 2f : 1.5f));
        dc.FillCircle(center, 2.5f, accent);
    }
}
