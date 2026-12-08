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

/// <summary>
/// Dual-thumb range slider integrated directly beneath a binned distribution histogram
/// rendered on <see cref="PaintSurface"/>, highlighting bars inside the active range.
/// </summary>
public sealed partial class RangeHistogramSlider : Component
{
    private readonly State<double?> _internalLower = new((double?)null);
    private readonly State<double?> _internalUpper = new((double?)null);
    private readonly State<int> _draggingThumb = new(0);
    private readonly Ref<Element> _railRef = new();
    private long _dragPointerId = -1;

    /// <summary>Raw numeric observations binned into the histogram.</summary>
    public IReadOnlyList<double> Data { get; set; } = Array.Empty<double>();

    /// <summary>Optional heading label.</summary>
    public string? Label { get; set; }

    /// <summary>Explicit lower domain bound. Computed from <see cref="Data"/> when null.</summary>
    public double? Min { get; set; }

    /// <summary>Explicit upper domain bound. Computed from <see cref="Data"/> when null.</summary>
    public double? Max { get; set; }

    /// <summary>Step increment (default 1).</summary>
    public double Step { get; set; } = 1.0;

    /// <summary>Number of histogram bins (default 24).</summary>
    public int Bins { get; set; } = 24;

    /// <summary>Controlled lower selected value.</summary>
    public double? LowerValue { get; set; }

    /// <summary>Controlled upper selected value.</summary>
    public double? UpperValue { get; set; }

    /// <summary>Initial uncontrolled lower value.</summary>
    public double? DefaultLowerValue { get; set; }

    /// <summary>Initial uncontrolled upper value.</summary>
    public double? DefaultUpperValue { get; set; }

    /// <summary>Invoked when the selected range changes.</summary>
    public Action<double, double>? RangeChanged { get; set; }

    /// <summary>Optional value formatter for min/max readouts.</summary>
    public Func<double, string>? ValueFormatter { get; set; }

    /// <summary>Height of the histogram chart area in logical pixels (default 72).</summary>
    public float HistogramHeight { get; set; } = 72f;

    /// <summary>Disables interaction.</summary>
    public bool Disabled { get; set; }

    /// <summary>Additional Tailwind classes merged onto the root container.</summary>
    public string? Class { get; set; }

    [CaptureUnmatchedAttributes] public AttributeDictionary? Rest { get; set; }

    protected override void OnUnmount() => _dragPointerId = -1;

    protected override Node Build()
    {
        var tokens = ArcThemeManager.Tokens;
        var data = Data ?? Array.Empty<double>();
        ComputeDomain(data, out double min, out double max);
        double step = double.IsFinite(Step) && Step > 0 ? Step : 1.0;

        double defaultLo = DefaultLowerValue ?? (min + (max - min) * 0.2);
        double defaultHi = DefaultUpperValue ?? (min + (max - min) * 0.8);
        double lower = Snap(Math.Clamp(LowerValue ?? _internalLower.Value ?? defaultLo, min, max), min, max, step);
        double upper = Snap(Math.Clamp(UpperValue ?? _internalUpper.Value ?? defaultHi, min, max), min, max, step);
        if (lower > upper) (lower, upper) = (upper, lower);

        int binCount = Math.Clamp(Bins, 4, 64);
        var counts = BuildHistogram(data, min, max, binCount, out int maxCount);
        int selectedCount = CountInRange(data, lower, upper);

        double fLo = max > min ? (lower - min) / (max - min) : 0.0;
        double fHi = max > min ? (upper - min) / (max - min) : 1.0;
        float chartH = MathF.Max(40f, HistogramHeight);
        float totalH = chartH + 28f;
        int activeThumb = Disabled ? 0 : _draggingThumb.Value;

        Color accent = tokens.Accent;
        Color inactiveBar = tokens.ControlTrack;
        Color track = tokens.BorderStrong;
        Color thumbFill = tokens.ControlThumb;

        var surface = new PaintSurface((dc, bounds) =>
            DrawHistogramAndRail(dc, bounds, chartH, counts, maxCount, (float)fLo, (float)fHi, activeThumb, accent, inactiveBar, track, thumbFill))
        {
            Ref = _railRef,
            Height = totalH,
            Class = ArcParts.Cn("block w-full select-none touch-none", Disabled ? "opacity-50" : "cursor-pointer"),
            Style = FormattableString.Invariant($"height: {totalH:0.##}px;"),
            OnPointerDown = e =>
            {
                if (!Disabled) BeginDrag(e, fLo, fHi, min, max, step, lower, upper);
            },
            OnPointerMove = e =>
            {
                if (!Disabled && _dragPointerId == e.PointerId) MoveDrag(e, min, max, step, lower, upper);
            },
            OnPointerUp = e => EndDrag(e),
            OnPointerCancel = e => EndDrag(e),
        };
        surface.Attributes["data-slot"] = "arc-range-histogram-surface";

        var loThumb = new UIButton
        {
            Role = Role.Slider,
            Disabled = Disabled,
            Class = "absolute size-6 -translate-x-1/2 -translate-y-1/2 rounded-pill bg-transparent outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
            Style = FormattableString.Invariant($"left: {fLo * 100.0:0.##}%; top: {chartH + 12f:0.##}px;"),
            OnKeyDown = e => HandleKey(e, isLower: true, lower, upper, min, max, step),
        };
        loThumb.Attributes["type"] = "button";
        loThumb.Attributes["aria-label"] = "Minimum filter value";
        loThumb.Attributes["aria-valuemin"] = min.ToString("R", CultureInfo.InvariantCulture);
        loThumb.Attributes["aria-valuemax"] = upper.ToString("R", CultureInfo.InvariantCulture);
        loThumb.Attributes["aria-valuenow"] = lower.ToString("R", CultureInfo.InvariantCulture);
        loThumb.Attributes["data-slot"] = "arc-range-histogram-lower";

        var hiThumb = new UIButton
        {
            Role = Role.Slider,
            Disabled = Disabled,
            Class = "absolute size-6 -translate-x-1/2 -translate-y-1/2 rounded-pill bg-transparent outline-none focus-visible:ring-2 focus-visible:ring-focus-ring cursor-pointer",
            Style = FormattableString.Invariant($"left: {fHi * 100.0:0.##}%; top: {chartH + 12f:0.##}px;"),
            OnKeyDown = e => HandleKey(e, isLower: false, lower, upper, min, max, step),
        };
        hiThumb.Attributes["type"] = "button";
        hiThumb.Attributes["aria-label"] = "Maximum filter value";
        hiThumb.Attributes["aria-valuemin"] = lower.ToString("R", CultureInfo.InvariantCulture);
        hiThumb.Attributes["aria-valuemax"] = max.ToString("R", CultureInfo.InvariantCulture);
        hiThumb.Attributes["aria-valuenow"] = upper.ToString("R", CultureInfo.InvariantCulture);
        hiThumb.Attributes["data-slot"] = "arc-range-histogram-upper";

        var children = new NodeList(3);
        if (!string.IsNullOrEmpty(Label) || data.Count > 0)
        {
            children.Add(new Div
            {
                Class = "flex items-center justify-between gap-2",
                Children =
                [
                    new UIText(Label ?? "Distribution") { Class = "text-xs font-medium text-foreground" },
                    new UIText(string.Format(CultureInfo.InvariantCulture, "{0} / {1} items", selectedCount, data.Count))
                    {
                        Class = "text-[11px] font-medium tabular-nums text-secondary",
                    },
                ],
            });
        }

        children.Add(new Div
        {
            Class = "relative w-full",
            Children = [surface, loThumb, hiThumb],
        });

        children.Add(new Div
        {
            Class = "flex items-center justify-between text-xs font-semibold tabular-nums text-foreground",
            Children =
            [
                new UIText(Format(lower)),
                new UIText(Format(upper)),
            ],
        });

        var root = ArcParts.Style(
            new Div { Children = children },
            "arc-range-histogram-slider",
            "flex w-full flex-col gap-2 rounded-panel border border-border bg-surface p-4 shadow-resting",
            Class,
            Rest);
        root.Attributes["data-selected-count"] = selectedCount.ToString(CultureInfo.InvariantCulture);
        return root;
    }

    private string Format(double v) => ValueFormatter is not null
        ? ValueFormatter(v)
        : v.ToString("0.##", CultureInfo.InvariantCulture);

    private void ComputeDomain(IReadOnlyList<double> data, out double min, out double max)
    {
        double lo = double.PositiveInfinity;
        double hi = double.NegativeInfinity;
        for (int i = 0; i < data.Count; i++)
        {
            double v = data[i];
            if (!double.IsFinite(v)) continue;
            if (v < lo) lo = v;
            if (v > hi) hi = v;
        }
        min = Min ?? (double.IsFinite(lo) ? lo : 0.0);
        max = Max ?? (double.IsFinite(hi) ? hi : 100.0);
        if (max <= min) max = min + 100.0;
    }

    private static int[] BuildHistogram(IReadOnlyList<double> data, double min, double max, int binCount, out int maxCount)
    {
        var counts = new int[binCount];
        maxCount = 0;
        double span = max - min;
        for (int i = 0; i < data.Count; i++)
        {
            double v = data[i];
            if (!double.IsFinite(v) || v < min || v > max) continue;
            int b = Math.Clamp((int)(((v - min) / span) * binCount), 0, binCount - 1);
            int next = ++counts[b];
            if (next > maxCount) maxCount = next;
        }
        return counts;
    }

    private static int CountInRange(IReadOnlyList<double> data, double lo, double hi)
    {
        int c = 0;
        for (int i = 0; i < data.Count; i++)
        {
            if (data[i] >= lo && data[i] <= hi) c++;
        }
        return c;
    }

    private void BeginDrag(PointerEvent e, double fLo, double fHi, double min, double max, double step, double lower, double upper)
    {
        if (e.Button != PointerButtons.Left && e.PointerType == PointerType.Mouse) return;
        if (!TryFraction(e, out double frac)) return;
        e.CurrentTarget?.SetPointerCapture(e.PointerId);
        _dragPointerId = e.PointerId;
        int thumb = Math.Abs(frac - fLo) <= Math.Abs(frac - fHi) ? 1 : 2;
        _draggingThumb.Value = thumb;
        ApplyThumb(thumb, frac, min, max, step, lower, upper);
    }

    private void MoveDrag(PointerEvent e, double min, double max, double step, double lower, double upper)
    {
        if (!TryFraction(e, out double frac)) return;
        ApplyThumb(_draggingThumb.Peek(), frac, min, max, step, lower, upper);
    }

    private void EndDrag(PointerEvent e)
    {
        if (_dragPointerId != e.PointerId) return;
        e.CurrentTarget?.ReleasePointerCapture(e.PointerId);
        _dragPointerId = -1;
        _draggingThumb.Value = 0;
    }

    private void ApplyThumb(int thumb, double frac, double min, double max, double step, double lower, double upper)
    {
        double val = Snap(min + Math.Clamp(frac, 0.0, 1.0) * (max - min), min, max, step);
        if (thumb == 1) CommitRange(Math.Min(val, upper), upper);
        else if (thumb == 2) CommitRange(lower, Math.Max(val, lower));
    }

    private void HandleKey(KeyEvent e, bool isLower, double lower, double upper, double min, double max, double step)
    {
        double delta = e.Key switch
        {
            "ArrowLeft" or "ArrowDown" => -step,
            "ArrowRight" or "ArrowUp" => step,
            "PageDown" => -step * 5,
            "PageUp" => step * 5,
            _ => 0,
        };
        if (delta == 0) return;
        e.PreventDefault();
        if (isLower) CommitRange(Math.Clamp(lower + delta, min, upper), upper);
        else CommitRange(lower, Math.Clamp(upper + delta, lower, max));
    }

    private void CommitRange(double lo, double hi)
    {
        if (lo > hi) (lo, hi) = (hi, lo);
        if (LowerValue is null) _internalLower.Value = lo;
        if (UpperValue is null) _internalUpper.Value = hi;
        RangeChanged?.Invoke(lo, hi);
    }

    private bool TryFraction(PointerEvent e, out double fraction)
    {
        if (_railRef.Current is { IsAttached: true } el)
        {
            var rect = el.GetBoundingClientRect();
            float usable = MathF.Max(1f, rect.Width - 20f);
            fraction = Math.Clamp((e.Position.X - (rect.X + 10f)) / usable, 0.0, 1.0);
            return true;
        }
        fraction = 0;
        return false;
    }

    private static double Snap(double v, double min, double max, double step)
        => Math.Clamp(min + Math.Round((v - min) / step) * step, min, max);

    private static void DrawHistogramAndRail(
        DrawingContext dc,
        Rect bounds,
        float chartH,
        int[] counts,
        int maxCount,
        float fLo,
        float fHi,
        int activeThumb,
        Color accent,
        Color inactiveBar,
        Color track,
        Color thumbFill)
    {
        if (bounds.Width <= 20f || bounds.Height <= 20f) return;
        float pad = 10f;
        float left = bounds.X + pad;
        float width = bounds.Width - pad * 2f;
        float barGap = 2f;
        float barW = MathF.Max(2f, (width - barGap * (counts.Length - 1)) / counts.Length);
        float maxBarH = MathF.Max(8f, chartH - 4f);

        for (int i = 0; i < counts.Length; i++)
        {
            float binCenter = (i + 0.5f) / counts.Length;
            bool inRange = binCenter >= fLo && binCenter <= fHi;
            float norm = maxCount > 0 ? (float)counts[i] / maxCount : 0.15f;
            float h = MathF.Max(counts[i] > 0 ? 4f : 2f, norm * maxBarH);
            float x = left + i * (barW + barGap);
            float y = bounds.Y + chartH - h;
            dc.FillRoundRect(new RoundRect(new Rect(x, y, barW, h), 2f), inRange ? accent : inactiveBar);
        }

        float railY = bounds.Y + chartH + 12f;
        dc.FillRoundRect(new RoundRect(new Rect(left, railY - 2f, width, 4f), 2f), inactiveBar);

        float xLo = left + fLo * width;
        float xHi = left + fHi * width;
        dc.FillRoundRect(new RoundRect(new Rect(xLo, railY - 2f, MathF.Max(2f, xHi - xLo), 4f), 2f), accent);

        DrawThumb(dc, new Point(xLo, railY), activeThumb == 1, accent, thumbFill, track);
        DrawThumb(dc, new Point(xHi, railY), activeThumb == 2, accent, thumbFill, track);
    }

    private static void DrawThumb(DrawingContext dc, Point center, bool active, Color accent, Color fill, Color border)
    {
        float r = active ? 9.5f : 8f;
        dc.FillCircle(center, r, fill);
        dc.StrokeRoundRect(
            new RoundRect(new Rect(center.X - r, center.Y - r, r * 2f, r * 2f), r),
            active ? accent : border,
            new Stroke(active ? 2f : 1.5f));
    }
}
